using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace EasyDocFX
{
    /// <summary>
    /// Runs generation: collects the manifest, starts the tool with dotnet, and follows it until it ends.
    /// The editor button, the menu, batchmode and the CLI all come here. A run outlives code reloads:
    /// what identifies it is kept in <see cref="SessionState"/>, and its progress and result are read from
    /// status.json, so after a reload the editor picks the run up again instead of losing or blocking it.
    /// </summary>
    internal static partial class Generator
    {
        private const string k_RunIdKey = "EasyDocFX.RunId";
        private const string k_ProcessIdKey = "EasyDocFX.ProcessId";
        private const string k_ProcessStartKey = "EasyDocFX.ProcessStart";
        private const string k_StartedAtKey = "EasyDocFX.StartedAt";
        private const string k_ProgressIdKey = "EasyDocFX.ProgressId";
        private const string k_OpenWhenDoneKey = "EasyDocFX.OpenWhenDone";
        private const string k_ProfileKey = "EasyDocFX.Profile";
        private const double k_PollSeconds = 0.25;

        private static double s_NextPoll;

        // Set when the code is about to unload; see OnProgressCancelled.
        private static bool s_Unloading;

        /// <summary>Raised when a run starts, advances or ends, so views can repaint.</summary>
        public static event Action Changed;

        [OnCodeLoaded]
        private static void OnCodeLoaded()
        {
            s_Unloading = false;
            if (IsRunning)
            {
                // The run started before this code reload; follow it again once the editor is ready.
                EditorApplication.delayCall += Attach;
            }
        }

        /// <summary>Lets go of the editor's callbacks; the run goes on, and the reloaded code follows it again.</summary>
        [OnCodeUnloading]
        private static void OnCodeUnloading()
        {
            s_Unloading = true;
            EditorApplication.update -= Poll;
            EditorApplication.quitting -= Cancel;
        }

        public static bool IsRunning => !string.IsNullOrEmpty(RunId);

        private static string RunId => SessionState.GetString(k_RunIdKey, "");

        /// <summary>Starts a run of a profile in the background, as the editor's buttons do (with the active profile).</summary>
        /// <returns>Whether the run started; problems found before the tool starts go to the console.</returns>
        /// <param name="profile">The profile to build; null for the active profile.</param>
        /// <param name="openWhenDone">Open the site in the browser once it's built, even after a code reload.</param>
        public static bool Generate(Profile profile = null, bool openWhenDone = false)
        {
            return Start(profile, new RunOptions { OpenWhenDone = openWhenDone }, wait: false).State != GenerationState.Failed;
        }

        /// <summary>
        /// Runs a profile and blocks until the site is built, for batchmode and scripts. In the editor a progress bar
        /// shows the stage and can cancel the run.
        /// </summary>
        public static GenerationResult GenerateAndWait(Profile profile, RunOptions options)
        {
            return Start(profile, options, wait: true);
        }

        /// <summary>
        /// Collects, then starts the tool and either follows it in the background or waits for it. Every failure is
        /// logged and, once <see cref="EasyDocFXEvents.GenerationStarting"/> was raised, reported to
        /// <see cref="EasyDocFXEvents.GenerationFinished"/> too.
        /// </summary>
        /// <returns>The result of a finished run; for a run started in the background, Succeeded means it started.</returns>
        internal static GenerationResult Start(Profile profile, RunOptions options, bool wait)
        {
            profile = profile ?? EasyDocFXSettings.instance.ActiveProfile;
            if (IsRunning)
            {
                string message = "Easy DocFX is already generating the documentation; wait for it to finish or cancel it.";
                Debug.LogWarning(message);
                return new GenerationResult(profile.Name, GenerationState.Failed, message, 0, 0, "", "");
            }

            var starting = new GenerationStartingEventArgs(profile.Name);
            EasyDocFXEvents.RaiseGenerationStarting(starting);
            if (starting.FailureMessage != null)
            {
                return Failed(profile, starting.FailureMessage);
            }

            CollectOptions collectOptions = profile.ToCollectOptions();
            if (!string.IsNullOrEmpty(options.OutputFolder))
            {
                collectOptions.OutputFolder = options.OutputFolder;
            }

            collectOptions.WarningsAsErrors |= options.WarningsAsErrors;
            Manifest manifest;
            var warnings = new List<string>();
            try
            {
                manifest = Collector.Collect(collectOptions, warnings);
            }
            catch (InvalidOperationException exception)
            {
                return Failed(profile, exception.Message);
            }
            finally
            {
                foreach (string warning in warnings)
                {
                    Debug.LogWarning($"Easy DocFX: {warning} Fix it in Project Settings > Easy DocFX.");
                }
            }

            string toolPath = PackagePaths.ToolPath;
            if (!File.Exists(toolPath))
            {
                return Failed(profile, Doctor.MissingToolMessage);
            }

            if (options.CollectOnly)
            {
                return CollectOnly(profile, manifest);
            }

            Collector.Write(manifest, WorkFolder.ManifestFile);
            EasyDocFXEvents.RaiseManifestWritten(new ManifestWrittenEventArgs(profile.Name, Path.GetFullPath(WorkFolder.ManifestFile)));
            DoctorCheck dotnetCheck = Doctor.CheckDotnet(out string dotnet);
            if (dotnetCheck.Result == CheckResult.Failed)
            {
                return Failed(profile, $"{dotnetCheck.Message} Tools > Documentation > Doctor checks the rest of the setup.");
            }

            if (!Downloads.Confirm(manifest, dotnet, options.CanAsk, out string declined))
            {
                return Failed(profile, declined, options.CanAsk ? GenerationState.Cancelled : GenerationState.Failed);
            }

            string runId = Guid.NewGuid().ToString("N");
            new BuildStatus { RunId = runId, State = BuildStatus.RUNNING, Stage = "Starting", OutputFolder = manifest.OutputFolder }.Write();
            Process process;
            try
            {
                process = StartTool(dotnet, toolPath, WorkFolder.ManifestFile, runId);
            }
            catch (Win32Exception exception)
            {
                string message = $"{dotnet} couldn't be started ({exception.Message}). Check the .NET SDK install, or the dotnet path in Preferences > Easy DocFX.";
                new BuildStatus { RunId = runId, State = BuildStatus.FAILED, Stage = "Failed", Message = message }.Write();
                return Failed(profile, message);
            }

            using (process)
            {
                SessionState.SetString(k_RunIdKey, runId);
                SessionState.SetInt(k_ProcessIdKey, process.Id);
                SessionState.SetString(k_ProcessStartKey, process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture));
                SessionState.SetString(k_StartedAtKey, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
                SessionState.SetBool(k_OpenWhenDoneKey, options.OpenWhenDone);
                SessionState.SetString(k_ProfileKey, profile.Name);
                if (wait)
                {
                    return Finish(WaitFor(process));
                }
            }

            Attach();
            return new GenerationResult(profile.Name, GenerationState.Succeeded, "Started.", 0, 0, manifest.OutputFolder, WorkFolder.LogFile);
        }

        /// <summary>Writes the manifest for a build that runs elsewhere, with what it needs beside it.</summary>
        private static GenerationResult CollectOnly(Profile profile, Manifest manifest)
        {
            Collector.MakePortable(manifest, WorkFolder.Root);
            Collector.Write(manifest, WorkFolder.ManifestFile);
            EasyDocFXEvents.RaiseManifestWritten(new ManifestWrittenEventArgs(profile.Name, Path.GetFullPath(WorkFolder.ManifestFile)));
            string tool = Path.GetRelativePath(".", Collector.PortableToolPath(WorkFolder.Root));
            string manifestFile = Path.GetRelativePath(".", WorkFolder.ManifestFile);
            string message = $"Collected the manifest for the profile \"{profile.Name}\". To build the site, run this from the project folder, "
                + $"with the .NET SDK installed: dotnet {tool} build --manifest {manifestFile}";
            Debug.Log($"Easy DocFX: {message}");
            var result = new GenerationResult(profile.Name, GenerationState.Succeeded, message, 0, 0, "", "");
            EasyDocFXEvents.RaiseGenerationFinished(result);
            return result;
        }

        private static GenerationResult Failed(Profile profile, string message, GenerationState state = GenerationState.Failed)
        {
            if (state == GenerationState.Failed)
            {
                Debug.LogError($"Easy DocFX can't generate: {message}");
            }

            var result = new GenerationResult(profile.Name, state, message, 0, 0, "", "");
            EasyDocFXEvents.RaiseGenerationFinished(result);
            return result;
        }

        /// <summary>
        /// Blocks until the tool exits. Batchmode logs each stage, so CI shows progress; the editor shows a progress
        /// bar whose Cancel stops the run.
        /// </summary>
        private static BuildStatus WaitFor(Process process)
        {
            string stage = "";
            try
            {
                while (!process.WaitForExit(200))
                {
                    BuildStatus current = ReadCurrentStatus();
                    if (current == null)
                    {
                        continue;
                    }

                    if (Application.isBatchMode && current.Stage != stage)
                    {
                        Debug.Log($"Easy DocFX: {current.Stage}");
                    }

                    stage = current.Stage;
                    if (!Application.isBatchMode && EditorUtility.DisplayCancelableProgressBar("Generate documentation", stage, current.Progress))
                    {
                        ProcessTree.Kill(process.Id);
                        var cancelled = new BuildStatus { RunId = RunId, State = BuildStatus.CANCELLED, Stage = "Cancelled", Message = "Cancelled from the editor." };
                        cancelled.Write();
                        return cancelled;
                    }
                }
            }
            finally
            {
                if (!Application.isBatchMode)
                {
                    EditorUtility.ClearProgressBar();
                }
            }

            return ReadCurrentStatus() is BuildStatus status && status.IsFinished ? status : Crashed();
        }

        /// <summary>Stops the running build and everything it started.</summary>
        public static void Cancel()
        {
            if (!IsRunning)
            {
                return;
            }

            ProcessTree.Kill(SessionState.GetInt(k_ProcessIdKey, 0));
            var status = new BuildStatus { RunId = RunId, State = BuildStatus.CANCELLED, Stage = "Cancelled", Message = "Cancelled from the editor." };
            status.Write();
            Finish(status);
        }

        /// <summary>
        /// Runs dotnet without reading its output: the tool writes its log and status.json itself, and a pipe
        /// into this process would break at the next code reload.
        /// </summary>
        internal static Process StartTool(string dotnet, string toolPath, string manifestFile, string runId)
        {
            string arguments = $"\"{toolPath}\" build --manifest \"{manifestFile}\" --run-id {runId}";
            return Process.Start(DotnetProcess.CreateStartInfo(dotnet, arguments, Path.GetDirectoryName(manifestFile)));
        }

        private static void Attach()
        {
            if (!IsRunning)
            {
                return;
            }

            // A run followed again after a code reload gets a new item; the old one went with the old code.
            int previous = SessionState.GetInt(k_ProgressIdKey, -1);
            if (Progress.Exists(previous))
            {
                Progress.Remove(previous);
            }

            int progressId = Progress.Start("Generate documentation", "Starting");
            Progress.RegisterCancelCallback(progressId, OnProgressCancelled);
            SessionState.SetInt(k_ProgressIdKey, progressId);

            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.quitting -= Cancel;
            EditorApplication.quitting += Cancel;
            Changed?.Invoke();
        }

        /// <summary>
        /// The progress item's Cancel button. Unity also invokes it while a recompile reloads the domain (it
        /// removes the domain's progress items, and their cancel callbacks run even after being unregistered),
        /// so it is ignored from the moment a reload is announced; the run must outlive the reload.
        /// </summary>
        private static bool OnProgressCancelled()
        {
            if (s_Unloading || EditorApplication.isCompiling)
            {
                return false;
            }

            Cancel();
            return true;
        }


        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < s_NextPoll)
            {
                return;
            }

            s_NextPoll = EditorApplication.timeSinceStartup + k_PollSeconds;
            BuildStatus status = ReadCurrentStatus();
            if (status != null && status.IsFinished)
            {
                Finish(status);
                return;
            }

            if (!IsToolAlive())
            {
                // The tool writes its result just before it exits; read once more before calling it a crash.
                status = ReadCurrentStatus();
                Finish(status != null && status.IsFinished ? status : Crashed());
                return;
            }

            if (status != null)
            {
                int progressId = SessionState.GetInt(k_ProgressIdKey, -1);
                Progress.Report(progressId, status.Progress, status.Stage);
                Changed?.Invoke();
            }
        }

        private static BuildStatus Crashed()
        {
            var status = new BuildStatus
            {
                RunId = RunId,
                State = BuildStatus.FAILED,
                Stage = "Failed",
                Message = "The build tool stopped without reporting a result; the log may say why.",
            };
            status.Write();
            return status;
        }

        /// <summary>status.json, if it belongs to the current run; an older run's file is ignored.</summary>
        private static BuildStatus ReadCurrentStatus()
        {
            BuildStatus status = BuildStatus.Read();
            return status != null && status.RunId == RunId ? status : null;
        }

        /// <summary>Whether the process started for this run still runs; a reused process ID doesn't count.</summary>
        private static bool IsToolAlive()
        {
            try
            {
                using (Process process = Process.GetProcessById(SessionState.GetInt(k_ProcessIdKey, 0)))
                {
                    string started = process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
                    return !process.HasExited && started == SessionState.GetString(k_ProcessStartKey, "");
                }
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException || exception is Win32Exception)
            {
                return false;
            }
        }

        private static GenerationResult Finish(BuildStatus status)
        {
            EditorApplication.update -= Poll;
            EditorApplication.quitting -= Cancel;
            int progressId = SessionState.GetInt(k_ProgressIdKey, -1);
            string elapsed = Elapsed();
            SessionState.EraseString(k_RunIdKey);
            SessionState.EraseInt(k_ProcessIdKey);
            SessionState.EraseString(k_ProcessStartKey);
            SessionState.EraseString(k_StartedAtKey);
            SessionState.EraseInt(k_ProgressIdKey);
            bool open = SessionState.GetBool(k_OpenWhenDoneKey, false);
            string profile = SessionState.GetString(k_ProfileKey, "");
            SessionState.EraseBool(k_OpenWhenDoneKey);
            SessionState.EraseString(k_ProfileKey);

            if (Progress.Exists(progressId))
            {
                Progress.Finish(progressId, status.State == BuildStatus.SUCCEEDED ? Progress.Status.Succeeded
                    : status.State == BuildStatus.CANCELLED ? Progress.Status.Canceled : Progress.Status.Failed);
            }

            string log = WorkFolder.LogFile;
            switch (status.State)
            {
                case BuildStatus.SUCCEEDED when status.Warnings == 0:
                    Debug.Log($"Easy DocFX generated the documentation in {elapsed}: {status.OutputFolder}");
                    break;
                case BuildStatus.SUCCEEDED:
                    Debug.LogWarning($"Easy DocFX generated the documentation in {elapsed} with {status.Warnings} warning(s), listed in Tools > Documentation > Log. Site: {status.OutputFolder}");
                    break;
                case BuildStatus.CANCELLED:
                    Debug.Log("Easy DocFX: documentation generation was cancelled.");
                    break;
                default:
                    Debug.LogError($"Easy DocFX couldn't generate the documentation: {status.Message}\nTools > Documentation > Log lists the problems; the full log is {log}.");
                    break;
            }

            Changed?.Invoke();
            var state = status.State == BuildStatus.SUCCEEDED ? GenerationState.Succeeded
                : status.State == BuildStatus.CANCELLED ? GenerationState.Cancelled : GenerationState.Failed;
            var result = new GenerationResult(profile, state, status.Message, status.Warnings, status.Errors, status.OutputFolder, WorkFolder.LogFile);
            EasyDocFXEvents.RaiseGenerationFinished(result);
            if (open && state == GenerationState.Succeeded)
            {
                Application.OpenURL(PreviewServer.PageUrl(status.OutputFolder));
            }

            return result;
        }

        private static string Elapsed()
        {
            if (!long.TryParse(SessionState.GetString(k_StartedAtKey, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks))
            {
                return "unknown time";
            }

            TimeSpan elapsed = DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
            return elapsed.TotalMinutes >= 1 ? $"{(int)elapsed.TotalMinutes} min {elapsed.Seconds} s" : $"{elapsed.TotalSeconds:0} s";
        }
    }
}
