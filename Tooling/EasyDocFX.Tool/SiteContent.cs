using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EasyDocFX.Tool;

/// <summary>
/// The site's sections: the navbar, a table of contents for each section, the home page, and the starter files
/// of a new setup. Writers only add Markdown files; nobody has to maintain a table of contents. For each folder:
/// <list type="number">
/// <item>a <c>toc.yml</c> there is used as written;</item>
/// <item>otherwise the pages and subfolders an <c>order.yml</c> lists come first, in its order, then the rest
/// alphabetically;</item>
/// <item>otherwise everything is alphabetical.</item>
/// </list>
/// Generated files go to the staging folder in <c>Library/</c>, never into the user's folders; DocFX reads each
/// section folder in place and maps it to the section's URL folder.
/// </summary>
internal sealed class SiteContent
{
    public const string TOC_FILE_NAME = "toc.yml";
    public const string ORDER_FILE_NAME = "order.yml";
    public const string INDEX_FILE_NAME = "index.md";
    public const string API_FOLDER = "api";

    /// <summary>The API index page's uid, so any page can link to it without a path into <c>Library/</c>.</summary>
    public const string API_INDEX_UID = "easydocfx-api";

    private readonly Manifest m_Manifest;
    private readonly WorkFolder m_Work;
    private readonly TextWriter m_Log;
    private readonly LogCounts m_Counts;

    public SiteContent(Manifest manifest, WorkFolder work, TextWriter log, LogCounts counts)
    {
        m_Manifest = manifest;
        m_Work = work;
        m_Log = log;
        m_Counts = counts;
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sections = new List<PlannedSection>();
        foreach (SiteSection section in manifest.Sections)
        {
            if (section.Kind == SectionKind.Api && sections.Any(planned => planned.IsApi))
            {
                Warn("The sections list has the API more than once; only the first is used.");
                continue;
            }

            string urlFolder = section.Kind == SectionKind.Api ? API_FOLDER : UniqueUrlFolder(section.Name, used);
            used.Add(urlFolder);
            sections.Add(new PlannedSection(section, urlFolder));
        }

        Sections = sections;
    }

    public IReadOnlyList<PlannedSection> Sections { get; }

    public bool HasApi => Sections.Any(section => section.IsApi);

