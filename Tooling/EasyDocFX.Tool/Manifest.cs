using System.Text.Json;
using System.Text.Json.Serialization;

namespace EasyDocFX.Tool;

/// <summary>
/// What the editor's collect stage hands to the tool: everything Unity knows that the tool can't find
/// out alone. It is the contract between the two stages, so any change bumps <see cref="SCHEMA_VERSION"/>
/// and updates the editor's copy (EasyDocFX.Manifest) in the same change.
/// </summary>
internal sealed record Manifest
{
    public const int SCHEMA_VERSION = 1;

    public int SchemaVersion { get; init; }

    /// <summary>Absolute path of the Unity project.</summary>
    public required string ProjectFolder { get; init; }

    /// <summary>Absolute path where the site is written.</summary>
    public required string OutputFolder { get; init; }

    public required string SiteTitle { get; init; }

    public required IReadOnlyList<ManifestAssembly> Assemblies { get; init; }

    // Property names as declared (PascalCase), matching the field names Unity's JsonUtility writes.
    private static readonly JsonSerializerOptions s_JsonOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    };

    /// <summary>Reads a manifest, refusing a schema version this tool wasn't written for.</summary>
    /// <exception cref="ToolException">The file is missing, unreadable or from another version.</exception>
    public static Manifest Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new ToolException($"The manifest {path} doesn't exist. Generate from the Unity editor, or run it in batchmode, to write it.");
        }

        Manifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path), s_JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new ToolException($"The manifest {path} can't be read ({exception.Message}). Generate again to rewrite it.");
        }

        if (manifest == null || manifest.SchemaVersion != SCHEMA_VERSION)
        {
            throw new ToolException($"The manifest {path} has schema version {manifest?.SchemaVersion}, but this tool reads version {SCHEMA_VERSION}. "
                + "The package's editor code and its Tools~ folder come from different versions: reinstall the package.");
        }

        if (manifest.Assemblies.Count == 0)
        {
            throw new ToolException("No assemblies were selected to document. Pick at least one in Project Settings > Easy DocFX.");
        }

        return manifest;
    }
}

/// <summary>One assembly to document, as Unity compiles it.</summary>
internal sealed record ManifestAssembly
{
    public required string Name { get; init; }

    /// <summary>Absolute paths of the C# files.</summary>
    public required IReadOnlyList<string> SourceFiles { get; init; }

    /// <summary>Absolute paths of every referenced DLL, other project assemblies included.</summary>
    public required IReadOnlyList<string> References { get; init; }

    public IReadOnlyList<string> Defines { get; init; } = [];

    /// <summary>Roslyn analyzers and source generators Unity runs, so generated members are documented too.</summary>
    public IReadOnlyList<string> Analyzers { get; init; } = [];

    public string LanguageVersion { get; init; } = "latest";

    public bool AllowUnsafeCode { get; init; }
}
