using System.Text.Json;
using System.Text.Json.Serialization;

namespace EasyDocFX.Tool;

/// <summary>
/// What the editor's collect stage hands to the tool: everything Unity knows that the tool can't find
/// out alone. It is the contract between the two stages, so any change bumps <see cref="SCHEMA_VERSION"/>
/// and updates the editor's copy (EasyDocFX.Manifest) in the same change.
/// </summary>
/// <remarks>
/// Paths may be relative, as a collect-only run writes them so the build can run on another machine or in
/// another container: <see cref="ProjectFolder"/> to the manifest's folder, every other path to the project.
/// <see cref="Load"/> makes them all absolute.
/// </remarks>
internal sealed record Manifest
{
    public const int SCHEMA_VERSION = 1;

    public int SchemaVersion { get; init; }

    /// <summary>The Unity project.</summary>
    public required string ProjectFolder { get; init; }

    /// <summary>Where the site is written.</summary>
    public required string OutputFolder { get; init; }

    public required string SiteTitle { get; init; }

    public required IReadOnlyList<ManifestAssembly> Assemblies { get; init; }

    /// <summary>The lowest visibility documented without a rule.</summary>
    public ApiScope ApiScope { get; init; } = ApiScope.Public;

    /// <summary>Whether explicit interface implementations are documented when their interface is.</summary>
    public bool ExplicitInterfaceImplementations { get; init; } = true;

    /// <summary>The enabled include and exclude rules, in the order the user listed them.</summary>
    public IReadOnlyList<ApiRule> Rules { get; init; } = [];

    /// <summary>The Markdown file used as the site's home page; empty for a generated one.</summary>
    public string HomePage { get; init; } = "";

    /// <summary>The navbar, in order. Without the API section no API is generated.</summary>
    public IReadOnlyList<SiteSection> Sections { get; init; } = [new SiteSection { Name = "API", Kind = SectionKind.Api }];

    /// <summary>The logo and favicon images; empty for DocFX's own.</summary>
    public string LogoFile { get; init; } = "";

    public string FaviconFile { get; init; } = "";

    /// <summary>Footer HTML with the tokens {date}, {version} and {unityVersion}; empty for DocFX's own footer.</summary>
    public string FooterText { get; init; } = "";

    /// <summary>The project's version (Player Settings), for the {version} token.</summary>
    public string ProjectVersion { get; init; } = "";

    /// <summary>The editor's version, such as 6000.6.7f1: the {unityVersion} token and which Unity xref map to use.</summary>
    public string UnityVersion { get; init; } = "";

    /// <summary>The page elements shown; the others are hidden.</summary>
    public IReadOnlyList<PageElement> PageElements { get; init; } = Enum.GetValues<PageElement>();

    /// <summary>"View source" and "Edit this page" links, from the git repository the files are in.</summary>
    public bool SourceLinks { get; init; } = true;

    /// <summary>Overrides the repository URL the source links use; empty to read it from git.</summary>
    public string RepositoryUrl { get; init; } = "";

    /// <summary>Overrides the branch the source links use; empty to read it from git.</summary>
    public string RepositoryBranch { get; init; } = "";

    public InheritanceLists InheritanceLists { get; init; } = InheritanceLists.Implementers;

    public InheritedMembers InheritedMembers { get; init; } = InheritedMembers.FromDocumentedTypes;

    /// <summary>Where links to other sites' APIs come from. The editor adds the Unity entry by default.</summary>
    public IReadOnlyList<CrossReference> CrossReferences { get; init; } = [];

    /// <summary>A folder with main.css and main.js layered over the site's look; empty for none.</summary>
    public string CustomTemplateFolder { get; init; } = "";

    /// <summary>Attributes left out of syntax blocks and attribute lists; attributes derived from them too.</summary>
    public IReadOnlyList<string> HiddenAttributes { get; init; } = [];

    public TooltipHandling TooltipHandling { get; init; } = TooltipHandling.SummaryOrRemarks;

    /// <summary>Whether a build with warnings fails, so CI catches missing comments and broken links. The site is still written.</summary>
    public bool WarningsAsErrors { get; init; }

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

        return manifest.WithAbsolutePaths(Path.GetDirectoryName(Path.GetFullPath(path))!);
    }

    /// <summary>A copy with every relative path made absolute; see the remarks on <see cref="Manifest"/>.</summary>
    private Manifest WithAbsolutePaths(string manifestFolder)
    {
        string project = Path.GetFullPath(Path.Combine(manifestFolder, ProjectFolder));
        string Absolute(string path) => path.Length == 0 ? path : Path.GetFullPath(Path.Combine(project, path));
        List<string> AllAbsolute(IEnumerable<string> paths) => paths.Select(Absolute).ToList();

        return this with
        {
            ProjectFolder = project,
            OutputFolder = Absolute(OutputFolder),
            HomePage = Absolute(HomePage),
            LogoFile = Absolute(LogoFile),
            FaviconFile = Absolute(FaviconFile),
            CustomTemplateFolder = Absolute(CustomTemplateFolder),
            Sections = Sections.Select(section => section with { Folder = Absolute(section.Folder) }).ToList(),
            CrossReferences = CrossReferences
                .Select(reference => reference.Kind == CrossReferenceKind.File ? reference with { Value = Absolute(reference.Value) } : reference)
                .ToList(),
            Assemblies = Assemblies.Select(assembly => assembly with
            {
                SourceFiles = AllAbsolute(assembly.SourceFiles),
                References = AllAbsolute(assembly.References),
                Analyzers = AllAbsolute(assembly.Analyzers),
            }).ToList(),
        };
    }
}

/// <summary>One assembly to document, as Unity compiles it.</summary>
internal sealed record ManifestAssembly
{
    public required string Name { get; init; }

    /// <summary>The C# files.</summary>
    public required IReadOnlyList<string> SourceFiles { get; init; }

    /// <summary>Every referenced DLL, other project assemblies included.</summary>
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

    /// <summary>The folder of a section's pages; empty for the API.</summary>
    public string Folder { get; init; } = "";
}

/// <summary>Parts of each page that can be hidden.</summary>
internal enum PageElement
{
    Search,
    Navbar,
    Breadcrumbs,
    TableOfContents,
    TableOfContentsFilter,
    RightRail,
    NextPrevious,
}

/// <summary>Which lists of related types API pages show.</summary>
internal enum InheritanceLists
{
    /// <summary>Neither implementing nor derived types.</summary>
    Off,

    /// <summary>Interface pages list the types that implement them.</summary>
    Implementers,

    /// <summary>Interface pages list implementing types, and class pages their derived types.</summary>
    ImplementersAndDerivedTypes,
}

/// <summary>Which inherited members API pages list.</summary>
internal enum InheritedMembers
{
    All,

    /// <summary>Only those inherited from types in this site, not from System.Object or MonoBehaviour.</summary>
    FromDocumentedTypes,
}

/// <summary>What to do with Unity's [Tooltip] texts.</summary>
internal enum TooltipHandling
{
    None,

    /// <summary>The tooltip becomes the summary of a member without one, or is added to its remarks.</summary>
    SummaryOrRemarks,
}

internal enum CrossReferenceKind
{
    /// <summary>The Unity Scripting Reference for the project's Unity version, downloaded and cached.</summary>
    Unity,

    /// <summary>An xrefmap.yml at a URL.</summary>
    Url,

    /// <summary>An xrefmap.yml on disk.</summary>
    File,
}

internal sealed record CrossReference
{
    public CrossReferenceKind Kind { get; init; }

    /// <summary>The URL or file path; empty for Unity.</summary>
    public string Value { get; init; } = "";
}
