using System.Text.Json;
using System.Text.Json.Nodes;

namespace EasyDocFX.Tool;

/// <summary>
/// Writes <c>docfx.json</c> and the build's staging pages from the manifest. The file is rewritten on every
/// run and never edited by hand; it stays in <c>Library/EasyDocFX/</c> as a record of what DocFX was given.
/// </summary>
internal static class DocfxConfig
{
    private static readonly JsonSerializerOptions s_JsonOptions = new() { WriteIndented = true };

    /// <param name="templatesFolder">The docfx package's templates folder; DocFX only finds its templates by path when hosted.</param>
    public static void Write(Manifest manifest, WorkFolder work, string templatesFolder)
    {
        var config = new JsonObject
        {
            ["metadata"] = new JsonArray(new JsonObject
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
            }),
            ["build"] = new JsonObject
            {
                ["content"] = new JsonArray(new JsonObject
                {
                    ["src"] = Relative(work, work.StagingFolder),
                    ["files"] = new JsonArray("**/*.yml", "**/*.md"),
                }),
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
        WriteStagingPages(manifest, work);
    }

    /// <summary>
    /// The landing page and the navbar. DocFX doesn't remove API files of deleted types, so the API folder
    /// starts empty on every run.
    /// </summary>
    private static void WriteStagingPages(Manifest manifest, WorkFolder work)
    {
        if (Directory.Exists(work.StagingFolder))
        {
            Directory.Delete(work.StagingFolder, recursive: true);
        }

        Directory.CreateDirectory(work.ApiFolder);
        File.WriteAllText(Path.Combine(work.StagingFolder, "index.md"), $"# {manifest.SiteTitle}\n\nBrowse the [API reference](api/index.md).\n");
        File.WriteAllText(Path.Combine(work.StagingFolder, "toc.yml"), "- name: API\n  href: api/\n  homepage: api/index.md\n");
        File.WriteAllText(Path.Combine(work.ApiFolder, "index.md"), "# API reference\n\nPick a namespace or type from the list.\n");
    }

    private static string Relative(WorkFolder work, string path) => Path.GetRelativePath(work.Root, path).Replace('\\', '/');
}