    /// <summary>
    /// Gives a new setup something to build and edit: the home page and each section's folder, with an index
    /// page. Only what is missing is created, so a user's file is never overwritten.
    /// </summary>
    public void CreateStarterFiles()
    {
        foreach (PlannedSection section in Sections.Where(section => !section.IsApi && !Directory.Exists(section.Section.Folder)))
        {
            Directory.CreateDirectory(section.Section.Folder);
            File.WriteAllText(Path.Combine(section.Section.Folder, INDEX_FILE_NAME),
                $"# {section.Section.Name}\n\nAdd Markdown pages to this folder: each one appears in this section's table of contents. "
                + "Subfolders become groups. Name a group by giving its folder an index.md with a heading, and list names in an "
                + "order.yml to choose what comes first.\n");
            m_Log.WriteLine($"Created the section folder {section.Section.Folder} with a starter page.");
        }

        if (m_Manifest.HomePage.Length > 0 && !File.Exists(m_Manifest.HomePage))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(m_Manifest.HomePage)!);
            File.WriteAllText(m_Manifest.HomePage, LandingPage(Path.GetDirectoryName(m_Manifest.HomePage)!) + "\nEdit this page to introduce your project.\n");
            m_Log.WriteLine($"Created the home page {m_Manifest.HomePage}.");
        }
    }

    /// <summary>
    /// Writes the navbar, the generated tables of contents and, without a home page of the user's, a landing page
    /// into the staging folder. DocFX resolves links between source files, so every link points at the real file
    /// by a relative path, however far it is from <c>Library/</c>.
    /// </summary>
    public void WriteStaging()
    {
        // DocFX doesn't remove files of deleted pages or types, so staging starts empty on every run.
        string staging = m_Work.StagingFolder;
        if (Directory.Exists(staging))
        {
            Directory.Delete(staging, recursive: true);
        }

        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, TOC_FILE_NAME), Navbar());
        if (!HasOwnHomePage)
        {
            File.WriteAllText(Path.Combine(staging, INDEX_FILE_NAME), LandingPage(staging));
        }

        if (HasApi)
        {
            Directory.CreateDirectory(m_Work.ApiFolder);
            File.WriteAllText(Path.Combine(m_Work.ApiFolder, INDEX_FILE_NAME),
                $"---\nuid: {API_INDEX_UID}\n---\n\n# API reference\n\nPick a namespace or type from the list.\n");
        }

        foreach (PlannedSection section in Sections.Where(section => !section.IsApi && !HasOwnToc(section)))
        {
            string tocFolder = TocFolder(section);
            var toc = new StringBuilder();
            WriteFolder(toc, section.Section.Folder, tocFolder, 0);
            Directory.CreateDirectory(tocFolder);
            File.WriteAllText(Path.Combine(tocFolder, TOC_FILE_NAME), toc.Length > 0 ? toc.ToString() : "[]\n");
        }
    }

    /// <summary>DocFX's inputs for the folder sections and the home page.</summary>
    public void AddInputs(JsonArray content, JsonArray resource)
    {
        // DocFX takes inputs only as paths relative to the docfx.json folder.
        string Relative(string path) => Link(m_Work.Root, path);

        foreach (PlannedSection section in Sections.Where(section => !section.IsApi))
        {
            content.Add(new JsonObject
            {
                ["src"] = Relative(section.Section.Folder),
                ["files"] = new JsonArray("**/*.md", "**/" + TOC_FILE_NAME),
                ["dest"] = section.UrlFolder,
            });
            resource.Add(new JsonObject
            {
                ["src"] = Relative(section.Section.Folder),
                ["files"] = new JsonArray("**/*"),
                ["exclude"] = new JsonArray("**/*.md", "**/*.yml", "**/*.meta"),
                ["dest"] = section.UrlFolder,
            });
        }

        if (m_Manifest.HomePage.Length > 0)
        {
            // Read in place, with the images next to it, so its links to sections work as written.
            string folder = Relative(Path.GetDirectoryName(m_Manifest.HomePage)!);
            content.Add(new JsonObject { ["src"] = folder, ["files"] = new JsonArray(Path.GetFileName(m_Manifest.HomePage)) });
            resource.Add(new JsonObject
            {
                ["src"] = folder,
                ["files"] = new JsonArray("*"),
                ["exclude"] = new JsonArray("*.md", "*.yml", "*.meta"),
            });
            if (!HasOwnHomePage)
            {
                Warn($"The home page {m_Manifest.HomePage} isn't named {INDEX_FILE_NAME}, so the site opens on a generated page instead. Rename it to {INDEX_FILE_NAME} to use it.");
            }
        }
    }

    /// <summary>A home page DocFX publishes as the site's index.html.</summary>
    private bool HasOwnHomePage => Path.GetFileName(m_Manifest.HomePage).Equals(INDEX_FILE_NAME, StringComparison.OrdinalIgnoreCase);

    private static bool HasOwnToc(PlannedSection section) => File.Exists(Path.Combine(section.Section.Folder, TOC_FILE_NAME));

    /// <summary>Where a section's table of contents is: DocFX's API one and generated ones in staging, a written one in place.</summary>
    private string TocFolder(PlannedSection section)
    {
        return section.IsApi ? m_Work.ApiFolder
            : HasOwnToc(section) ? section.Section.Folder
            : Path.Combine(m_Work.StagingFolder, section.UrlFolder);
    }

    /// <summary>A section's first page, or null when it has none.</summary>
    private string? IndexPage(PlannedSection section)
    {
        string path = section.IsApi ? Path.Combine(m_Work.ApiFolder, INDEX_FILE_NAME) : Path.Combine(section.Section.Folder, INDEX_FILE_NAME);
        return section.IsApi || File.Exists(path) ? path : null;
    }

    private string Navbar()
    {
        var toc = new StringBuilder();
        foreach (PlannedSection section in Sections)
        {
            toc.Append("- name: ").Append(Quote(section.Section.Name)).Append('\n');
            toc.Append("  href: ").Append(Quote(Link(m_Work.StagingFolder, TocFolder(section)) + "/")).Append('\n');
            if (IndexPage(section) is string index)
            {
                toc.Append("  homepage: ").Append(Quote(Link(m_Work.StagingFolder, index))).Append('\n');
            }
        }

        return toc.Length > 0 ? toc.ToString() : "[]\n";
    }

    /// <summary>A title and a link to each section that has a first page.</summary>
    /// <param name="folder">The folder the page is in, which links are relative to.</param>
    private string LandingPage(string folder)
    {
        var page = new StringBuilder($"# {m_Manifest.SiteTitle}\n\n");
        foreach (PlannedSection section in Sections)
        {
            if (section.IsApi)
            {
                page.Append("- [").Append(section.Section.Name).Append("](xref:").Append(API_INDEX_UID).Append(")\n");
            }
            else if (IndexPage(section) is string index)
            {
                page.Append("- [").Append(section.Section.Name).Append("](").Append(Link(folder, index)).Append(")\n");
            }
        }

        return page.ToString();
    }

    /// <summary>
    /// One level of a generated table of contents. Pages have no name, so DocFX names them by their title. A
    /// subfolder is a group named by its index.md's heading (which it then opens) or its folder name; one with
    /// its own toc.yml is included as written.
    /// </summary>
    private void WriteFolder(StringBuilder toc, string folder, string tocFolder, int depth)
    {
        string indent = new(' ', depth * 2);
        var pages = Directory.EnumerateFiles(folder, "*.md").Select(Path.GetFileName).Cast<string>().ToList();
        var folders = Directory.EnumerateDirectories(folder)
            .Where(path => !Path.GetFileName(path).StartsWith('.') && Directory.EnumerateFiles(path, "*.md", SearchOption.AllDirectories).Any())
            .Select(Path.GetFileName).Cast<string>().ToList();

        // The section's own index.md comes first; a subfolder's index.md is its group's page.
        string? index = pages.FirstOrDefault(name => name.Equals(INDEX_FILE_NAME, StringComparison.OrdinalIgnoreCase));
        if (index != null)
        {
            pages.Remove(index);
            if (depth == 0)
            {
                AppendPage(toc, indent, Link(tocFolder, Path.Combine(folder, index)));
            }
        }

        foreach (string name in Order(folder, pages, folders))
        {
            string path = Path.Combine(folder, name);
            if (!Directory.Exists(path))
            {
                AppendPage(toc, indent, Link(tocFolder, path));
                continue;
            }

            string groupIndex = Path.Combine(path, INDEX_FILE_NAME);
            toc.Append(indent).Append("- name: ").Append(Quote(ReadHeading(groupIndex) ?? Prettify(name))).Append('\n');
            string ownToc = Path.Combine(path, TOC_FILE_NAME);
            if (File.Exists(ownToc))
            {
                toc.Append(indent).Append("  href: ").Append(Quote(Link(tocFolder, ownToc))).Append('\n');
                if (File.Exists(groupIndex))
                {
                    toc.Append(indent).Append("  topicHref: ").Append(Quote(Link(tocFolder, groupIndex))).Append('\n');
                }

                continue;
            }

            if (File.Exists(groupIndex))
            {
                toc.Append(indent).Append("  href: ").Append(Quote(Link(tocFolder, groupIndex))).Append('\n');
            }

            toc.Append(indent).Append("  items:\n");
            WriteFolder(toc, path, tocFolder, depth + 1);
        }
    }

    /// <summary>Names listed in order.yml first, in its order, then the rest alphabetically.</summary>
    private IEnumerable<string> Order(string folder, List<string> pages, List<string> folders)
    {
        var remaining = pages.Concat(folders).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
        var ordered = new List<string>();
        string orderFile = Path.Combine(folder, ORDER_FILE_NAME);
        foreach (string pinned in ReadOrder(orderFile))
        {
            // Pages may be listed with or without ".md".
            string? match = remaining.FirstOrDefault(name => name.Equals(pinned, StringComparison.OrdinalIgnoreCase))
                ?? remaining.FirstOrDefault(name => name.Equals(pinned + ".md", StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                Warn($"{orderFile} lists '{pinned}', but there is no such page or folder next to it.");
                continue;
            }

            ordered.Add(match);
            remaining.Remove(match);
        }

        return ordered.Concat(remaining);
    }

    /// <summary>An order.yml is a plain YAML list of names, one "- name" per line.</summary>
    private IEnumerable<string> ReadOrder(string path)
    {
        if (!File.Exists(path))
        {
            yield break;
        }

        foreach (string raw in File.ReadLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (!line.StartsWith('-'))
            {
                Warn($"{path} should be a list with one \"- name\" per line; the line \"{line}\" was ignored.");
                continue;
            }

            yield return line[1..].Trim().Trim('"', '\'');
        }
    }

    /// <summary>The text of the first "# " heading, or null.</summary>
    private static string? ReadHeading(string markdownPath)
    {
        return File.Exists(markdownPath)
            ? File.ReadLines(markdownPath).FirstOrDefault(line => line.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim()
            : null;
    }

    /// <summary>"getting-started" becomes "Getting started".</summary>
    private static string Prettify(string folderName)
    {
        string spaced = folderName.Replace('-', ' ').Replace('_', ' ').Trim();
        return spaced.Length == 0 ? folderName : char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }

    /// <summary>"Getting Started" becomes "getting-started", made unique among the sections.</summary>
    private static string UniqueUrlFolder(string name, HashSet<string> used)
    {
        var slug = new StringBuilder();
        foreach (char character in name.Trim().ToLowerInvariant())
        {
            slug.Append(char.IsAsciiLetterOrDigit(character) ? character : '-');
        }

        string baseName = string.Join('-', slug.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        baseName = baseName.Length == 0 ? "section" : baseName;
        string unique = baseName;
        for (int i = 2; used.Contains(unique) || unique == API_FOLDER; i++)
        {
            unique = $"{baseName}-{i}";
        }

        return unique;
    }

    private void Warn(string message)
    {
        m_Log.WriteLine($"warning: {message}");
        Interlocked.Increment(ref m_Counts.Warnings);
    }

    private static void AppendPage(StringBuilder toc, string indent, string href)
    {
        toc.Append(indent).Append("- href: ").Append(Quote(href)).Append('\n');
    }

    /// <summary>A relative path from a folder to a file or folder, with forward slashes.</summary>
    private static string Link(string fromFolder, string path) => Path.GetRelativePath(fromFolder, path).Replace('\\', '/');

    // Double-quoted YAML; JSON escaping is valid there.
    private static string Quote(string value) => JsonSerializer.Serialize(value);
}

/// <summary>A section and the URL folder its pages are served from.</summary>
internal sealed record PlannedSection(SiteSection Section, string UrlFolder)
{
    public bool IsApi => Section.Kind == SectionKind.Api;
}
