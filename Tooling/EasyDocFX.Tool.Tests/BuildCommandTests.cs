using System.Diagnostics;
using System.Text.Json;

namespace EasyDocFX.Tool.Tests;

/// <summary>
/// Runs the real tool on a tiny assembly, as the editor does: a separate process, a manifest in, a site and
/// status.json out. It covers the contract with the editor and the DocFX internals <see cref="DocfxHost"/>
/// relies on, so it is the test that has to pass before a DocFX upgrade. On a machine without DocFX (as in
/// CI) it also covers the first-run install.
/// </summary>
internal sealed class BuildCommandTests
{
    private string m_Root = null!;

    [SetUp]
    public void SetUp()
    {
        m_Root = Path.Combine(Path.GetTempPath(), "EasyDocFX.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(m_Root);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(m_Root, recursive: true);
    }

    /// <summary>
    /// One fixture covers each way of choosing the API: the scope, explicit interface implementations, each rule
    /// kind (an attribute through a derived one and with an argument, a namespace, a name pattern, a source path),
    /// exclusion winning over inclusion and over the scope, and the manifest's defines.
    /// </summary>
    [Test]
    public void Build_WritesSiteWithTheChosenApi()
    {
        string source = Write("Code/Visible.cs", """
            using System;

            namespace Fixture
            {
                public class MarkerAttribute : Attribute { }
                public class SerializedAttribute : MarkerAttribute { }
                public enum Visibility { Shown, Hidden }
                public class VisibilityAttribute : Attribute { public VisibilityAttribute(Visibility visibility) { } }
                public interface IService { void Run(); }

                public class Visible : IService
                {
            #if FIXTURE_DEFINE
                    public void OnlyWithDefine() { }
            #endif
                    public int PublicField;
                    protected void ProtectedMethod() { }
                    private int m_Private;
                    [Serialized] private int m_Serialized;
                    [Serialized] private int m_DebugValue;
                    [Visibility(Visibility.Hidden)] public void HiddenMethod() { }
                    [Visibility(Visibility.Shown)] public void ShownMethod() { }
                    void IService.Run() { }
                }

                public class DebugHelper { }
                internal class InternalType
                {
                    public void PublicMethod() { }
                    public class PublicNested { }
                }
            }

            namespace Fixture.Internal.Deep
            {
                public class InInternalNamespace { }
            }
            """);
        string generated = Write("Code/Generated/Visible.g.cs", "namespace Fixture { public class FromGenerator { } }");
        string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var manifest = new Manifest
        {
            SchemaVersion = Manifest.SCHEMA_VERSION,
            ProjectFolder = m_Root,
            OutputFolder = Path.Combine(m_Root, "site"),
            SiteTitle = "Fixture",
            Assemblies =
            [
                new ManifestAssembly
                {
                    Name = "Fixture",
                    SourceFiles = [source, generated],
                    References = [Path.Combine(runtime, "System.Private.CoreLib.dll"), Path.Combine(runtime, "System.Runtime.dll")],
                    Defines = ["FIXTURE_DEFINE"],
                },
            ],
            ApiScope = ApiScope.Public,
            Rules =
            [
                new ApiRule { Action = RuleAction.Include, MatchBy = RuleMatch.Attribute, Value = "Marker", AppliesTo = RuleTarget.Members },
                new ApiRule { Action = RuleAction.Exclude, MatchBy = RuleMatch.NamePattern, Value = "*Debug*" },
                new ApiRule { Action = RuleAction.Exclude, MatchBy = RuleMatch.Attribute, Value = "Visibility(Visibility.Hidden)" },
                new ApiRule { Action = RuleAction.Exclude, MatchBy = RuleMatch.Namespace, Value = "Fixture.Internal" },
                new ApiRule { Action = RuleAction.Exclude, MatchBy = RuleMatch.SourcePath, Value = "*.g.cs" },
            ],
        };
        string work = Build(manifest);

        using JsonDocument status = JsonDocument.Parse(File.ReadAllText(Path.Combine(work, "status.json")));
        Assert.That(status.RootElement.GetProperty("RunId").GetString(), Is.EqualTo("run-1"));
        Assert.That(status.RootElement.GetProperty("State").GetString(), Is.EqualTo("succeeded"));
        Assert.That(Path.Combine(m_Root, "site", "api", "Fixture.Visible.html"), Does.Exist);

        var uids = Directory.GetFiles(Path.Combine(work, "staging", "api"), "*.yml")
            .SelectMany(File.ReadLines)
            .Where(line => line.StartsWith("- uid: ", StringComparison.Ordinal) || line.StartsWith("uid: ", StringComparison.Ordinal))
            .Select(line => line[(line.IndexOf("uid: ", StringComparison.Ordinal) + 5)..].Trim())
            .ToHashSet();
        Assert.Multiple(() =>
        {
            Assert.That(uids, Does.Contain("Fixture.Visible.OnlyWithDefine"), "defines");
            Assert.That(uids, Does.Contain("Fixture.Visible.PublicField"), "in scope");
            Assert.That(uids, Does.Contain("Fixture.Visible.m_Serialized"), "included through a derived attribute");
            Assert.That(uids, Does.Contain("Fixture.Visible.ShownMethod"), "attribute argument differs");
            Assert.That(uids, Does.Contain("Fixture.Visible.Fixture#IService#Run"), "explicit interface implementation");
            Assert.That(uids, Does.Not.Contain("Fixture.Visible.ProtectedMethod"), "out of scope");
            Assert.That(uids, Does.Not.Contain("Fixture.Visible.m_Private"), "out of scope");
            Assert.That(uids, Does.Not.Contain("Fixture.InternalType"), "out of scope");
            Assert.That(uids, Does.Not.Contain("Fixture.InternalType.PublicMethod"), "inside a type left out");
            Assert.That(uids, Does.Not.Contain("Fixture.InternalType.PublicNested"), "inside a type left out");
            Assert.That(uids, Does.Not.Contain("Fixture.Visible.m_DebugValue"), "exclusion wins over inclusion");
            Assert.That(uids, Does.Not.Contain("Fixture.DebugHelper"), "exclusion wins over the scope");
            Assert.That(uids, Does.Not.Contain("Fixture.Visible.HiddenMethod"), "attribute with an argument");
            Assert.That(uids, Does.Not.Contain("Fixture.Internal.Deep.InInternalNamespace"), "namespace and those inside");
            Assert.That(uids, Does.Not.Contain("Fixture.FromGenerator"), "source path");
        });
    }

    /// <summary>
    /// An API section and three folder sections, listed out of the default order. Manual has an order.yml (one
    /// name in it is wrong), a group named by its index.md and a subfolder with its own toc.yml; Guides has a
    /// hand-written toc.yml; Notes and the home page don't exist yet, so they get starter files.
    /// </summary>
    [Test]
    public void Build_WritesSectionsWithTheirTablesOfContents()
    {
        Write("Docs/Manual/index.md", "# Manual\n");
        string alpha = Write("Docs/Manual/alpha.md", "# Alpha\n\n[Broken](missing-page.md)\n");
        Write("Docs/Manual/zeta.md", "# Zeta\n");
        Write("Docs/Manual/order.yml", "- zeta\n- missing\n");
        Write("Docs/Manual/advanced/index.md", "# Advanced Topics\n");
        Write("Docs/Manual/advanced/deep.md", "# Deep\n");
        Write("Docs/Manual/handmade/toc.yml", "- name: Handmade Page\n  href: page.md\n");
        Write("Docs/Manual/handmade/page.md", "# Page\n");
        Write("Docs/Guides/toc.yml", "- name: Custom\n  href: one.md\n");
        Write("Docs/Guides/one.md", "# One\n");
        // Unity scripts often have no namespace.
        string api = Write("Code/Api.cs", "namespace Fixture { public class Api { } } public class GlobalApi { }");
        string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var manifest = new Manifest
        {
            SchemaVersion = Manifest.SCHEMA_VERSION,
            ProjectFolder = m_Root,
            OutputFolder = Path.Combine(m_Root, "site"),
            SiteTitle = "Fixture",
            Assemblies = [new ManifestAssembly { Name = "Fixture", SourceFiles = [api], References = [Path.Combine(runtime, "System.Private.CoreLib.dll")] }],
            HomePage = Path.Combine(m_Root, "Docs", "index.md"),
            Sections =
            [
                new SiteSection { Name = "Manual", Folder = Path.Combine(m_Root, "Docs", "Manual") },
                new SiteSection { Name = "API Reference", Kind = SectionKind.Api },
                new SiteSection { Name = "Guides", Folder = Path.Combine(m_Root, "Docs", "Guides") },
                new SiteSection { Name = "Release Notes", Folder = Path.Combine(m_Root, "Docs", "Notes") },
            ],
        };

        string work = Build(manifest);

        Assert.That(Path.Combine(m_Root, "Docs", "index.md"), Does.Exist, "starter home page");
        Assert.That(Path.Combine(m_Root, "Docs", "Notes", "index.md"), Does.Exist, "starter section");
        Assert.That(Path.Combine(work, "staging", "guides", "toc.yml"), Does.Not.Exist, "a hand-written toc.yml is used as written");

        // The editor's log window lists these with links to the files.
        using (JsonDocument diagnostics = JsonDocument.Parse(File.ReadAllText(Path.Combine(work, "diagnostics.json"))))
        {
            var items = diagnostics.RootElement.EnumerateArray()
                .Select(item => (Code: item.GetProperty("Code").GetString(), File: item.GetProperty("File").GetString(), Line: item.GetProperty("Line").GetInt32()))
                .ToList();
            Assert.That(items, Does.Contain(("InvalidFileLink", alpha, 3)), "DocFX's warning, with its file and line");
            Assert.That(items, Does.Contain(("", Path.Combine(m_Root, "Docs", "Manual", "order.yml"), 0)), "the tool's own warning");
        }

        string site = Path.Combine(m_Root, "site");
        Assert.That(TocNames(Path.Combine(site, "toc.json")), Is.EqualTo(new[] { "Manual", "API Reference", "Guides", "Release Notes" }));
        Assert.That(TocNames(Path.Combine(site, "manual", "toc.json")), Is.EqualTo(new[] { "Manual", "Zeta", "Advanced Topics", "Alpha", "Handmade" }));
        string manualToc = File.ReadAllText(Path.Combine(site, "manual", "toc.json"));
        Assert.That(manualToc, Does.Contain("\"Deep\"").And.Contain("\"Handmade Page\""), "nested groups and included tables of contents");
        Assert.That(TocNames(Path.Combine(site, "guides", "toc.json")), Is.EqualTo(new[] { "Custom" }));
        Assert.That(Path.Combine(site, "index.html"), Does.Exist);
        Assert.That(Path.Combine(site, "release-notes", "index.html"), Does.Exist);
        Assert.That(Path.Combine(site, "api", "Fixture.Api.html"), Does.Exist);
        Assert.That(Path.Combine(site, "api", "Global.GlobalApi.html"), Does.Exist, "a type in the global namespace");
    }

    /// <summary>
    /// The presentation settings that change API pages or need the tool's own files: tooltips, hidden attributes,
    /// inherited members, implementer lists, a cross-reference map, footer tokens, the logo and custom CSS/JS.
    /// </summary>
    [Test]
    public void Build_AppliesPresentationSettings()
    {
        string source = Write("Code/Look.cs", """
            namespace UnityEngine
            {
                public class PropertyAttribute : System.Attribute { }
                public sealed class TooltipAttribute : PropertyAttribute { public TooltipAttribute(string tooltip) { } }
            }

            namespace Fixture
            {
                public interface IShape { }
                public class Shape : IShape
                {
                    [UnityEngine.Tooltip("Speed in m/s.")] public float Speed;
                    /// <summary>The size.</summary>
                    [UnityEngine.Tooltip("Size in m.")] public float Size;
                    public void Draw() { }
                }
                public class Circle : Shape
                {
                    /// <summary>Like <see cref="T:External.Thing"/>.</summary>
                    public void Roll() { }
                }
            }
            """);
        Write("Brand/logo.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");
        Write("Look/main.css", ".custom-rule { color: red; }");
        Write("Look/main.js", "export default { iconLinks: [] }");
        Write("Look/fonts/font.txt", "font");
        string xrefMap = Write("External/xrefmap.yml", """
            ### YamlMime:XRefMap
            references:
            - uid: External.Thing
              name: Thing
              href: https://example.com/thing.html
            """);
        string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var manifest = new Manifest
        {
            SchemaVersion = Manifest.SCHEMA_VERSION,
            ProjectFolder = m_Root,
            OutputFolder = Path.Combine(m_Root, "site"),
            SiteTitle = "Fixture",
            Assemblies = [new ManifestAssembly { Name = "Fixture", SourceFiles = [source], References = [Path.Combine(runtime, "System.Private.CoreLib.dll"), Path.Combine(runtime, "System.Runtime.dll")] }],
            LogoFile = Path.Combine(m_Root, "Brand", "logo.svg"),
            FooterText = "Built {date} for {version} on Unity {unityVersion}",
            ProjectVersion = "1.2.3",
            UnityVersion = "6000.6.7f1",
            CrossReferences = [new CrossReference { Kind = CrossReferenceKind.File, Value = xrefMap }],
            CustomTemplateFolder = Path.Combine(m_Root, "Look"),
            HiddenAttributes = ["Tooltip"],
        };

        string work = Build(manifest);

        string api = Path.Combine(work, "staging", "api");
        string shape = File.ReadAllText(Path.Combine(api, "Fixture.Shape.yml"));
        string circle = File.ReadAllText(Path.Combine(api, "Fixture.Circle.yml"));
        string site = Path.Combine(m_Root, "site");
        Assert.Multiple(() =>
        {
            Assert.That(shape, Does.Contain("summary: <p>Speed in m/s.</p>"), "tooltip as the summary");
            Assert.That(shape, Does.Contain("Inspector tooltip:</strong> Size in m."), "tooltip in the remarks");
            Assert.That(shape, Does.Not.Contain("[Tooltip(").And.Not.Contain("type: UnityEngine.TooltipAttribute"), "hidden attribute");
            Assert.That(shape, Does.Not.Contain("derivedClasses"), "derived types are off by default");
            Assert.That(InheritedMembers(circle), Is.EqualTo(new[] { "Fixture.Shape.Speed", "Fixture.Shape.Size", "Fixture.Shape.Draw" }), "inherited members from documented types only");
            Assert.That(File.ReadAllText(Path.Combine(api, "Fixture.IShape.yml")), Does.Contain("derivedClasses"), "implementers");
            Assert.That(File.ReadAllText(Path.Combine(site, "api", "Fixture.IShape.html")), Does.Contain("Implemented by"));
            Assert.That(File.ReadAllText(Path.Combine(site, "api", "Fixture.Circle.html")), Does.Contain("https://example.com/thing.html"), "cross-reference");
            string page = File.ReadAllText(Path.Combine(site, "api", "Fixture.Shape.html"));
            Assert.That(page, Does.Contain("Built <span class=\"easydocfx-date\"></span> for 1.2.3 on Unity 6000.6.7f1"), "footer tokens");
            Assert.That(page, Does.Contain("public/logo.svg"), "logo");
            Assert.That(Path.Combine(site, "site-stamp.json"), Does.Exist, "footer date");
            Assert.That(File.ReadAllText(Path.Combine(site, "public", "main.css")), Does.Contain(".custom-rule"));
            Assert.That(File.ReadAllText(Path.Combine(site, "public", "main.js")), Does.Contain("import custom from './user-main.js'"));
            Assert.That(Path.Combine(site, "public", "fonts", "font.txt"), Does.Exist, "custom files");
            Assert.That(Directory.GetFiles(site, "*.map", SearchOption.AllDirectories), Is.Empty, "source maps");
        });
    }

    /// <summary>
    /// A collect-only manifest, built on another machine or container: its paths are relative (the project to the
    /// manifest's folder, the rest to the project). With warnings as errors, a warning fails the run, but the site
    /// is still written.
    /// </summary>
    [Test]
    public void Build_ReadsRelativePathsAndFailsOnWarningsWhenAsked()
    {
        Write("Docs/index.md", "# Home\n");
        Write("Docs/Manual/index.md", "# Manual\n\n[Broken](missing-page.md)\n");
        var manifest = new Manifest
        {
            SchemaVersion = Manifest.SCHEMA_VERSION,
            ProjectFolder = Path.Combine("..", ".."),
            OutputFolder = "site",
            SiteTitle = "Fixture",
            Assemblies = [],
            HomePage = Path.Combine("Docs", "index.md"),
            Sections = [new SiteSection { Name = "Manual", Folder = Path.Combine("Docs", "Manual") }],
            WarningsAsErrors = true,
        };
        string manifestFile = Write(Path.Combine("Library", "EasyDocFX", "manifest.json"), manifest.ToJson());

        int exitCode = RunTool("build", "--manifest", manifestFile);

        Assert.That(exitCode, Is.EqualTo(ExitCodes.FAILED));
        string status = File.ReadAllText(Path.Combine(m_Root, "Library", "EasyDocFX", "status.json"));
        Assert.That(status, Does.Contain("treats warnings as errors"));
        Assert.That(Path.Combine(m_Root, "site", "manual", "index.html"), Does.Exist);
    }

    /// <summary>Runs the build on a manifest and returns the work folder, failing with the log if the build failed.</summary>
    private string Build(Manifest manifest)
    {
        string work = Path.Combine(m_Root, "work");
        Directory.CreateDirectory(work);
        string manifestFile = Path.Combine(work, "manifest.json");
        File.WriteAllText(manifestFile, manifest.ToJson());

        int exitCode = RunTool("build", "--manifest", manifestFile, "--run-id", "run-1");

        Assert.That(exitCode, Is.EqualTo(ExitCodes.SUCCESS), File.ReadAllText(Path.Combine(work, "build.log")));
        return work;
    }

    /// <summary>The first item's inherited members in an API page's YAML.</summary>
    private static string[] InheritedMembers(string yaml)
    {
        return yaml.Split('\n')
            .SkipWhile(line => line.Trim() != "inheritedMembers:")
            .Skip(1)
            .TakeWhile(line => line.StartsWith("  - ", StringComparison.Ordinal))
            .Select(line => line[4..].Trim())
            .ToArray();
    }

    /// <summary>The top-level entry names of a table of contents DocFX built.</summary>
    private static string[] TocNames(string tocJson)
    {
        using JsonDocument toc = JsonDocument.Parse(File.ReadAllText(tocJson));
        return toc.RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString()!).ToArray();
    }

    private string Write(string relativePath, string content)
    {
        string path = Path.Combine(m_Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private static int RunTool(params string[] args)
    {
        var startInfo = new ProcessStartInfo("dotnet") { UseShellExecute = false };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "EasyDocFX.Tool.dll"));
        foreach (string arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using Process process = Process.Start(startInfo)!;
        if (!process.WaitForExit(TimeSpan.FromMinutes(3)))
        {
            process.Kill(entireProcessTree: true);
            Assert.Fail("The tool didn't finish within 3 minutes.");
        }

        return process.ExitCode;
    }
}
