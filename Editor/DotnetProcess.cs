using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace EasyDocFX
{
    /// <summary>
    /// Starts <c>dotnet</c> the same way everywhere: the located executable, its folder first on the child's
    /// PATH (DocFX's MSBuild host starts "dotnet" by name and must find the same SDK), and English messages
    /// without first-run banners, so logs read the same on every machine.
    /// </summary>
    internal static class DotnetProcess
    {
        public static ProcessStartInfo CreateStartInfo(string dotnet, string arguments, string workingFolder)
        {
            var startInfo = new ProcessStartInfo(dotnet, arguments)
            {
                WorkingDirectory = workingFolder,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            string folder = Path.GetDirectoryName(dotnet);
            startInfo.EnvironmentVariables["PATH"] = folder + Path.PathSeparator + startInfo.EnvironmentVariables["PATH"];
            startInfo.EnvironmentVariables["DOTNET_CLI_UI_LANGUAGE"] = "en";
            startInfo.EnvironmentVariables["DOTNET_NOLOGO"] = "1";
            startInfo.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            return startInfo;
        }

        /// <summary>
        /// Runs a short command and waits for it, for checks only: a build never runs this way, since its output
        /// must not depend on the editor staying loaded.
        /// </summary>
        /// <returns>The exit code, or null when the command didn't finish in time.</returns>
        public static int? RunAndRead(string dotnet, string arguments, int timeoutMilliseconds, out string output)
        {
            ProcessStartInfo startInfo = CreateStartInfo(dotnet, arguments, Path.GetFullPath("."));
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            using (Process process = Process.Start(startInfo))
            {
                Task<string> error = process.StandardError.ReadToEndAsync();
                Task<string> standard = process.StandardOutput.ReadToEndAsync();
                if (!process.WaitForExit(timeoutMilliseconds))
                {
                    ProcessTree.Kill(process.Id);
                    output = "";
                    return null;
                }

                output = standard.Result + error.Result;
                return process.ExitCode;
            }
        }
    }
}
