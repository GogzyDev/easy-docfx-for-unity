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
        /// <param name="warnings">Receives entries and rules that were skipped, worded for the user.</param>
        /// <exception cref="InvalidOperationException">No entry names an assembly Unity compiles.</exception>
        public static Manifest Collect(EasyDocFXSettings settings, List<string> warnings)
        {
            return Collect(settings.ToCollectOptions(), warnings);
        }

        internal static Manifest Collect(CollectOptions options, List<string> warnings)
        {
            List<ManifestSection> sections = CollectSections(options.Sections, warnings);
            bool hasApi = sections.Any(section => section.Kind == nameof(SectionKind.Api));

            // Without an API section, a site of articles only needs no assemblies.
            List<Assembly> selected = hasApi ? SelectAssemblies(options.Assemblies, warnings) : new List<Assembly>();
            if (hasApi && selected.Count == 0)
            {
                throw new InvalidOperationException(NO_ASSEMBLIES_MESSAGE);
            }

            var manifest = new Manifest
            {
                ProjectFolder = Path.GetFullPath("."),
                OutputFolder = Path.GetFullPath(options.OutputFolder),
                SiteTitle = options.SiteTitle,
                ApiScope = options.ApiScope.ToString(),
                ExplicitInterfaceImplementations = options.ExplicitInterfaceImplementations,
                Rules = CollectRules(options.Rules, warnings),
                HomePage = OptionalPath(options.HomePage),
                Sections = sections,
            };
            AddPresentation(manifest, options.Presentation, warnings);
            foreach (Assembly assembly in selected)
            {
                manifest.Assemblies.Add(new ManifestAssembly
                {
                    Name = assembly.name,
                    SourceFiles = assembly.sourceFiles.Select(ToAbsolutePath).ToList(),
                    References = assembly.allReferences.Select(SnapshotReference).ToList(),
                    Defines = ApplyDefines(assembly.defines, options.AddDefines, options.RemoveDefines),
                    Analyzers = assembly.compilerOptions.RoslynAnalyzerDllPaths.Select(ToAbsolutePath).ToList(),
                    LanguageVersion = assembly.compilerOptions.LanguageVersion,
                    AllowUnsafeCode = assembly.compilerOptions.AllowUnsafeCode,
                });
            }

            return manifest;
        }

        /// <summary>The assembly's own defines with the user's changes; the editor's, so #if UNITY_EDITOR code is in by default.</summary>
        private static List<string> ApplyDefines(IEnumerable<string> defines, IEnumerable<string> add, IEnumerable<string> remove)
        {
            var removed = new HashSet<string>(remove.Select(define => define.Trim()));
            return defines.Concat(add.Select(define => define.Trim()))
                .Where(define => define.Length > 0 && !removed.Contains(define))
                .Distinct()
                .ToList();
        }

        private static void AddPresentation(Manifest manifest, Presentation presentation, List<string> warnings)
        {
            manifest.LogoFile = OptionalPath(presentation.LogoFile);
            manifest.FaviconFile = OptionalPath(presentation.FaviconFile);
            manifest.FooterText = presentation.FooterText ?? "";
            manifest.ProjectVersion = PlayerSettings.bundleVersion;
            manifest.UnityVersion = Application.unityVersion;
            manifest.PageElements = Enum.GetValues(typeof(PageElements)).Cast<PageElements>()
                .Where(element => presentation.PageElements.HasFlag(element))
                .Select(element => element.ToString())
                .ToList();
            manifest.SourceLinks = presentation.SourceLinks;
            manifest.RepositoryUrl = presentation.RepositoryUrl?.Trim() ?? "";
            manifest.RepositoryBranch = presentation.RepositoryBranch?.Trim() ?? "";
            manifest.InheritanceLists = presentation.InheritanceLists.ToString();
            manifest.InheritedMembers = presentation.InheritedMembers.ToString();
            manifest.CustomTemplateFolder = OptionalPath(presentation.CustomFolder);
            manifest.HiddenAttributes = presentation.HiddenAttributes.Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name.Trim()).ToList();
            manifest.TooltipHandling = presentation.TooltipHandling.ToString();

            IReadOnlyList<CrossReference> references = presentation.CrossReferences;
            for (int i = 0; i < references.Count; i++)
            {
                CrossReference reference = references[i];
                string value = reference.Value?.Trim() ?? "";
                if (reference.Kind != CrossReferenceKind.Unity && value.Length == 0)
                {
                    warnings.Add($"Cross-reference {i + 1} has no {(reference.Kind == CrossReferenceKind.Url ? "URL" : "file")} and was skipped.");
                    continue;
                }

                manifest.CrossReferences.Add(new ManifestCrossReference
                {
                    Kind = reference.Kind.ToString(),
                    Value = reference.Kind == CrossReferenceKind.File ? ToAbsolutePath(value) : reference.Kind == CrossReferenceKind.Url ? value : "",
                });
            }
        }

        private static string OptionalPath(string path)
        {
            return string.IsNullOrWhiteSpace(path) ? "" : ToAbsolutePath(path.Trim());
        }

        private static List<ManifestSection> CollectSections(IReadOnlyList<SiteSection> sections, List<string> warnings)
        {
            var collected = new List<ManifestSection>();
            for (int i = 0; i < sections.Count; i++)
            {
                SiteSection section = sections[i];
                if (section.Kind == SectionKind.Api)
                {
                    collected.Add(new ManifestSection { Name = string.IsNullOrWhiteSpace(section.Name) ? "API" : section.Name.Trim(), Kind = nameof(SectionKind.Api), Folder = "" });
                    continue;
                }

                if (string.IsNullOrWhiteSpace(section.Folder))
                {
                    warnings.Add($"Section {i + 1} has no folder and was skipped.");
                    continue;
                }

                string folder = ToAbsolutePath(section.Folder.Trim());
                string name = string.IsNullOrWhiteSpace(section.Name) ? Path.GetFileName(folder.TrimEnd('/', '\\')) : section.Name.Trim();
                collected.Add(new ManifestSection { Name = name, Kind = nameof(SectionKind.Folder), Folder = folder });
            }

            return collected;
        }

        private static List<ManifestRule> CollectRules(IReadOnlyList<ApiRule> rules, List<string> warnings)
        {
            var collected = new List<ManifestRule>();
            for (int i = 0; i < rules.Count; i++)
            {
                ApiRule rule = rules[i];
                if (!rule.Enabled)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(rule.Value))
                {
                    warnings.Add($"Rule {i + 1} has no value and was skipped.");
                    continue;
                }

                collected.Add(new ManifestRule
                {
                    Action = rule.Action.ToString(),
                    MatchBy = rule.MatchBy.ToString(),
                    Value = rule.Value.Trim(),
                    AppliesTo = rule.AppliesTo.ToString(),
                });
            }

            return collected;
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
