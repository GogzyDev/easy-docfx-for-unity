using System;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Hooks into documentation generation, for project code that does something around it: prepare files before
    /// collection, adjust the manifest, or copy the site somewhere and post a notification when it's built.
    /// Subscribe from an <c>[OnCodeLoaded]</c> method, since a build outlives code reloads and
    /// <see cref="GenerationFinished"/> may be raised by later code than the one that started it.
    /// </summary>
    /// <remarks>An exception in a handler is logged and doesn't stop generation.</remarks>
    public static class EasyDocFXEvents
    {
        /// <summary>Raised before the settings are read, with the name of the profile being generated.</summary>
        public static event Action<string> GenerationStarting;

        /// <summary>
        /// Raised after the manifest is written and before the build starts, with the manifest's path. The manifest is
        /// JSON; a handler may change it, as long as it stays in the format the build tool reads.
        /// </summary>
        public static event Action<string> ManifestWritten;

        /// <summary>Raised when a build ends, whether it succeeded, failed or was cancelled.</summary>
        public static event Action<GenerationResult> GenerationFinished;

        internal static void RaiseGenerationStarting(string profile) => Raise(GenerationStarting, profile, nameof(GenerationStarting));

        internal static void RaiseManifestWritten(string manifestFile) => Raise(ManifestWritten, manifestFile, nameof(ManifestWritten));

        internal static void RaiseGenerationFinished(GenerationResult result) => Raise(GenerationFinished, result, nameof(GenerationFinished));

        private static void Raise<T>(Action<T> handlers, T argument, string name)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (Action<T> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(argument);
                }
                catch (Exception exception)
                {
                    Debug.LogException(new Exception($"Easy DocFX: a {name} handler ({handler.Method.DeclaringType}.{handler.Method.Name}) failed.", exception));
                }
            }
        }
    }

    public enum GenerationState
    {
        Succeeded,
        Failed,
        Cancelled,
    }

    /// <summary>How a documentation build ended.</summary>
    public sealed class GenerationResult
    {
        internal GenerationResult(string profile, GenerationState state, string message, int warnings, int errors, string siteFolder, string logFile)
        {
            Profile = profile;
            State = state;
            Message = message;
            Warnings = warnings;
            Errors = errors;
            SiteFolder = siteFolder;
            LogFile = logFile;
        }

        /// <summary>The name of the profile that was built.</summary>
        public string Profile { get; }

        public GenerationState State { get; }

        /// <summary>What happened, in a sentence; why it failed, for a failed build.</summary>
        public string Message { get; }

        public int Warnings { get; }

        public int Errors { get; }

        /// <summary>The absolute path of the generated site.</summary>
        public string SiteFolder { get; }

        /// <summary>The absolute path of the build's full log.</summary>
        public string LogFile { get; }
    }
}
