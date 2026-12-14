using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Assembly = UnityEditor.Compilation.Assembly;

namespace EasyDocFX
{
    /// <summary>The outcome of one Doctor check.</summary>
    internal enum CheckResult
    {
        Passed,

        /// <summary>Generate works, but the user should know (e.g. a skipped assembly, a first-run download).</summary>
        Warning,

        /// <summary>Generate fails until this is fixed.</summary>
        Failed,
    }

    /// <summary>One line of the Doctor: what was checked, what was found, and how to fix it.</summary>
    internal sealed class DoctorCheck
    {
        public string Title;
        public CheckResult Result;
        public string Message;

        /// <summary>Buttons that fix the problem or take the user to where it is fixed.</summary>
        public List<(string Label, Action Action)> Fixes = new List<(string Label, Action Action)>();
    }

    /// <summary>
    /// Checks everything Generate needs, so a user on a new machine sees every missing piece at once, each with
    /// the way to fix it, instead of meeting them one failed run at a time.
    /// </summary>
    internal static class Doctor
    {
        public const int MINIMUM_SDK_MAJOR = 10;

        private const string k_DownloadUrl = "https://dotnet.microsoft.com/download";
        private const string k_OutputMarkerFileName = ".easydocfx"; // EasyDocFX.Tool.OutputFolder.MARKER_FILE_NAME
        private const int k_TimeoutMilliseconds = 30000;

        public static string MissingToolMessage => $"the build tool {PackagePaths.ToolPath} is missing. Reinstall the package "
            + "(working on the package itself? run Tooling/publish-tool.sh).";

        public static List<DoctorCheck> Run()
        {
            DoctorCheck dotnetCheck = CheckDotnet(out string dotnet);
            var checks = new List<DoctorCheck> { dotnetCheck };
            checks.AddRange(CheckToolAndDocfx(dotnetCheck.Result == CheckResult.Failed ? null : dotnet));
            checks.Add(CheckAssemblies());
            checks.Add(CheckOutputFolder());
            return checks;
        }

        /// <summary>Finds dotnet and makes sure it has an SDK new enough to run the tool.</summary>
        public static DoctorCheck CheckDotnet(out string dotnet)
        {
            var check = new DoctorCheck { Title = ".NET SDK" };
            dotnet = DotnetLocator.Find(out string problem);
            if (dotnet == null)
            {
                return Fail(check, problem, WithDownloadAndPathFixes);
            }

            int? exitCode;
            string output;
            try
            {
                exitCode = DotnetProcess.RunAndRead(dotnet, "--list-sdks", k_TimeoutMilliseconds, out output);
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                return Fail(check, $"{dotnet} can't be started ({exception.Message}).", WithDownloadAndPathFixes);
            }

            Version newest = exitCode == 0 ? NewestSdk(output) : null;
            if (newest == null || newest.Major < MINIMUM_SDK_MAJOR)
            {
                string found = newest == null ? "no .NET SDK" : $"the .NET SDK {newest} at most";
                return Fail(check, $"{dotnet} has {found}; Easy DocFX needs the .NET SDK {MINIMUM_SDK_MAJOR} or newer. "
                    + "A .NET runtime alone isn't enough.", WithDownloadAndPathFixes);
            }

            check.Result = CheckResult.Passed;
            check.Message = $"SDK {newest}, {dotnet}";
            check.Fixes.Add(("Change", () => SettingsService.OpenUserPreferences(EasyDocFXPreferences.PATH)));
            return check;
        }

        /// <summary>The newest SDK in <c>dotnet --list-sdks</c> output ("10.0.115 [/usr/lib/dotnet/sdk]"), or null.</summary>
        internal static Version NewestSdk(string listSdksOutput)
        {
            return listSdksOutput.Split('\n')
                .Select(line => line.Trim().Split(' ')[0].Split('-')[0])
                .Select(text => Version.TryParse(text, out Version version) ? version : null)
                .Where(version => version != null)
                .OrderByDescending(version => version)
                .FirstOrDefault();
        }

