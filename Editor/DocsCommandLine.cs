using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// The batchmode entry point, for CI and scripts:
    /// <c>Unity -batchmode -projectPath . -executeMethod EasyDocFX.DocsCommandLine.Generate [options]</c>.
    /// It runs synchronously and exits Unity with 0 when the site is built, 1 when the run fails and 2 when the
    /// command line is wrong, so a CI step fails with it.
    /// </summary>
    /// <remarks>
    /// Options: <c>-profile &lt;name&gt;</c> (the active profile if left out), <c>-outputFolder &lt;folder&gt;</c>,
    /// <c>-warningsAsErrors</c>, and <c>-collectOnly</c>, which only writes the manifest so the build can run as a
    /// plain <c>dotnet</c> step, on a machine or container without Unity. Other arguments are Unity's and are ignored.
    /// </remarks>
    public static class DocsCommandLine
    {
        /// <summary>The exit code when the site was built, or the manifest written with <c>-collectOnly</c>.</summary>
        public const int EXIT_SUCCEEDED = 0;

        /// <summary>The exit code when the run failed; the log says why.</summary>
        public const int EXIT_FAILED = 1;

        /// <summary>The exit code when the command line is wrong, such as an unknown profile or a missing value.</summary>
        public const int EXIT_USAGE = 2;

        /// <summary>
        /// Generates with the options on Unity's command line. In batchmode it then exits Unity with the exit code; in the
        /// editor it only logs the result.
        /// </summary>
        public static void Generate()
        {
            int exitCode = Run(Environment.GetCommandLineArgs());
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        internal static int Run(IReadOnlyList<string> args)
        {
            string profileName = null;
            var options = new RunOptions();
            for (int i = 0; i < args.Count; i++)
            {
                switch (args[i])
                {
                    case "-profile" when i + 1 < args.Count:
                        profileName = args[++i];
                        break;
                    case "-outputFolder" when i + 1 < args.Count:
                        options.OutputFolder = args[++i];
                        break;
                    case "-warningsAsErrors":
                        options.WarningsAsErrors = true;
                        break;
                    case "-collectOnly":
                        options.CollectOnly = true;
                        break;
                    case "-profile":
                    case "-outputFolder":
                        Debug.LogError($"Easy DocFX: {args[i]} needs a value.");
                        return EXIT_USAGE;
                }
            }

            Profile profile;
            try
            {
                profile = EasyDocFXGenerator.Find(profileName);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"Easy DocFX: {exception.Message}");
                return EXIT_USAGE;
            }

            GenerationResult result = Generator.GenerateAndWait(profile, options);
            return result.State == GenerationState.Succeeded ? EXIT_SUCCEEDED : EXIT_FAILED;
        }
    }
}
