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
                internal class InternalType { }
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
        Write("Docs/Manual/alpha.md", "# Alpha\n");
        Write("Docs/Manual/zeta.md", "# Zeta\n");
        Write("Docs/Manual/order.yml", "- zeta\n- missing\n");
        Write("Docs/Manual/advanced/index.md", "# Advanced Topics\n");
        Write("Docs/Manual/advanced/deep.md", "# Deep\n");
        Write("Docs/Manual/handmade/toc.yml", "- name: Handmade Page\n  href: page.md\n");
        Write("Docs/Manual/handmade/page.md", "# Page\n");
        Write("Docs/Guides/toc.yml", "- name: Custom\n  href: one.md\n");
        Write("Docs/Guides/one.md", "# One\n");
        string api = Write("Code/Api.cs", "namespace Fixture { public class Api { } }");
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
        Assert.That(File.ReadAllText(Path.Combine(work, "build.log")), Does.Contain("lists 'missing'"));

        string site = Path.Combine(m_Root, "site");
        Assert.That(TocNames(Path.Combine(site, "toc.json")), Is.EqualTo(new[] { "Manual", "API Reference", "Guides", "Release Notes" }));
        Assert.That(TocNames(Path.Combine(site, "manual", "toc.json")), Is.EqualTo(new[] { "Manual", "Zeta", "Advanced Topics", "Alpha", "Handmade" }));
        string manualToc = File.ReadAllText(Path.Combine(site, "manual", "toc.json"));
        Assert.That(manualToc, Does.Contain("\"Deep\"").And.Contain("\"Handmade Page\""), "nested groups and included tables of contents");
        Assert.That(TocNames(Path.Combine(site, "guides", "toc.json")), Is.EqualTo(new[] { "Custom" }));
        Assert.That(Path.Combine(site, "index.html"), Does.Exist);
        Assert.That(Path.Combine(site, "release-notes", "index.html"), Does.Exist);
        Assert.That(Path.Combine(site, "api", "Fixture.Api.html"), Does.Exist);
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
