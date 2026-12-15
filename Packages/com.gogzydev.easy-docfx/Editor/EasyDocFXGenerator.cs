using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;

namespace EasyDocFX
{
    /// <summary>
    /// Generates the documentation from code: editor tools, build scripts or a CI step. The editor's buttons and
    /// menus always build the active profile; code can name any profile, such as one kept for CI, without changing
    /// which one is active for the team.
    /// </summary>
    /// <remarks>
    /// One run at a time. <see cref="EasyDocFXEvents"/> reports each run's start and result. For batchmode, use
    /// <see cref="DocsCommandLine.Generate"/>, which reads its options from the command line.
    /// </remarks>
    public static class EasyDocFXGenerator
    {
        /// <summary>The names of the project's profiles, in the order the settings list them.</summary>
        public static IReadOnlyList<string> Profiles => EasyDocFXSettings.instance.Profiles.Select(profile => profile.Name).ToList();

        /// <summary>
        /// The name of the profile the editor builds, which its help links and Open Documentation use too. Setting it
        /// changes it for everyone working on the project, as Set Active on the settings page does.
        /// </summary>
        /// <exception cref="ArgumentException">No profile has that name.</exception>
        public static string ActiveProfile
        {
            get => EasyDocFXSettings.instance.ActiveProfile.Name;
            set => EasyDocFXSettings.instance.SetActiveProfile(Find(value ?? throw new ArgumentException("The active profile needs a name.")));
        }

        /// <summary>Whether a run is in progress, started from anywhere.</summary>
        public static bool IsRunning => Generator.IsRunning;

        /// <summary>Describes a profile's assemblies, home page, output folder and sections, read-only.</summary>
        /// <param name="profile">The profile's name; null for the active profile.</param>
        /// <exception cref="ArgumentException">No profile has that name.</exception>
        public static ProfileInfo GetProfile(string profile = null)
        {
            return new ProfileInfo(Find(profile));
        }

        /// <summary>
        /// Adds a profile to the project's settings, such as a sample or a tool setting up its own site. Settings not
        /// named here take their defaults and can be changed on the settings page. The active profile stays.
        /// </summary>
        /// <param name="name">The profile's name, which no other profile may have.</param>
        /// <param name="assemblies">
        /// The assemblies to document, by name. An assembly with a definition asset is added by its asset, so the profile
        /// follows a rename.
        /// </param>
        /// <param name="homePage">The site's home page, relative to the project folder; empty for a generated one.</param>
        /// <param name="sections">The navbar, in order; null for the API reference only.</param>
        /// <returns>The profile as it was added.</returns>
        /// <exception cref="ArgumentException">The name is empty or taken.</exception>
        public static ProfileInfo AddProfile(string name, IEnumerable<string> assemblies, string homePage = "", IEnumerable<SectionInfo> sections = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A profile needs a name.");
            }

            if (EasyDocFXSettings.instance.FindProfile(name) != null)
            {
                throw new ArgumentException($"There is already a profile named \"{name}\".");
            }

            IEnumerable<AssemblyEntry> entries = (assemblies ?? Enumerable.Empty<string>()).Select(ToEntry);
            IEnumerable<SiteSection> siteSections = (sections ?? new[] { SectionInfo.Api() }).Select(section => section.ToSiteSection());
            Profile template = Profile.Create(name, entries, homePage ?? "", siteSections);
            return new ProfileInfo(EasyDocFXSettings.instance.AddProfile(template, name));
        }

        /// <summary>Starts building a profile in the background; <see cref="EasyDocFXEvents.GenerationFinished"/> reports the result.</summary>
        /// <param name="profile">The profile's name; null for the active profile.</param>
        /// <returns>Whether the run started. If not, the console says why.</returns>
        /// <exception cref="ArgumentException">No profile has that name.</exception>
        public static bool Generate(string profile = null)
        {
            return Generator.Generate(Find(profile));
        }

        /// <summary>
        /// Builds a profile and returns when the site is written. The editor stays blocked meanwhile, with a progress
        /// bar that can cancel the run, so prefer <see cref="Generate"/> in interactive tools.
        /// </summary>
        /// <param name="profile">The profile's name; null for the active profile.</param>
        /// <exception cref="ArgumentException">No profile has that name.</exception>
        public static GenerationResult GenerateAndWait(string profile = null)
        {
            return Generator.GenerateAndWait(Find(profile), new RunOptions());
        }

        /// <summary>Stops the running build, if there is one.</summary>
        public static void Cancel()
        {
            Generator.Cancel();
        }

        private static AssemblyEntry ToEntry(string assembly)
        {
            string definitionPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly);
            var definition = definitionPath == null ? null : AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(definitionPath);
            return definition != null ? AssemblyEntry.FromDefinition(definition) : AssemblyEntry.FromName(assembly);
        }

        /// <exception cref="ArgumentException">No profile has that name.</exception>
        internal static Profile Find(string profile)
        {
            if (profile == null)
            {
                return EasyDocFXSettings.instance.ActiveProfile;
            }

            return EasyDocFXSettings.instance.FindProfile(profile)
                ?? throw new ArgumentException($"There is no profile named \"{profile}\". The profiles are: {string.Join(", ", Profiles)}.");
        }
    }
}
