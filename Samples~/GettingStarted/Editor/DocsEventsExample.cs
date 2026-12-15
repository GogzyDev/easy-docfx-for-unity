using System.IO;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX.Samples.GettingStarted.Editor
{
    /// <summary>
    /// Reacts to documentation generation through <see cref="EasyDocFXEvents"/>: checks the sample's pages before a run
    /// of the "Getting Started" profile, and reports where the site was written after it.
    /// </summary>
    /// <remarks>
    /// A run continues across script reloads, so the handlers are added from an <c>[OnCodeLoaded]</c> method and removed
    /// in <c>[OnCodeUnloading]</c>. Unity's code lifecycle attributes need the class to be <c>partial</c>.
    /// </remarks>
    internal static partial class DocsEventsExample
    {
        [OnCodeLoaded]
        private static void Subscribe()
        {
            EasyDocFXEvents.GenerationStarting += OnGenerationStarting;
            EasyDocFXEvents.GenerationFinished += OnGenerationFinished;
        }

        [OnCodeUnloading]
        private static void Unsubscribe()
        {
            EasyDocFXEvents.GenerationStarting -= OnGenerationStarting;
            EasyDocFXEvents.GenerationFinished -= OnGenerationFinished;
        }

        private static void OnGenerationStarting(GenerationStartingEventArgs args)
        {
            if (args.Profile != GettingStartedSetup.PROFILE)
            {
                return;
            }

            // A tool that writes pages for a section would write them here. This one only checks that the sample's
            // Guides section is still there: Fail stops the run, so a broken setup never builds a half-empty site.
            ProfileInfo profile = EasyDocFXGenerator.GetProfile(args.Profile);
            SectionInfo guides = profile.Sections.FirstOrDefault(section => section.Kind == SectionKind.Folder);
            if (guides == null || !Directory.Exists(guides.Folder))
            {
                args.Fail("The Getting Started sample's pages are missing. Reimport the sample from the Package Manager "
                    + "and run Tools > Documentation > Samples > Set Up Getting Started again.");
            }
        }

        private static void OnGenerationFinished(GenerationResult result)
        {
            if (result.Profile == GettingStartedSetup.PROFILE && result.State == GenerationState.Succeeded && result.SiteFolder.Length > 0)
            {
                Debug.Log($"The Getting Started site is in {result.SiteFolder}. Tools > Documentation > Open shows it.");
            }
        }
    }
}