        /// <summary>Runs the tool's own check, which also proves it starts on this .NET, and reports DocFX from it.</summary>
        private static IEnumerable<DoctorCheck> CheckToolAndDocfx(string dotnet)
        {
            var tool = new DoctorCheck { Title = "Build tool" };
            var docfx = new DoctorCheck { Title = "DocFX" };
            if (!File.Exists(PackagePaths.ToolPath))
            {
                yield return Fail(tool, char.ToUpperInvariant(MissingToolMessage[0]) + MissingToolMessage.Substring(1));
                yield return Fail(docfx, "Can't be checked without the build tool.");
                yield break;
            }

            if (dotnet == null)
            {
                yield return Fail(tool, "Can't be checked until the .NET SDK is found.");
                yield return Fail(docfx, "Can't be checked until the .NET SDK is found.");
                yield break;
            }

            ToolCheck report = ToolCheck.Run(dotnet, out string reason);
            if (report == null)
            {
                yield return Fail(tool, $"{PackagePaths.ToolPath} {reason}. Reinstall the package.");
                yield return Fail(docfx, "Can't be checked without the build tool.");
                yield break;
            }

            tool.Result = CheckResult.Passed;
            tool.Message = $"Version {report.ToolVersion.Split('+')[0]}, {PackagePaths.ToolPath}";
            yield return tool;

            if (report.DocfxInstalled)
            {
                docfx.Result = CheckResult.Passed;
                docfx.Message = $"DocFX {report.DocfxVersion}, {report.DocfxFolder}";
            }
            else if (Downloads.IsInstalling)
            {
                docfx.Result = CheckResult.Warning;
                docfx.Message = $"Installing DocFX {report.DocfxVersion} into {report.DocfxFolder}…";
            }
            else
            {
                docfx.Result = CheckResult.Warning;
                docfx.Message = $"DocFX {report.DocfxVersion} isn't installed yet. Install downloads it from NuGet now (about 290 MB, "
                    + $"once per machine) into {report.DocfxFolder}; otherwise the next Generate does.";
                docfx.Fixes.Add(("Install", () => Downloads.InstallDocfx(dotnet, _ => DoctorWindow.Open())));
            }

            yield return docfx;

            var downloads = new DoctorCheck
            {
                Title = "Downloads",
                Result = CheckResult.Passed,
                Message = $"{report.DownloadsFolder} ({Downloads.Size(report.DownloadsFolder)}): DocFX and Unity xref maps, shared by all your projects.",
            };
            if (Directory.Exists(report.DownloadsFolder))
            {
                downloads.Fixes.Add(("Show", () => EditorUtility.RevealInFinder(report.DownloadsFolder)));
                downloads.Fixes.Add(("Remove", () =>
                {
                    if (Downloads.Remove(report.DownloadsFolder))
                    {
                        DoctorWindow.Open();
                    }
                }));
            }

            yield return downloads;
        }


        private static DoctorCheck CheckAssemblies()
        {
            var check = new DoctorCheck { Title = "Assemblies" };
            check.Fixes.Add(("Edit", () => SettingsService.OpenProjectSettings(EasyDocFXSettingsProvider.PATH)));
            var warnings = new List<string>();
            List<Assembly> selected = Collector.SelectAssemblies(EasyDocFXSettings.instance.ActiveProfile.Assemblies, warnings);
            if (selected.Count == 0)
            {
                check.Result = CheckResult.Failed;
                check.Message = char.ToUpperInvariant(Collector.NO_ASSEMBLIES_MESSAGE[0]) + Collector.NO_ASSEMBLIES_MESSAGE.Substring(1);
                return check;
            }

            string names = string.Join(", ", selected.Select(assembly => assembly.name));
            check.Result = warnings.Count == 0 ? CheckResult.Passed : CheckResult.Warning;
            check.Message = warnings.Count == 0 ? names : $"{names}. {string.Join(" ", warnings)}";
            return check;
        }

        /// <summary>The same rule the tool applies before a build: only an empty folder, or one it made, is used.</summary>
        private static DoctorCheck CheckOutputFolder()
        {
            var check = new DoctorCheck { Title = "Output folder" };
            string folder = Path.GetFullPath(EasyDocFXSettings.instance.ActiveProfile.OutputFolder);
            bool foreign = Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()
                && !File.Exists(Path.Combine(folder, k_OutputMarkerFileName));
            if (foreign)
            {
                check.Result = CheckResult.Failed;
                check.Message = $"{folder} already has files that Easy DocFX didn't write, and it empties the output folder before each build. "
                    + "Choose an empty or new folder, or empty this one.";
                check.Fixes.Add(("Show folder", () => EditorUtility.RevealInFinder(folder)));
                return check;
            }

            check.Result = CheckResult.Passed;
            check.Message = Directory.Exists(folder) ? folder : $"{folder} (created by the first Generate)";
            return check;
        }

        private static DoctorCheck Fail(DoctorCheck check, string message, Action<DoctorCheck> addFixes = null)
        {
            check.Result = CheckResult.Failed;
            check.Message = message;
            addFixes?.Invoke(check);
            return check;
        }

        private static void WithDownloadAndPathFixes(DoctorCheck check)
        {
            check.Fixes.Add(("Download .NET", () => Application.OpenURL(k_DownloadUrl)));
            check.Fixes.Add(("Set path", () => SettingsService.OpenUserPreferences(EasyDocFXPreferences.PATH)));
        }
    }
}
