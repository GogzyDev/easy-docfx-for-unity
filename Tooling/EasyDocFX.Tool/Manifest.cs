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

    /// <summary>The lowest visibility documented without a rule.</summary>
    public ApiScope ApiScope { get; init; } = ApiScope.Public;

    /// <summary>Whether explicit interface implementations are documented when their interface is.</summary>
    public bool ExplicitInterfaceImplementations { get; init; } = true;

    /// <summary>The enabled include and exclude rules, in the order the user listed them.</summary>
    public IReadOnlyList<ApiRule> Rules { get; init; } = [];

    /// <summary>Absolute path of the Markdown file used as the site's home page; empty for a generated one.</summary>
    public string HomePage { get; init; } = "";

    /// <summary>The navbar, in order. Without the API section no API is generated.</summary>
    public IReadOnlyList<SiteSection> Sections { get; init; } = [new SiteSection { Name = "API", Kind = SectionKind.Api }];

    // Property names as declared (PascalCase), matching the field names Unity's JsonUtility writes; enums by
    // name, which the editor writes as strings so the file stays readable.
    private static readonly JsonSerializerOptions s_JsonOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Writes the manifest the way the editor does; for tests and tools that build one by hand.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, s_JsonOptions);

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

        if (manifest.Assemblies.Count == 0 && manifest.Sections.Any(section => section.Kind == SectionKind.Api))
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

/// <summary>The lowest visibility documented, from most to least restrictive.</summary>
internal enum ApiScope
{
    /// <summary>Public types and members only.</summary>
    Public,

    /// <summary>Also protected and protected internal: what code in other assemblies can reach by inheriting.</summary>
    Protected,

    /// <summary>Also internal and private protected: everything the assembly itself can reach.</summary>
    Internal,

    /// <summary>Everything.</summary>
    Private,
}

internal enum RuleAction
{
    Include,
    Exclude,
}

internal enum RuleMatch
{
    /// <summary>An attribute or one derived from it, optionally with constructor arguments: <c>EditorBrowsable(Never)</c>.</summary>
    Attribute,

    /// <summary>A namespace and the namespaces inside it; <c>*</c> and <c>?</c> allowed.</summary>
    Namespace,

    /// <summary>The symbol's name or full name; <c>*</c> and <c>?</c> allowed.</summary>
    NamePattern,

    /// <summary>
    /// The files that declare the symbol, relative to the project; <c>*</c> stays within a folder and <c>**</c>
    /// crosses folders. A pattern without <c>/</c> matches the file name in any folder.
    /// </summary>
    SourcePath,
}

internal enum RuleTarget
{
    Types,
    Members,
    Both,
}

/// <summary>One include or exclude rule from the settings.</summary>
internal sealed record ApiRule
{
    public RuleAction Action { get; init; }

    public RuleMatch MatchBy { get; init; }

    public required string Value { get; init; }

    public RuleTarget AppliesTo { get; init; } = RuleTarget.Both;
}

internal enum SectionKind
{
    /// <summary>The generated API reference.</summary>
    Api,

    /// <summary>Markdown pages from a folder.</summary>
    Folder,
}

/// <summary>One top-level section of the site.</summary>
internal sealed record SiteSection
{
    public required string Name { get; init; }

    public SectionKind Kind { get; init; } = SectionKind.Folder;

    /// <summary>Absolute path of a folder section's pages; empty for the API.</summary>
    public string Folder { get; init; } = "";
}
