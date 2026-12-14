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

        /// <summary>Builds the manifest from a profile's settings and what Unity compiles.</summary>
        /// <param name="warnings">Receives entries and rules that were skipped, worded for the user.</param>
        /// <exception cref="InvalidOperationException">No entry names an assembly Unity compiles.</exception>
        public static Manifest Collect(CollectOptions options, List<string> warnings)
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
                WarningsAsErrors = options.WarningsAsErrors,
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
        /// For a collect-only run, whose build runs elsewhere: another CI step, container or machine, without Unity.
        /// Copies what the build needs from outside the project (Unity's assemblies and analyzers, the tool) into the
        /// work folder, and makes every path relative (see EasyDocFX.Tool.Manifest), so the project can be anywhere.
        /// </summary>
        /// <param name="workFolder">The folder the manifest will be written to; the copies go beside it.</param>
        public static void MakePortable(Manifest manifest, string workFolder)
        {
            string project = manifest.ProjectFolder;
            string references = Path.Combine(workFolder, "references");
            string analyzers = Path.Combine(workFolder, "analyzers");
            string Relative(string path) => string.IsNullOrEmpty(path) ? path : Path.GetRelativePath(project, path);
            string Inside(string path, string folder) => IsInside(project, path) ? path : Copy(path, folder);

            manifest.ProjectFolder = Path.GetRelativePath(workFolder, project);
            manifest.OutputFolder = Relative(manifest.OutputFolder);
            manifest.HomePage = Relative(manifest.HomePage);
            manifest.LogoFile = Relative(manifest.LogoFile);
            manifest.FaviconFile = Relative(manifest.FaviconFile);
            manifest.CustomTemplateFolder = Relative(manifest.CustomTemplateFolder);
            foreach (ManifestSection section in manifest.Sections)
            {
                section.Folder = Relative(section.Folder);
            }

            foreach (ManifestCrossReference reference in manifest.CrossReferences.Where(reference => reference.Kind == nameof(CrossReferenceKind.File)))
            {
                reference.Value = Relative(Inside(reference.Value, references));
            }

            foreach (ManifestAssembly assembly in manifest.Assemblies)
            {
                assembly.SourceFiles = assembly.SourceFiles.Select(Relative).ToList();
                assembly.References = assembly.References.Select(path => Relative(Inside(path, references))).ToList();
                assembly.Analyzers = assembly.Analyzers.Select(path => Relative(Inside(path, analyzers))).ToList();
            }

            CopyFolder(Path.GetDirectoryName(PackagePaths.ToolPath), Path.GetDirectoryName(PortableToolPath(workFolder)));
        }

        /// <summary>Where <see cref="MakePortable"/> puts the tool, so the build step finds it at a known path.</summary>
        public static string PortableToolPath(string workFolder)
        {
            return Path.Combine(workFolder, "tool", Path.GetFileName(PackagePaths.ToolPath));
        }

        private static bool IsInside(string folder, string path)
        {
            string relative = Path.GetRelativePath(folder, path);
            return !relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
        }

        /// <summary>
        /// Copies a file, with the DLLs beside it (an analyzer's dependencies), into a subfolder named after its folder,
        /// so files with the same name from different folders don't collide. Unchanged copies are kept.
        /// </summary>
        private static string Copy(string path, string folder)
        {
            string source = Path.GetDirectoryName(path);
            string target = Path.Combine(folder, Hash128.Compute(source).ToString().Substring(0, 12));
            foreach (string file in Directory.GetFiles(source, "*.dll").Append(path).Distinct())
            {
                CopyIfChanged(file, Path.Combine(target, Path.GetFileName(file)));
            }

            return Path.Combine(target, Path.GetFileName(path));
        }

        private static void CopyFolder(string source, string target)
        {
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                CopyIfChanged(file, Path.Combine(target, Path.GetRelativePath(source, file)));
            }
        }

        private static void CopyIfChanged(string source, string target)
        {
            var from = new FileInfo(source);
            var to = new FileInfo(target);
            if (to.Exists && to.Length == from.Length && to.LastWriteTimeUtc == from.LastWriteTimeUtc)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(source, target, true);
            File.SetLastWriteTimeUtc(target, from.LastWriteTimeUtc);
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
