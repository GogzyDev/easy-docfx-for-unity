using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace EasyDocFX.Samples.GettingStarted.Editor
{
    /// <summary>
    /// Adds the "Getting Started" profile, which documents this sample, and makes it active. Shows how a tool can set up
    /// a site with <see cref="EasyDocFXGenerator"/>.
    /// </summary>
    internal static class GettingStartedSetup
    {
        public const string PROFILE = "Getting Started";

        private const string k_Assembly = "EasyDocFX.Samples.GettingStarted";

        [MenuItem("Tools/Documentation/Samples/Set Up Getting Started")]
        private static void SetUp()
        {
            if (!EasyDocFXGenerator.Profiles.Contains(PROFILE))
            {
                string pages = PagesFolder();
                EasyDocFXGenerator.AddProfile(
                    PROFILE,
                    new[] { k_Assembly },
                    $"{pages}/index.md",
                    new[] { SectionInfo.FromFolder("Guides", $"{pages}/Guides"), SectionInfo.Api() });
            }

            EasyDocFXGenerator.ActiveProfile = PROFILE;
            Debug.Log($"The \"{PROFILE}\" profile is active. Generate with Tools > Documentation > Generate and Open, "
                + "and see its settings in Project Settings > Easy DocFX.");
        }

        /// <summary>The sample's Pages folder, relative to the project, wherever the sample was imported.</summary>
        public static string PagesFolder()
        {
            // The runtime assembly's definition sits in Runtime/, next to Pages/.
            string definition = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(k_Assembly);
            string sample = Path.GetDirectoryName(Path.GetDirectoryName(definition));
            return $"{sample}/Pages".Replace('\\', '/');
        }
    }
}
