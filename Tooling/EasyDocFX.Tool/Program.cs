using System.Reflection;

namespace EasyDocFX.Tool;

/// <summary>
/// The build stage of Easy DocFX. The editor runs it as <c>dotnet EasyDocFX.Tool.dll &lt;command&gt;</c>
/// from the package's Tools~ folder; it never references Unity, so it can be tested with
/// <c>dotnet test</c> alone. Commands arrive with the milestones that need them.
/// </summary>
internal static class Program
{
    private const string k_Usage = "Usage: dotnet EasyDocFX.Tool.dll --version";

    private static int Main(string[] args)
    {
        return Run(args, Console.Out, Console.Error);
    }

    /// <summary>Runs one command line and returns the process exit code (see <see cref="ExitCodes"/>).</summary>
    internal static int Run(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args is ["--version"])
        {
            output.WriteLine(Version);
            return ExitCodes.SUCCESS;
        }

        error.WriteLine(k_Usage);
        return ExitCodes.USAGE;
    }

    private static string Version =>
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
