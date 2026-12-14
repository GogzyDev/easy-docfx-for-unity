using System.IO;

namespace EasyDocFX
{
    /// <summary>
    /// The files one run shares with the tool, under Library/EasyDocFX/: the manifest going in, the status
    /// and log coming out. Library/ is never committed and every intermediate file stays there.
    /// </summary>
    internal static class WorkFolder
    {
        public static string Root => Path.GetFullPath(Path.Combine("Library", "EasyDocFX"));

        public static string ManifestFile => Path.Combine(Root, "manifest.json");

        public static string StatusFile => Path.Combine(Root, "status.json");

        public static string LogFile => Path.Combine(Root, "build.log");

        /// <summary>The last run's warnings and errors (EasyDocFX.Tool.Diagnostics), for the log window.</summary>
        public static string DiagnosticsFile => Path.Combine(Root, "diagnostics.json");

        /// <summary>Copies of the project's compiled assemblies, so a recompile during a run can't pull them away.</summary>
        public static string ReferencesFolder => Path.Combine(Root, "references");
    }
}
