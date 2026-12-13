using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace EasyDocFX
{
    /// <summary>
    /// Runs generation: collects the manifest, starts the tool with dotnet, and follows it until it ends.
    /// The editor button, the menu, batchmode and the CLI all come here. A run outlives domain reloads:
    /// what identifies it is kept in <see cref="SessionState"/>, and its progress and result are read from
    /// status.json, so after a reload the editor picks the run up again instead of losing or blocking it.
    /// </summary>
    [InitializeOnLoad]
    internal static class Generator
    {
        private const string k_RunIdKey = "EasyDocFX.RunId";
        private const string k_ProcessIdKey = "EasyDocFX.ProcessId";
        private const string k_ProcessStartKey = "EasyDocFX.ProcessStart";
        private const string k_StartedAtKey = "EasyDocFX.StartedAt";
        private const string k_ProgressIdKey = "EasyDocFX.ProgressId";
        private const double k_PollSeconds = 0.25;

        private static double s_NextPoll;

        // Set when this domain is about to unload; see OnProgressCancelled.
        private static bool s_Unloading;

        /// <summary>Raised when a run starts, advances or ends, so views can repaint.</summary>
        public static event Action Changed;

        static Generator()
        {
            if (IsRunning)
            {
                // The run started before this domain reload; follow it again once the editor is ready.
                EditorApplication.delayCall += Attach;
            }
        }

        public static bool IsRunning => !string.IsNullOrEmpty(RunId);

        private static string RunId => SessionState.GetString(k_RunIdKey, "");

        /// <summary>Starts a run in the background. Problems found before the tool starts go to the console.</summary>
        /// <returns>Whether the run started.</returns>
        public static bool Generate()
        {
            if (IsRunning)
            {
                Debug.LogWarning("Easy DocFX is already generating the documentation; wait for it to finish or cancel it.");
                return false;
            }

            string toolPath = PackagePaths.ToolPath;
            if (!File.Exists(toolPath))
            {
                Debug.LogError($"Easy DocFX can't generate: its build tool {toolPath} is missing. Reinstall the package "
                    + "(working on the package itself? run Tooling/publish-tool.sh).");
                return false;
            }

            Manifest manifest;
            var warnings = new List<string>();
            try
            {
                manifest = Collector.Collect(EasyDocFXSettings.instance, warnings);
                Collector.Write(manifest, WorkFolder.ManifestFile);
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError($"Easy DocFX can't generate: {exception.Message}");
                return false;
            }
            finally
            {
                foreach (string warning in warnings)
                {
                    Debug.LogWarning($"Easy DocFX: {warning} Fix the Assemblies list in Project Settings > Easy DocFX.");
                }
            }

            string runId = Guid.NewGuid().ToString("N");
            new BuildStatus { RunId = runId, State = BuildStatus.RUNNING, Stage = "Starting", OutputFolder = manifest.OutputFolder }.Write();
            Process process;
            try
            {
                process = StartTool(toolPath, WorkFolder.ManifestFile, runId);
            }
            catch (Win32Exception exception)
            {
                string message = $"the 'dotnet' command couldn't be started ({exception.Message}). Install the .NET SDK 10 or newer, "
                    + "and make sure 'dotnet' is on the PATH the editor was started with.";
                new BuildStatus { RunId = runId, State = BuildStatus.FAILED, Stage = "Failed", Message = message }.Write();
                Debug.LogError($"Easy DocFX can't generate: {message}");
                return false;
            }

            using (process)
            {
                SessionState.SetString(k_RunIdKey, runId);
                SessionState.SetInt(k_ProcessIdKey, process.Id);
                SessionState.SetString(k_ProcessStartKey, process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture));
                SessionState.SetString(k_StartedAtKey, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            }

            Attach();
            return true;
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
        /// into this process would break at the next domain reload.
        /// </summary>
        internal static Process StartTool(string toolPath, string manifestFile, string runId)
        {
            var startInfo = new ProcessStartInfo("dotnet", $"\"{toolPath}\" build --manifest \"{manifestFile}\" --run-id {runId}")
            {
                WorkingDirectory = Path.GetDirectoryName(manifestFile),
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            // The same log on every machine, whatever the user's language, and no first-run banners.
            startInfo.EnvironmentVariables["DOTNET_CLI_UI_LANGUAGE"] = "en";
            startInfo.EnvironmentVariables["DOTNET_NOLOGO"] = "1";
            startInfo.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            return Process.Start(startInfo);
        }

        private static void Attach()
        {
            if (!IsRunning)
            {
                return;
            }

            // A run followed again after a domain reload gets a new item; the old one died with its domain.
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
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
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

        private static void OnBeforeAssemblyReload()
        {
            s_Unloading = true;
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
                if (status == null || !status.IsFinished)
                {
                    status = new BuildStatus
                    {
                        RunId = RunId,
                        State = BuildStatus.FAILED,
                        Stage = "Failed",
                        Message = "The build tool stopped without reporting a result; the log may say why.",
                    };
                    status.Write();
                }

                Finish(status);
                return;
            }

            if (status != null)
            {
                int progressId = SessionState.GetInt(k_ProgressIdKey, -1);
                Progress.Report(progressId, status.Progress, status.Stage);
                Changed?.Invoke();
            }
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

        private static void Finish(BuildStatus status)
        {
            EditorApplication.update -= Poll;
            EditorApplication.quitting -= Cancel;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            int progressId = SessionState.GetInt(k_ProgressIdKey, -1);
            string elapsed = Elapsed();
            SessionState.EraseString(k_RunIdKey);
            SessionState.EraseInt(k_ProcessIdKey);
            SessionState.EraseString(k_ProcessStartKey);
            SessionState.EraseString(k_StartedAtKey);
            SessionState.EraseInt(k_ProgressIdKey);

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
                    Debug.LogWarning($"Easy DocFX generated the documentation in {elapsed} with {status.Warnings} warning(s), listed in {log}. Site: {status.OutputFolder}");
                    break;
                case BuildStatus.CANCELLED:
                    Debug.Log("Easy DocFX: documentation generation was cancelled.");
                    break;
                default:
                    Debug.LogError($"Easy DocFX couldn't generate the documentation: {status.Message}\nLog: {log}");
                    break;
            }

            Changed?.Invoke();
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
