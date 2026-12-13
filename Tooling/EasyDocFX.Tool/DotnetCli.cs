using System.Diagnostics;

namespace EasyDocFX.Tool;

/// <summary>
/// Runs <c>dotnet</c> commands with the same host that runs this tool, so they use the SDK the editor found
/// (its path may be a per-user override that isn't on PATH).
/// </summary>
internal static class DotnetCli
{
    private static readonly string s_HostPath = FindHost();

    /// <summary>Runs one command and returns its exit code and combined output.</summary>
    public static (int ExitCode, string Output) Run(string workingFolder, params string[] args)
    {
        var startInfo = new ProcessStartInfo(s_HostPath)
        {
            WorkingDirectory = workingFolder,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        // Messages in English, whatever the machine's language, so logs read the same for everyone.
        startInfo.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using Process process = Process.Start(startInfo)!;
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }

    private static string FindHost()
    {
        string? path = Environment.ProcessPath;
        string name = Path.GetFileNameWithoutExtension(path ?? "");
        return path != null && name.Equals("dotnet", StringComparison.OrdinalIgnoreCase) ? path : "dotnet";
    }
}
