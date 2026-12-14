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
        string work = Path.Combine(m_Root, "work");
        Directory.CreateDirectory(work);
        string manifestFile = Path.Combine(work, "manifest.json");
        File.WriteAllText(manifestFile, manifest.ToJson());

        int exitCode = RunTool("build", "--manifest", manifestFile, "--run-id", "run-1");

        string log = File.ReadAllText(Path.Combine(work, "build.log"));
        Assert.That(exitCode, Is.EqualTo(ExitCodes.SUCCESS), log);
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
