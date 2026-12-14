using System.Text.Json;
using System.Text.RegularExpressions;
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
    public static Task ExtractMetadataAsync(string configFile, ApiFilter filter, ApiPages pages, Diagnostics counts)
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
        return WithCountsAsync(configFile, counts, () => DotnetApiCatalog.GenerateManagedReferenceYamlFiles(configFile, options));
    }

    /// <summary>Builds the site from the config's build section.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Task BuildSiteAsync(string configFile, Diagnostics counts)
    {
        return WithCountsAsync(configFile, counts, () => Docset.Build(configFile));
    }

    private static async Task WithCountsAsync(string configFile, Diagnostics counts, Func<Task> run)
    {
        var listener = new CountingListener(counts, Path.GetDirectoryName(Path.GetFullPath(configFile))!);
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
    private sealed class CountingListener(Diagnostics diagnostics, string configFolder) : ILoggerListener
    {
        public void WriteLine(ILogItem item)
        {
            if (item.LogLevel is LogLevel.Warning or LogLevel.Error)
            {
                string message = item.Message ?? "";
                string? file = item.File;
                string? line = item.Line;
                if (string.IsNullOrEmpty(file) && s_DefinedIn.Match(message) is { Success: true } match)
                {
                    file = match.Groups["file"].Value;
                    line = match.Groups["line"].Value;
                }

                diagnostics.Add(new Diagnostic
                {
                    Level = item.LogLevel == LogLevel.Warning ? Diagnostic.WARNING : Diagnostic.ERROR,
                    Code = item.Code ?? "",
                    Message = message,
                    File = FullPath(file),
                    Line = int.TryParse(line, out int number) ? number : 0,
                });
            }
        }

        // Warnings about XML comments name their file only in the message: "... defined in /path/A.cs Line 2."
        private static readonly Regex s_DefinedIn = new(@" defined in (?<file>.+) Line (?<line>\d+)\.?$");

        /// <summary>DocFX names files relative to docfx.json, sometimes with its "~/" prefix.</summary>
        private string FullPath(string? file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return "";
            }

            file = file.StartsWith("~/", StringComparison.Ordinal) ? file[2..] : file;
            return Path.GetFullPath(Path.Combine(configFolder, file));
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}

/// <summary>
/// The warnings and errors of a run, DocFX's and the tool's own. Written to <c>diagnostics.json</c> so the editor can
/// list them with links to the files they're about, without reading the log's text.
/// </summary>
internal sealed class Diagnostics
{
    private readonly List<Diagnostic> m_Items = [];

    public int Warnings => Count(Diagnostic.WARNING);

    public int Errors => Count(Diagnostic.ERROR);

    /// <summary>A copy of the items so far, errors first.</summary>
    public IReadOnlyList<Diagnostic> Items
    {
        get
        {
            lock (m_Items)
            {
                return m_Items.OrderBy(item => item.Level == Diagnostic.ERROR ? 0 : 1).ToList();
            }
        }
    }

    public void Add(Diagnostic diagnostic)
    {
        lock (m_Items)
        {
            m_Items.Add(diagnostic);
        }
    }

    /// <summary>Logs one of the tool's own warnings and keeps it.</summary>
    public void Warn(TextWriter log, string message, string file = "")
    {
        log.WriteLine($"warning: {message}");
        Add(new Diagnostic { Level = Diagnostic.WARNING, Message = message, File = file });
    }

    public void Write(string path)
    {
        lock (m_Items)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(m_Items, s_JsonOptions));
        }
    }

    private int Count(string level)
    {
        lock (m_Items)
        {
            return m_Items.Count(item => item.Level == level);
        }
    }

    private static readonly JsonSerializerOptions s_JsonOptions = new() { WriteIndented = true };
}

/// <summary>One warning or error; the editor's EasyDocFX.Diagnostic reads it. File is absolute, or empty.</summary>
internal sealed record Diagnostic
{
    public const string WARNING = "warning";
    public const string ERROR = "error";

    public required string Level { get; init; }

    public string Code { get; init; } = "";

    public required string Message { get; init; }

    public string File { get; init; } = "";

    public int Line { get; init; }
}
