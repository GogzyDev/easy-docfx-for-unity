using System.Text.Json;

namespace EasyDocFX.Tool;

/// <summary>
/// The run's state in <c>status.json</c>, the only channel back to the editor: the tool's output is never
/// piped into Unity, so a domain reload can't cut it. The editor (EasyDocFX.BuildStatus), batchmode and the
/// CLI read the same file, so field names and <see cref="State"/> values never change meaning once released.
/// </summary>
internal sealed record BuildStatus
{
    public const int SCHEMA_VERSION = 1;

    public const string RUNNING = "running";
    public const string SUCCEEDED = "succeeded";
    public const string FAILED = "failed";

    public int SchemaVersion { get; init; } = SCHEMA_VERSION;

    /// <summary>Set by the editor for each run, so it never mistakes an older file for the current run.</summary>
    public required string RunId { get; init; }

    /// <summary><see cref="RUNNING"/>, <see cref="SUCCEEDED"/> or <see cref="FAILED"/>; the editor adds "cancelled".</summary>
    public required string State { get; init; }

    /// <summary>What the tool is doing, in words for a progress bar.</summary>
    public string Stage { get; init; } = "";

    /// <summary>0 to 1, at the start of <see cref="Stage"/>.</summary>
    public double Progress { get; init; }

    /// <summary>Why the run failed, in words for the user; empty otherwise.</summary>
    public string Message { get; init; } = "";

    public int Warnings { get; init; }

    public int Errors { get; init; }

    public string OutputFolder { get; init; } = "";

    public int ExitCode { get; init; }

    // Property names as declared (PascalCase), matching the field names the editor's JsonUtility reads.
    private static readonly JsonSerializerOptions s_JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Replaces the file in one step, so a reader never sees half of it.</summary>
    public void Write(string path)
    {
        string temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this, s_JsonOptions));
        File.Move(temporaryPath, path, overwrite: true);
    }
}
