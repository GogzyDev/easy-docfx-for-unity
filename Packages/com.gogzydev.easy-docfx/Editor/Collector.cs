using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = UnityEditor.Compilation.Assembly;

namespace EasyDocFX
{
    /// <summary>
    /// The collect stage: asks Unity how it compiles each documented assembly and writes the manifest for the
    /// tool. Only Unity knows sources, defines and references, which is why this part runs in the editor;
    /// it stays a plain copy of what <see cref="CompilationPipeline"/> reports.
    /// </summary>
    internal static class Collector
    {
        private const string k_ScriptAssembliesFolder = "Library/ScriptAssemblies/";

        /// <summary>Builds the manifest from the settings and what Unity compiles.</summary>
        /// <param name="warnings">Receives entries that were skipped, worded for the user.</param>
        /// <exception cref="InvalidOperationException">No entry names an assembly Unity compiles.</exception>
        public static Manifest Collect(EasyDocFXSettings settings, List<string> warnings)
        {
            return Collect(settings.Assemblies, settings.OutputFolder, settings.SiteTitle, warnings);
        }

        /// <param name="outputFolder">The site folder, absolute or relative to the project.</param>
        internal static Manifest Collect(IReadOnlyList<AssemblyEntry> entries, string outputFolder, string siteTitle, List<string> warnings)
        {
            List<Assembly> selected = SelectAssemblies(entries, warnings);
            if (selected.Count == 0)
            {
                throw new InvalidOperationException(NO_ASSEMBLIES_MESSAGE);
            }

            var manifest = new Manifest
            {
                ProjectFolder = Path.GetFullPath("."),
                OutputFolder = Path.GetFullPath(outputFolder),
                SiteTitle = siteTitle,
            };
            foreach (Assembly assembly in selected)
            {
                manifest.Assemblies.Add(new ManifestAssembly
                {
                    Name = assembly.name,
                    SourceFiles = assembly.sourceFiles.Select(ToAbsolutePath).ToList(),
                    References = assembly.allReferences.Select(SnapshotReference).ToList(),
                    Defines = assembly.defines.ToList(),
                    Analyzers = assembly.compilerOptions.RoslynAnalyzerDllPaths.Select(ToAbsolutePath).ToList(),
                    LanguageVersion = assembly.compilerOptions.LanguageVersion,
                    AllowUnsafeCode = assembly.compilerOptions.AllowUnsafeCode,
                });
            }

            return manifest;
        }

        public static void Write(Manifest manifest, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(manifest, true));
        }

        public const string NO_ASSEMBLIES_MESSAGE = "none of the assemblies in Project Settings > Easy DocFX is compiled by Unity, so there is nothing to document. "
            + "Add an assembly definition to the Assemblies list.";

        /// <summary>
        /// The compiled assemblies the entries name, in order and each once. Empty entries and assemblies
        /// Unity doesn't compile are skipped and reported in <paramref name="warnings"/>.
        /// </summary>
        internal static List<Assembly> SelectAssemblies(IReadOnlyList<AssemblyEntry> entries, List<string> warnings)
        {
            var names = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                string name = entries[i].AssemblyName;
                if (name == null)
                {
                    warnings.Add($"Assemblies entry {i + 1} is empty and was skipped.");
                }
                else
                {
                    names.Add(name);
                }
            }

            // Editor assemblies and editor defines, so code under #if UNITY_EDITOR is documented too.
            List<Assembly> selected = Select(CompilationPipeline.GetAssemblies(AssembliesType.Editor), names, out List<string> missing);
            if (missing.Count > 0)
            {
                string hint = missing.Contains("Assembly-CSharp") ? " Assembly-CSharp only exists when the project has scripts outside assembly definitions." : "";
                warnings.Add($"Unity doesn't compile {string.Join(", ", missing)}, so it was skipped.{hint}");
            }

            return selected;
        }

        /// <summary>The named assemblies in the order given, each once.</summary>
        /// <param name="missing">Names Unity doesn't compile.</param>
        private static List<Assembly> Select(IEnumerable<Assembly> assemblies, IEnumerable<string> names, out List<string> missing)
        {
            Dictionary<string, Assembly> byName = assemblies.ToDictionary(assembly => assembly.name);
            var selected = new List<Assembly>();
            missing = new List<string>();
            foreach (string name in names.Distinct())
            {
                if (byName.TryGetValue(name, out Assembly assembly))
                {
                    selected.Add(assembly);
                }
                else
                {
                    missing.Add(name);
                }
            }

            return selected;
        }

        /// <summary>Unity reports paths relative to the project, and package paths as Packages/&lt;name&gt;.</summary>
        private static string ToAbsolutePath(string path)
        {
            return Path.GetFullPath(FileUtil.GetPhysicalPath(path));
        }

        /// <summary>
        /// Copies a project assembly out of Library/ScriptAssemblies, which a recompile rewrites, possibly
        /// while the tool is reading it. Other references (Unity, packages) don't change during a session.
        /// </summary>
        private static string SnapshotReference(string path)
        {
            if (!path.Replace('\\', '/').StartsWith(k_ScriptAssembliesFolder, StringComparison.Ordinal))
            {
                return ToAbsolutePath(path);
            }

            Directory.CreateDirectory(WorkFolder.ReferencesFolder);
            string copy = Path.Combine(WorkFolder.ReferencesFolder, Path.GetFileName(path));
            File.Copy(path, copy, true);
            return copy;
        }
    }
}
