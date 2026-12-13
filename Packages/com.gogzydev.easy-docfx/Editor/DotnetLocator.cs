using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Finds the <c>dotnet</c> executable. The editor's PATH is often not the terminal's (on macOS the Hub
    /// starts Unity with a minimal one), so after the user's override, DOTNET_ROOT and PATH it also looks
    /// where the .NET installers put it.
    /// </summary>
    internal static class DotnetLocator
    {
        /// <summary>The executable's path, or null with <paramref name="problem"/> saying what to do.</summary>
        public static string Find(out string problem)
        {
            return Find(EasyDocFXPreferences.DotnetPath, Environment.GetEnvironmentVariable("DOTNET_ROOT"),
                Environment.GetEnvironmentVariable("PATH"), KnownLocations(), out problem);
        }

        internal static string Find(string overridePath, string dotnetRoot, string pathVariable, IEnumerable<string> knownLocations, out string problem)
        {
            problem = null;
            if (!string.IsNullOrWhiteSpace(overridePath))
            {
                // A wrong override is reported, not replaced: the user set it for a reason.
                if (File.Exists(overridePath))
                {
                    return overridePath;
                }

                problem = $"The dotnet path set in Preferences > Easy DocFX doesn't exist: {overridePath}. Fix or clear it.";
                return null;
            }

            IEnumerable<string> folders = new[] { dotnetRoot }
                .Concat((pathVariable ?? "").Split(Path.PathSeparator))
                .Where(folder => !string.IsNullOrWhiteSpace(folder))
                .Select(folder => Path.Combine(folder.Trim(), ExecutableName));
            string found = folders.Concat(knownLocations).FirstOrDefault(File.Exists);
            if (found == null)
            {
                problem = "The .NET SDK wasn't found on PATH or in its usual install folders. Install the .NET SDK 10 or newer, "
                    + "or set the path to dotnet in Preferences > Easy DocFX.";
            }

            return found;
        }

        private static string ExecutableName => Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet";

        private static IEnumerable<string> KnownLocations()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            switch (Application.platform)
            {
                case RuntimePlatform.WindowsEditor:
                    yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", ExecutableName);
                    yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "dotnet", ExecutableName);
                    break;
                case RuntimePlatform.OSXEditor:
                    yield return "/usr/local/share/dotnet/dotnet";
                    yield return "/opt/homebrew/bin/dotnet";
                    yield return "/usr/local/bin/dotnet";
                    break;
                default:
                    yield return "/usr/share/dotnet/dotnet";
                    yield return "/usr/lib/dotnet/dotnet";
                    yield return "/usr/lib64/dotnet/dotnet";
                    yield return "/snap/bin/dotnet";
                    break;
            }

            // Where Microsoft's dotnet-install script puts it, on every platform.
            yield return Path.Combine(home, ".dotnet", ExecutableName);
        }
    }
}
