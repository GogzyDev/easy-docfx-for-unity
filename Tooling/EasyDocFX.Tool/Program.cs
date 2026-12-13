using System.Reflection;

namespace EasyDocFX.Tool;

/// <summary>
/// The build stage of Easy DocFX. The editor runs it as <c>dotnet EasyDocFX.Tool.dll &lt;command&gt;</c>
/// from the package's Tools~ folder; it never references Unity, so it can be tested with
/// <c>dotnet test</c> alone.
/// </summary>
internal static class Program
{
    private const string k_Usage = "Usage: dotnet EasyDocFX.Tool.dll build --manifest <manifest.json> [--run-id <id>]\n"
        + "       dotnet EasyDocFX.Tool.dll check\n"
        + "       dotnet EasyDocFX.Tool.dll --version";

    private static int Main(string[] args)
    {
        return Run(args, Console.Out, Console.Error);
    }

    /// <summary>Runs one command line and returns the process exit code (see <see cref="ExitCodes"/>).</summary>
    internal static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        switch (args)
        {
            case ["--version"]:
                output.WriteLine(Version);
                return ExitCodes.SUCCESS;
            case ["check"]:
                output.WriteLine(CheckReport.Create().ToJson());
                return ExitCodes.SUCCESS;
            case ["build", "--manifest", var manifest]:
                return BuildCommand.RunAsync(manifest, runId: "").GetAwaiter().GetResult();
            case ["build", "--manifest", var manifest, "--run-id", var runId]:
                return BuildCommand.RunAsync(manifest, runId).GetAwaiter().GetResult();
            default:
                error.WriteLine(k_Usage);
                return ExitCodes.USAGE;
        }
    }

    private static string Version =>
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
