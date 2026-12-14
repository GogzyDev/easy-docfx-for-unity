using System.Runtime.CompilerServices;
using Docfx;
using Docfx.Common;
using Docfx.Dotnet;

namespace EasyDocFX.Tool;

/// <summary>
/// The only code that touches DocFX types. Its methods stay out of line so their callers compile, and run,
/// before <see cref="DocfxHost.Initialize"/> has made DocFX loadable.
/// </summary>
internal static class DocfxRunner
{
    /// <summary>Reads the projects in the config's metadata section and writes the API YAML.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Task ExtractMetadataAsync(string configFile, ApiFilter filter, ApiPages pages, LogCounts counts)
    {
        var options = new DotnetApiOptions
        {
            IncludeApi = symbol =>
            {
                pages.Observe(symbol);
                return filter.Decide(symbol) switch
                {
                    true => SymbolIncludeState.Include,
                    false => SymbolIncludeState.Exclude,
                    null => SymbolIncludeState.Default,
                };
            },
            IncludeAttribute = attribute => filter.IsHiddenAttribute(attribute) ? SymbolIncludeState.Exclude : SymbolIncludeState.Default,
        };
        return WithCountsAsync(counts, () => DotnetApiCatalog.GenerateManagedReferenceYamlFiles(configFile, options));
    }

    /// <summary>Builds the site from the config's build section.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Task BuildSiteAsync(string configFile, LogCounts counts)
    {
        return WithCountsAsync(counts, () => Docset.Build(configFile));
    }

    private static async Task WithCountsAsync(LogCounts counts, Func<Task> run)
    {
        var listener = new CountingListener(counts);
        Logger.RegisterListener(listener);
        try
        {
            await run();
        }
        finally
        {
            Logger.UnregisterListener(listener);
        }
    }

    /// <summary>
    /// Counts warnings and errors. DocFX writes the lines itself, through the console listener it registers
    /// on every call, and the console goes to the log (see <see cref="BuildCommand"/>).
    /// </summary>
    private sealed class CountingListener(LogCounts counts) : ILoggerListener
    {
        public void WriteLine(ILogItem item)
        {
            if (item.LogLevel == LogLevel.Warning)
            {
                Interlocked.Increment(ref counts.Warnings);
            }
            else if (item.LogLevel == LogLevel.Error)
            {
                Interlocked.Increment(ref counts.Errors);
            }
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}

/// <summary>Warnings and errors of a run, DocFX's and the tool's own.</summary>
internal sealed class LogCounts
{
    public int Warnings;
    public int Errors;

    /// <summary>Logs one of the tool's own warnings and counts it.</summary>
    public void Warn(TextWriter log, string message)
    {
        log.WriteLine($"warning: {message}");
        Interlocked.Increment(ref Warnings);
    }
}
