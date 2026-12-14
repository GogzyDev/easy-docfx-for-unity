namespace EasyDocFX.Tool;

/// <summary>
/// <c>build</c>: turns a manifest into a site. Progress and the result go to <c>status.json</c> and the full
/// log to <c>build.log</c>, both next to the manifest, because the editor may reload or restart while this
/// runs and can only read files.
/// </summary>
internal static class BuildCommand
{
    public static async Task<int> RunAsync(string manifestFile, string runId)
    {
        var work = new WorkFolder(Path.GetDirectoryName(Path.GetFullPath(manifestFile))!);
        Directory.CreateDirectory(work.Root);
        using var logFile = new StreamWriter(work.LogFile, append: false) { AutoFlush = true };
        TextWriter log = TextWriter.Synchronized(logFile);

        // DocFX logs through the console; nothing reads this process's output, so the console is the log.
        Console.SetOut(log);
        Console.SetError(log);

        var counts = new Diagnostics();
        string outputFolder = "";
        void Report(string state, string stage, double progress, string message = "", int exitCode = 0)
        {
            if (state != BuildStatus.RUNNING)
            {
                // Before the final status, so the editor finds it complete once the run is over.
                counts.Write(work.DiagnosticsFile);
            }

            new BuildStatus
            {
                RunId = runId,
                State = state,
                Stage = stage,
                Progress = progress,
                Message = message,
                Warnings = counts.Warnings,
                Errors = counts.Errors,
                OutputFolder = outputFolder,
                ExitCode = exitCode,
            }.Write(work.StatusFile);
        }

        void Stage(string stage, double progress)
        {
            log.WriteLine($"## {stage}");
            Report(BuildStatus.RUNNING, stage, progress);
        }

        try
        {
            Stage("Reading the manifest", 0);
            Manifest manifest = Manifest.Load(manifestFile);
            outputFolder = manifest.OutputFolder;
            if (!DocfxHost.IsInstalled)
            {
                Stage($"Installing DocFX {DocfxHost.Version} (first run only)", 0.01);
                DocfxHost.Install(log);
            }

            DocfxHost.Initialize();
            log.WriteLine($"DocFX {DocfxHost.Version}, {manifest.Assemblies.Count} assemblies");

            Stage("Writing project files", 0.02);
            var site = new SiteContent(manifest, work, log, counts);
            site.CreateStarterFiles();
            site.WriteStaging();
            var template = new SiteTemplate(manifest, work, log, counts);
            template.Write(DocfxHost.TemplatesFolder);
            List<string> xrefMaps = await XrefMapsAsync(manifest, log, counts);
            DocfxConfig.Write(manifest, work, site, template, DocfxHost.TemplatesFolder, xrefMaps);

            if (site.HasApi)
            {
                ProjectFiles.Write(manifest, work);
                Stage("Reading the API", 0.05);
                var filter = new ApiFilter(manifest);
                var pages = new ApiPages(manifest);
                await DocfxRunner.ExtractMetadataAsync(work.DocfxConfigFile, filter, pages, counts);
                ThrowOnErrors(counts, "Reading the API");
                log.WriteLine(filter.Summary);
                log.WriteLine(pages.Rewrite(work.ApiFolder));
            }

            Stage("Building the site", 0.8);
            OutputFolder.Prepare(manifest.OutputFolder);
            await DocfxRunner.BuildSiteAsync(work.DocfxConfigFile, counts);
            ThrowOnErrors(counts, "Building the site");
            template.FinishSite();

            string summary = $"Built the site in {outputFolder} with {counts.Warnings} warning(s).";
            log.WriteLine(summary);
            Report(BuildStatus.SUCCEEDED, "Done", 1, summary);
            return ExitCodes.SUCCESS;
        }
        catch (ToolException exception)
        {
            log.WriteLine($"error: {exception.Message}");
            Report(BuildStatus.FAILED, "Failed", 1, exception.Message, ExitCodes.FAILED);
            return ExitCodes.FAILED;
        }
        catch (Exception exception)
        {
            log.WriteLine($"error: {exception}");
            Report(BuildStatus.FAILED, "Failed", 1, $"Easy DocFX stopped on an unexpected error: {exception.Message} The log has the details; please report it with the log attached.", ExitCodes.FAILED);
            return ExitCodes.FAILED;
        }
    }

    /// <summary>The cross-reference list as DocFX takes it; the Unity entry becomes the cached map, if there is one.</summary>
    private static async Task<List<string>> XrefMapsAsync(Manifest manifest, TextWriter log, Diagnostics counts)
    {
        var maps = new List<string>();
        foreach (CrossReference reference in manifest.CrossReferences)
        {
            string? map = reference.Kind == CrossReferenceKind.Unity ? await UnityXrefMap.GetAsync(manifest.UnityVersion, log, counts) : reference.Value;
            if (!string.IsNullOrWhiteSpace(map))
            {
                maps.Add(map);
            }
        }

        return maps;
    }

    private static void ThrowOnErrors(Diagnostics counts, string stage)
    {
        if (counts.Errors > 0)
        {
            throw new ToolException($"{stage} failed with {counts.Errors} error(s); the log lists them.");
        }
    }
}
