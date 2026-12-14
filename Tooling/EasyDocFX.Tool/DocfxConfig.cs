using System.Text.Json;
using System.Text.Json.Nodes;

namespace EasyDocFX.Tool;

/// <summary>
/// Writes <c>docfx.json</c> from the manifest and the site's sections. The file is rewritten on every
/// run and never edited by hand; it stays in <c>Library/EasyDocFX/</c> as a record of what DocFX was given.
/// </summary>
internal static class DocfxConfig
{
    private static readonly JsonSerializerOptions s_JsonOptions = new() { WriteIndented = true };

    /// <param name="templatesFolder">The docfx package's templates folder; DocFX only finds its templates by path when hosted.</param>
    public static void Write(Manifest manifest, WorkFolder work, SiteContent site, string templatesFolder)
    {
        var content = new JsonArray(new JsonObject
        {
            // The navbar, the home page, generated tables of contents and the API.
            ["src"] = Relative(work, work.StagingFolder),
            ["files"] = new JsonArray("**/*.yml", "**/*.md"),
        });
        var resource = new JsonArray();
        site.AddInputs(content, resource);

        var config = new JsonObject
        {
            ["metadata"] = site.HasApi ? new JsonArray(Metadata(work)) : new JsonArray(),
            ["build"] = new JsonObject
            {
                ["content"] = content,
                ["resource"] = resource,
                ["output"] = manifest.OutputFolder,
                ["template"] = new JsonArray(Path.Combine(templatesFolder, "default"), Path.Combine(templatesFolder, "modern")),
                ["globalMetadata"] = new JsonObject
                {
                    ["_appTitle"] = manifest.SiteTitle,
                    ["_appName"] = manifest.SiteTitle,
                    ["_enableSearch"] = true,
                },
            },
        };

        Directory.CreateDirectory(work.Root);
        File.WriteAllText(work.DocfxConfigFile, config.ToJsonString(s_JsonOptions));
    }

    private static JsonObject Metadata(WorkFolder work)
    {
        return new JsonObject
        {
            ["src"] = new JsonArray(new JsonObject
            {
                ["src"] = Relative(work, work.ProjectsFolder),
                ["files"] = new JsonArray("*.csproj"),
            }),
            ["dest"] = Relative(work, work.ApiFolder),
            // The generated projects reference DLLs only, so a restore has nothing to do; skipping it saves a
            // "dotnet restore" process per assembly, which also prints past the log.
            ["noRestore"] = true,
            // ApiFilter decides about every symbol; DocFX must not drop private ones before asking it.
            ["includePrivateMembers"] = true,
        };
    }

    private static string Relative(WorkFolder work, string path) => Path.GetRelativePath(work.Root, path).Replace('\\', '/');
}
