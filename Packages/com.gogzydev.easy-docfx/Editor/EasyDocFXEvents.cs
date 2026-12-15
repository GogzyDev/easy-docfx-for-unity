using System;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Hooks into documentation generation, for project code and other packages that do something around it: write
    /// pages before collection (such as Markdown exported into a folder a section reads), adjust the manifest, or copy
    /// the site somewhere and post a notification when it's built.
    /// Subscribe from an <c>[OnCodeLoaded]</c> method, since a build outlives code reloads and
    /// <see cref="GenerationFinished"/> may be raised by later code than the one that started it.
    /// </summary>
    /// <remarks>An exception in a handler is logged and doesn't stop generation.</remarks>
    public static class EasyDocFXEvents
    {
        /// <summary>
        /// Raised before the settings are read, so files a handler writes into a section's folder are part of the
        /// build. A handler that can't do its part calls <see cref="GenerationStartingEventArgs.Fail"/> to stop the run.
        /// </summary>
        public static event Action<GenerationStartingEventArgs> GenerationStarting;

        /// <summary>
        /// Raised after the manifest is written and before the build starts. The manifest is JSON; a handler may change
        /// it, as long as it stays in the format the build tool reads.
        /// </summary>
        public static event Action<ManifestWrittenEventArgs> ManifestWritten;

        /// <summary>Raised when a build ends, whether it succeeded, failed or was cancelled.</summary>
        public static event Action<GenerationResult> GenerationFinished;

        internal static void RaiseGenerationStarting(GenerationStartingEventArgs args) => Raise(GenerationStarting, args, nameof(GenerationStarting));

        internal static void RaiseManifestWritten(ManifestWrittenEventArgs args) => Raise(ManifestWritten, args, nameof(ManifestWritten));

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

    /// <summary>About a run that is starting, for <see cref="EasyDocFXEvents.GenerationStarting"/>.</summary>
    public sealed class GenerationStartingEventArgs
    {
        internal GenerationStartingEventArgs(string profile)
        {
            Profile = profile;
        }

        /// <summary>The name of the profile being built; <see cref="EasyDocFXGenerator.GetProfile"/> describes it.</summary>
        public string Profile { get; }

        /// <summary>Why a handler stopped the run, or null.</summary>
        internal string FailureMessage { get; private set; }

        /// <summary>
        /// Stops the run once every handler has run: nothing is collected or built, and the run ends as
        /// <see cref="GenerationState.Failed"/> with this message (batchmode exits with the failure code). Use it when
        /// building without the handler's work would publish a wrong site, such as pages that failed to export.
        /// </summary>
        /// <param name="message">What went wrong and how to fix it, shown in the console and the result.</param>
        public void Fail(string message)
        {
            FailureMessage = FailureMessage == null ? message : $"{FailureMessage} {message}";
        }
    }

    /// <summary>About the manifest a run wrote, for <see cref="EasyDocFXEvents.ManifestWritten"/>.</summary>
    public sealed class ManifestWrittenEventArgs
    {
        internal ManifestWrittenEventArgs(string profile, string manifestFile)
        {
            Profile = profile;
            ManifestFile = manifestFile;
        }

        /// <summary>The name of the profile being built.</summary>
        public string Profile { get; }

        /// <summary>The absolute path of the manifest the build reads.</summary>
        public string ManifestFile { get; }
    }

    /// <summary>How a run ended.</summary>
    public enum GenerationState
    {
        /// <summary>The site was built; for a run started in the background, the run started.</summary>
        Succeeded,

        /// <summary>The run stopped on an error; <see cref="GenerationResult.Message"/> says why.</summary>
        Failed,

        /// <summary>The user or <see cref="EasyDocFXGenerator.Cancel"/> stopped the run.</summary>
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

        /// <summary>How the run ended.</summary>
        public GenerationState State { get; }

        /// <summary>What happened, in a sentence; why it failed, for a failed build.</summary>
        public string Message { get; }

        /// <summary>How many warnings the build reported.</summary>
        public int Warnings { get; }

        /// <summary>How many errors the build reported.</summary>
        public int Errors { get; }

        /// <summary>The absolute path of the generated site.</summary>
        public string SiteFolder { get; }

        /// <summary>The absolute path of the build's full log.</summary>
        public string LogFile { get; }
    }
}
