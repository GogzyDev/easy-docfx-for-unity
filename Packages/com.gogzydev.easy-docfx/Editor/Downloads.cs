using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// What Easy DocFX downloads outside the project (DocFX, the Unity xref map) and the user's say over it: it asks
    /// once before the first download, installs DocFX on request from the Doctor, and removes the downloads. They live
    /// in a per-user folder shared by all projects, which the tool names.
    /// </summary>
    internal static class Downloads
    {
        private const string k_AllowedKey = "EasyDocFX.DownloadsAllowed";
        private const int k_InstallTimeoutMilliseconds = 15 * 60 * 1000;

        private static bool s_Installing;

        /// <summary>Whether this user agreed to the downloads; asked once, per user.</summary>
        public static bool Allowed
        {
            get => EditorPrefs.GetBool(k_AllowedKey, false);
            set => EditorPrefs.SetBool(k_AllowedKey, value);
        }

        public static bool IsInstalling => s_Installing;

        /// <summary>
        /// Before a build: if it will download something and the user hasn't agreed yet, says what and asks.
        /// Batchmode never asks; a CI job that runs Generate has agreed to what it needs.
        /// </summary>
        /// <param name="canAsk">False where a dialog would block someone who isn't watching, such as a Unity CLI command.</param>
        /// <param name="declined">Why the run can't go on, when it returns false.</param>
        /// <returns>False if the user declined, or the run can't ask.</returns>
        public static bool Confirm(Manifest manifest, string dotnet, bool canAsk, out string declined)
        {
            declined = "";
            if (Allowed || Application.isBatchMode)
            {
                return true;
            }

            ToolCheck check = ToolCheck.Run(dotnet, out _);
            if (check == null)
            {
                // The build reports what's wrong with the tool better than a dialog would.
                return true;
            }

            var items = new List<string>();
            if (!check.DocfxInstalled)
            {
                items.Add($"• DocFX {check.DocfxVersion}, the documentation generator, from NuGet (about 290 MB)");
            }

            if (manifest.CrossReferences.Any(reference => reference.Kind == nameof(CrossReferenceKind.Unity)) && !check.HasUnityXrefMap)
            {
                items.Add($"• The Unity {ToolCheck.UnityMajorMinor} xref map, for links to the Scripting Reference, from normanderwan.github.io (about 30 MB)");
            }

            if (items.Count == 0)
            {
                return true;
            }

            if (!canAsk)
            {
                declined = "Generating needs downloads you haven't allowed yet:\n" + string.Join("\n", items)
                    + "\nGenerate once from Tools > Documentation to be asked, or run Unity in batchmode, which doesn't ask.";
                return false;
            }

            bool allowed = EditorUtility.DisplayDialog(
                "Easy DocFX Downloads",
                "To generate the documentation, Easy DocFX downloads:\n\n" + string.Join("\n", items) + "\n\n"
                + $"They are kept in {check.DownloadsFolder} for all your projects, and refreshed when needed. "
                + "Nothing about you or your project is sent. Tools > Documentation > Doctor can remove them.",
                "Download and Generate",
                "Cancel");
            Allowed = allowed;
            declined = allowed ? "" : "Generation was cancelled: the downloads weren't allowed.";
            return allowed;
        }

        /// <summary>Installs DocFX in the background; <paramref name="done"/> runs on the main thread with an error, or null.</summary>
        public static void InstallDocfx(string dotnet, Action<string> done)
        {
            if (s_Installing)
            {
                return;
            }

            s_Installing = true;
            Allowed = true;
            int progressId = Progress.Start("Install DocFX", "Downloading from NuGet", Progress.Options.Indefinite);
            Task.Run(() =>
            {
                int? exitCode = DotnetProcess.RunAndRead(dotnet, $"\"{PackagePaths.ToolPath}\" install", k_InstallTimeoutMilliseconds, out string output);
                return exitCode == 0 ? null : exitCode == null ? "The install didn't finish within 15 minutes." : output.Trim();
            }).ContinueWith(task =>
            {
                string error = task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result;
                EditorApplication.delayCall += () =>
                {
                    s_Installing = false;
                    Progress.Finish(progressId, error == null ? Progress.Status.Succeeded : Progress.Status.Failed);
                    if (error != null)
                    {
                        Debug.LogError($"Easy DocFX couldn't install DocFX: {error}");
                    }

                    done?.Invoke(error);
                };
            });
        }

        /// <summary>Deletes the downloads folder after asking; the next Generate downloads what it needs again.</summary>
        public static bool Remove(string folder)
        {
            if (Generator.IsRunning || s_Installing)
            {
                EditorUtility.DisplayDialog("Easy DocFX Downloads", "Wait for the documentation build or the DocFX install to finish first.", "OK");
                return false;
            }

            if (!EditorUtility.DisplayDialog("Remove Easy DocFX Downloads",
                    $"Delete {folder}? It holds DocFX and the Unity xref maps for all your projects. The next Generate downloads them again.",
                    "Remove", "Cancel"))
            {
                return false;
            }

            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            Allowed = false;
            return true;
        }

        /// <summary>The folder's size for the Doctor, e.g. "312 MB".</summary>
        public static string Size(string folder)
        {
            if (!Directory.Exists(folder))
            {
                return "empty";
            }

            long bytes = new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);
            return $"{bytes / (1024 * 1024)} MB";
        }
    }
}
