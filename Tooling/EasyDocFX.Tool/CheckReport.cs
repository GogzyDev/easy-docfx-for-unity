using System.Reflection;
using System.Text.Json;

namespace EasyDocFX.Tool;

/// <summary>
/// <c>check</c>: what the editor's Doctor needs from the tool, printed as one JSON object. Running it at all
/// proves the tool starts on the user's .NET; the rest is what only the tool knows, such as the pinned DocFX
/// version and where it is installed. It is a short command the editor waits for, unlike <c>build</c>, whose
/// results go through files. Field names are read by the editor's EasyDocFX.ToolCheck.
/// </summary>
internal sealed record CheckReport
{
    public required string ToolVersion { get; init; }

    public required string DocfxVersion { get; init; }

    public required string DocfxFolder { get; init; }

    public required bool DocfxInstalled { get; init; }

    /// <summary>Where DocFX and the Unity xref maps are downloaded, for all projects of this user.</summary>
    public required string DownloadsFolder { get; init; }

    /// <summary>The Unity versions (major.minor) whose xref map is cached.</summary>
    public required IReadOnlyList<string> UnityXrefMaps { get; init; }

    public static CheckReport Create() => new()
    {
        ToolVersion = typeof(CheckReport).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown",
        DocfxVersion = DocfxHost.Version,
        DocfxFolder = DocfxHost.InstallFolder,
        DocfxInstalled = DocfxHost.IsInstalled,
        DownloadsFolder = DocfxHost.UserDataFolder,
        UnityXrefMaps = UnityXrefMap.CachedVersions(),
    };

    public string ToJson() => JsonSerializer.Serialize(this);
}
