using System.Text.Json;
using System.Text.Json.Nodes;

namespace EasyDocFX.Tool;

/// <summary>
/// Writes <c>docfx.json</c> from the manifest and the site's sections. The file is rewritten on every
/// run and never edited by hand; it stays in <c>Library/EasyDocFX/</c> as a record of what DocFX was given.
/// </summary>
internal static class DocfxConfig
{
    /// <summary>The namespace pages list types outside any namespace under (uids Global.Type); the editor's SiteIndex uses it too.</summary>
    public const string GLOBAL_NAMESPACE_ID = "Global";

    private static readonly JsonSerializerOptions s_JsonOptions = new() { WriteIndented = true };

    /// <param name="templatesFolder">The docfx package's templates folder; DocFX only finds its templates by path when hosted.</param>
    /// <param name="xrefMaps">The cross-reference maps: URLs and absolute file paths.</param>
    public static void Write(Manifest manifest, WorkFolder work, SiteContent site, SiteTemplate template, string templatesFolder, IEnumerable<string> xrefMaps)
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
            ["metadata"] = site.HasApi ? new JsonArray(Metadata(manifest, work)) : new JsonArray(),
            ["build"] = new JsonObject
            {
                ["content"] = content,
                ["resource"] = resource,
                ["output"] = manifest.OutputFolder,
                ["template"] = new JsonArray(Path.Combine(templatesFolder, "default"), Path.Combine(templatesFolder, "modern"), work.TemplateFolder),
                ["xref"] = new JsonArray(xrefMaps.Select(map => (JsonNode)map).ToArray()),
                ["disableGitFeatures"] = !manifest.SourceLinks,
                ["globalMetadata"] = GlobalMetadata(manifest, template),
            },
        };

        Directory.CreateDirectory(work.Root);
        File.WriteAllText(work.DocfxConfigFile, config.ToJsonString(s_JsonOptions));
    }

    /// <summary>The template's settings, for every page.</summary>
    private static JsonObject GlobalMetadata(Manifest manifest, SiteTemplate template)
    {
        var metadata = new JsonObject
        {
            ["_appTitle"] = manifest.SiteTitle,
            ["_appName"] = manifest.SiteTitle,
            ["_enableSearch"] = Shows(PageElement.Search),
            ["_disableNavbar"] = !Shows(PageElement.Navbar),
            ["_disableBreadcrumb"] = !Shows(PageElement.Breadcrumbs),
            ["_disableToc"] = !Shows(PageElement.TableOfContents),
            ["_disableTocFilter"] = !Shows(PageElement.TableOfContentsFilter),
            ["_disableAffix"] = !Shows(PageElement.RightRail),
            ["_disableNextArticle"] = !Shows(PageElement.NextPrevious),
            ["_disableContribution"] = !manifest.SourceLinks,
        };
        Add("_appLogoPath", template.LogoPath);
        Add("_appFaviconPath", template.FaviconPath);
        Add("_appFooter", template.Footer);
        if (manifest.SourceLinks && (manifest.RepositoryUrl.Length > 0 || manifest.RepositoryBranch.Length > 0))
        {
            // Read for "Edit this page"; ApiPages does the same for the API's "View source".
            var contribute = new JsonObject();
            if (manifest.RepositoryUrl.Length > 0)
            {
                contribute["repo"] = manifest.RepositoryUrl;
            }

            if (manifest.RepositoryBranch.Length > 0)
            {
                contribute["branch"] = manifest.RepositoryBranch;
            }

            metadata["_gitContribute"] = contribute;
        }

        return metadata;

        bool Shows(PageElement element) => manifest.PageElements.Contains(element);

        void Add(string key, string value)
        {
            if (value.Length > 0)
            {
                metadata[key] = value;
            }
        }
    }

    private static JsonObject Metadata(Manifest manifest, WorkFolder work)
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
            // Without git features the YAML has no repository, so pages get no "View source" links.
            ["disableGitFeatures"] = !manifest.SourceLinks,
            // Without an ID DocFX skips types outside any namespace, as many Unity scripts are.
            ["globalNamespaceId"] = GLOBAL_NAMESPACE_ID,
        };
    }

    private static string Relative(WorkFolder work, string path) => Path.GetRelativePath(work.Root, path).Replace('\\', '/');
}
