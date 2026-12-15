using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <summary>The name of the profile the editor builds.</summary>
        public static string ActiveProfile => EasyDocFXSettings.instance.ActiveProfile.Name;

        /// <summary>Whether a run is in progress, started from anywhere.</summary>
        public static bool IsRunning => Generator.IsRunning;

        /// <summary>Describes a profile's output folder and sections, read-only.</summary>
        /// <param name="profile">The profile's name; null for the active profile.</param>
        /// <exception cref="ArgumentException">No profile has that name.</exception>
        public static ProfileInfo GetProfile(string profile = null)
        {
            return new ProfileInfo(Find(profile));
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
