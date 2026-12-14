using System;
using System.Linq;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// What the tool's <c>check</c> command reports (EasyDocFX.Tool.CheckReport): its version, DocFX and the
    /// downloads. Only the tool knows these, since they depend on the .NET it runs on (e.g. where it keeps
    /// per-user data on each OS).
    /// </summary>
    [Serializable]
    internal sealed class ToolCheck
    {
        private const int k_TimeoutMilliseconds = 30000;

        public string ToolVersion = "";
        public string DocfxVersion = "";
        public string DocfxFolder = "";
        public bool DocfxInstalled;
        public string DownloadsFolder = "";
        public string[] UnityXrefMaps = new string[0];

        /// <summary>Runs the check; null with <paramref name="problem"/> set when the tool doesn't answer.</summary>
        public static ToolCheck Run(string dotnet, out string problem)
        {
            int? exitCode = DotnetProcess.RunAndRead(dotnet, $"\"{PackagePaths.ToolPath}\" check", k_TimeoutMilliseconds, out string output);
            ToolCheck report = exitCode == 0 ? Parse(output) : null;
            problem = report != null ? null
                : exitCode == null ? "didn't answer within 30 seconds"
                : $"failed (exit code {exitCode}): {output.Trim()}";
            return report;
        }

        /// <summary>Whether the Unity xref map for this editor's version is cached.</summary>
        public bool HasUnityXrefMap => UnityXrefMaps.Contains(UnityMajorMinor);

        public static string UnityMajorMinor => string.Join(".", Application.unityVersion.Split('.').Take(2));

        private static ToolCheck Parse(string output)
        {
            string json = output.Split('\n').Select(line => line.Trim()).LastOrDefault(line => line.StartsWith("{", StringComparison.Ordinal));
            try
            {
                return json == null ? null : JsonUtility.FromJson<ToolCheck>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
