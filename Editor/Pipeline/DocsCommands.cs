using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Unity.Pipeline.Commands;
using UnityEditor;

namespace EasyDocFX
{
    /// <summary>
    /// The Unity CLI's <c>unity command docs …</c> commands, so scripts and agents can drive generation in an open
    /// editor. This assembly compiles only when the project has com.unity.pipeline, which stays optional; the
    /// commands are thin and call the same code as the editor's buttons and batchmode.
    /// </summary>
    internal static class DocsCommands
    {
        private const string k_Group = "docs";

        [CliGroupCommand(k_Group, "Generate the documentation and wait for it. Builds the active profile unless --profile names another.",
            Effect = CommandEffect.Destructive)]
        internal static async Task<ExitCode> Generate(
            CommandContext cmd,
            [CliArg("profile", "The profile to build; the active one if left out.")] string profile = null,
            [CliArg("output-path", "The folder the site goes to, relative to the project; the profile's if left out.")] string outputPath = null,
            [CliArg("warnings-as-errors", "Fail when the build has warnings.")] bool warningsAsErrors = false,
            [CliArg("collect-only", "Only write the manifest, for a build that runs elsewhere with dotnet.")] bool collectOnly = false,
            [CliArg("timeout", "Seconds to wait (default 600). The build goes on after that; docs status shows when it ends.")] double timeout = 600)
        {
            Profile chosen;
            try
            {
                chosen = EasyDocFXGenerator.Find(profile);
            }
            catch (ArgumentException exception)
            {
                cmd.Log.Error(exception.Message);
                return ExitCode.InvalidUsage;
            }

            GenerationResult result = null;
            void OnFinished(GenerationResult finished) => result = finished;
            EasyDocFXEvents.GenerationFinished += OnFinished;
            try
            {
                var options = new RunOptions
                {
                    OutputFolder = outputPath ?? "",
                    WarningsAsErrors = warningsAsErrors,
                    CollectOnly = collectOnly,
                    CanAsk = false,
                };
                GenerationResult started = Generator.Start(chosen, options, wait: false);
                if (result == null && started.State == GenerationState.Failed)
                {
                    result = started;
                }

                // Reply slightly before the client's timeout, so it gets this answer rather than a timeout error.
                DateTime deadline = DateTime.UtcNow.AddSeconds(timeout - Math.Min(2, timeout * 0.1));
                while (result == null)
                {
                    if (cmd.CancellationToken.IsCancellationRequested)
                    {
                        Generator.Cancel();
                        cmd.Log.Error("Generation was cancelled.");
                        return ExitCode.Cancelled;
                    }

                    if (DateTime.UtcNow > deadline)
                    {
                        cmd.Log.Error($"Generation is still running after {timeout:0} s; docs status shows when it ends.");
                        return ExitCode.TimedOut;
                    }

                    await Task.Yield();
                }
            }
            finally
            {
                EasyDocFXEvents.GenerationFinished -= OnFinished;
            }

            cmd.Result.Write(new
            {
                profile = result.Profile,
                state = result.State.ToString(),
                message = result.Message,
                warnings = result.Warnings,
                errors = result.Errors,
                siteFolder = result.SiteFolder,
                logFile = result.LogFile,
            });
            if (result.State == GenerationState.Succeeded)
            {
                return ExitCode.Success;
            }

            cmd.Log.Error(result.Message);
            return result.State == GenerationState.Cancelled ? ExitCode.Cancelled : ExitCode.Failed;
        }

        [CliGroupCommand(k_Group, "Show whether a build is running, and the last build's result.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode Status(CommandContext cmd)
        {
            BuildStatus status = BuildStatus.Read();
            cmd.Result.Write(new
            {
                running = Generator.IsRunning,
                activeProfile = EasyDocFXGenerator.ActiveProfile,
                profiles = EasyDocFXGenerator.Profiles.ToArray(),
                state = status?.State ?? "",
                stage = status?.Stage ?? "",
                message = status?.Message ?? "",
                warnings = status?.Warnings ?? 0,
                errors = status?.Errors ?? 0,
                siteFolder = status?.OutputFolder ?? "",
                logFile = WorkFolder.LogFile,
            });
            return ExitCode.Success;
        }

        [CliGroupCommand(k_Group, "Serve a profile's generated site on localhost and return its address.", Effect = CommandEffect.Idempotent)]
        internal static ExitCode Serve(CommandContext cmd, [CliArg("profile", "The profile whose site to serve; the active one if left out.")] string profile = null)
        {
            Profile chosen;
            try
            {
                chosen = EasyDocFXGenerator.Find(profile);
            }
            catch (ArgumentException exception)
            {
                cmd.Log.Error(exception.Message);
                return ExitCode.InvalidUsage;
            }

            string siteFolder = System.IO.Path.GetFullPath(chosen.OutputFolder);
            if (!System.IO.File.Exists(System.IO.Path.Combine(siteFolder, "index.html")))
            {
                cmd.Log.Error($"{siteFolder} has no generated site yet; run docs generate first.");
                return ExitCode.NotFound;
            }

            string url = PreviewServer.PageUrl(siteFolder);
            cmd.Result.Write(new { url, siteFolder });
            return ExitCode.Success;
        }

        [CliGroupCommand(k_Group, "Check the documentation setup: .NET SDK, build tool, DocFX, assemblies and output folder.", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode Doctor(CommandContext cmd)
        {
            bool failed = false;
            foreach (DoctorCheck check in EasyDocFX.Doctor.Run())
            {
                failed |= check.Result == CheckResult.Failed;
                cmd.Result.WriteRecord(new { check = check.Title, result = check.Result.ToString(), message = check.Message });
            }

            if (failed)
            {
                cmd.Log.Error("Some checks failed; Tools > Documentation > Doctor offers fixes.");
                return ExitCode.Failed;
            }

            return ExitCode.Success;
        }
    }
}
