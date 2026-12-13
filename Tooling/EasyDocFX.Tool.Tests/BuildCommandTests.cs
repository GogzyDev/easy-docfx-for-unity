using System.Diagnostics;
using System.Text.Json;

namespace EasyDocFX.Tool.Tests;

/// <summary>
/// Runs the real tool on a tiny assembly, as the editor does: a separate process, a manifest in, a site and
/// status.json out. It covers the contract with the editor and the DocFX internals <see cref="DocfxHost"/>
/// relies on, so it is the test that has to pass before a DocFX upgrade.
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

    [Test]
    public void Build_WritesSiteWithDefinedCode()
    {
        Assume.That(Path.Combine(DocfxHost.PackageFolder, "tools"), Does.Exist, "DocFX isn't in the NuGet cache; run \"dotnet tool restore\" in the repository.");
        string source = Path.Combine(m_Root, "Visible.cs");
        File.WriteAllText(source, """
            namespace Fixture
            {
                /// <summary>Always documented.</summary>
                public class Visible
                {
            #if FIXTURE_DEFINE
                    /// <summary>Only there when the manifest's defines reach the compiler.</summary>
                    public void OnlyWithDefine() { }
            #endif
                }
            }
            """);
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
                    SourceFiles = [source],
                    References = [Path.Combine(runtime, "System.Private.CoreLib.dll"), Path.Combine(runtime, "System.Runtime.dll")],
                    Defines = ["FIXTURE_DEFINE"],
                },
            ],
        };
        string work = Path.Combine(m_Root, "work");
        Directory.CreateDirectory(work);
        string manifestFile = Path.Combine(work, "manifest.json");
        File.WriteAllText(manifestFile, JsonSerializer.Serialize(manifest));

        int exitCode = RunTool("build", "--manifest", manifestFile, "--run-id", "run-1");

        string log = File.ReadAllText(Path.Combine(work, "build.log"));
        Assert.That(exitCode, Is.EqualTo(ExitCodes.SUCCESS), log);
        using JsonDocument status = JsonDocument.Parse(File.ReadAllText(Path.Combine(work, "status.json")));
        Assert.That(status.RootElement.GetProperty("RunId").GetString(), Is.EqualTo("run-1"));
        Assert.That(status.RootElement.GetProperty("State").GetString(), Is.EqualTo("succeeded"));
        Assert.That(File.ReadAllText(Path.Combine(work, "staging", "api", "Fixture.Visible.yml")), Does.Contain("uid: Fixture.Visible.OnlyWithDefine"));
        Assert.That(Path.Combine(m_Root, "site", "api", "Fixture.Visible.html"), Does.Exist);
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
