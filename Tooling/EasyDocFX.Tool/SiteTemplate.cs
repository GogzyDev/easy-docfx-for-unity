using System.Globalization;
using System.Text;
using System.Text.Json;

namespace EasyDocFX.Tool;

/// <summary>
/// A template layered over DocFX's modern one, written to the work folder on every run: the logo and favicon,
/// the user's custom CSS and JS, the footer date, and the partial that lists an interface's implementers. Being
/// generated, it needs no upkeep from users and stays in step with the settings.
/// </summary>
internal sealed class SiteTemplate(Manifest manifest, WorkFolder work, TextWriter log, Diagnostics counts)
{
    /// <summary>Written to the site root on every build; main.js reads it to fill the footer date.</summary>
    public const string STAMP_FILE = "site-stamp.json";

    private const string k_DateToken = "{date}";
    private const string k_HeaderPartial = "partials/class.header.tmpl.partial";
    private const string k_UserScript = "user-main.js";

    private string PublicFolder => Path.Combine(work.TemplateFolder, "public");

    /// <summary>The site paths of the logo and favicon, or empty when the manifest has none.</summary>
    public string LogoPath { get; private set; } = "";

    public string FaviconPath { get; private set; } = "";

    /// <summary>
    /// The footer HTML. <c>{date}</c> becomes a placeholder main.js fills from <see cref="STAMP_FILE"/>, so a
    /// rebuild doesn't change every page only because the date did.
    /// </summary>
    public string Footer => manifest.FooterText
        .Replace(k_DateToken, "<span class=\"easydocfx-date\"></span>", StringComparison.Ordinal)
        .Replace("{version}", manifest.ProjectVersion, StringComparison.Ordinal)
        .Replace("{unityVersion}", manifest.UnityVersion, StringComparison.Ordinal);

    /// <param name="templatesFolder">DocFX's templates, for the partial this template changes.</param>
    public void Write(string templatesFolder)
    {
        if (Directory.Exists(work.TemplateFolder))
        {
            Directory.Delete(work.TemplateFolder, recursive: true);
        }

        Directory.CreateDirectory(PublicFolder);
        LogoPath = CopyImage(manifest.LogoFile, "logo", "Logo");
        FaviconPath = CopyImage(manifest.FaviconFile, "favicon", "Favicon");

        var css = new StringBuilder();
        if (LogoPath.Length > 0)
        {
            // DocFX shows the logo at the image's own size; keep it header-sized.
            css.AppendLine("#logo { height: 40px; width: auto; margin-right: 0.5rem; }");
        }

        bool userScript = CopyCustomFiles(css);
        File.WriteAllText(Path.Combine(PublicFolder, "main.css"), css.ToString());
        File.WriteAllText(Path.Combine(PublicFolder, "main.js"), MainScript(userScript));

        if (manifest.InheritanceLists != InheritanceLists.Off)
        {
            WriteHeaderPartial(templatesFolder);
        }
    }

    /// <summary>Called once the site is built: writes the stamp and removes the template's source maps.</summary>
    public void FinishSite()
    {
        string site = manifest.OutputFolder;
        if (manifest.FooterText.Contains(k_DateToken, StringComparison.Ordinal))
        {
            var stamp = new Dictionary<string, string> { ["date"] = DateTime.Now.ToString("d MMM yyyy", CultureInfo.InvariantCulture) };
            File.WriteAllText(Path.Combine(site, STAMP_FILE), JsonSerializer.Serialize(stamp));
        }

        // They only help debug DocFX's own scripts, and they are about 40% of the site's size.
        foreach (string map in Directory.EnumerateFiles(site, "*.map", SearchOption.AllDirectories))
        {
            File.Delete(map);
        }
    }

    private string CopyImage(string file, string name, string setting)
    {
        if (file.Length == 0)
        {
            return "";
        }

        if (!File.Exists(file))
        {
            counts.Warn(log, $"The site uses DocFX's own {setting.ToLowerInvariant()}: {file} doesn't exist. Pick an existing image in the {setting} setting.");
            return "";
        }

        string fileName = name + Path.GetExtension(file).ToLowerInvariant();
        File.Copy(file, Path.Combine(PublicFolder, fileName));
        return "public/" + fileName;
    }

    /// <summary>Copies the custom folder into public/, appends its main.css and returns whether it has a main.js.</summary>
    private bool CopyCustomFiles(StringBuilder css)
    {
        string folder = manifest.CustomTemplateFolder;
        if (folder.Length == 0)
        {
            return false;
        }

        if (!Directory.Exists(folder))
        {
            counts.Warn(log, $"The site has no custom CSS or JS: the folder {folder} doesn't exist. Fix or clear the Custom CSS/JS setting.");
            return false;
        }

        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
            if (relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (relative == "main.css")
            {
                css.AppendLine(File.ReadAllText(file));
                continue;
            }

            string target = Path.Combine(PublicFolder, relative == "main.js" ? k_UserScript : relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }

        return File.Exists(Path.Combine(folder, "main.js"));
    }

    /// <summary>DocFX imports public/main.js on every page; its default export configures the template.</summary>
    private static string MainScript(bool userScript)
    {
        return $$"""
            // Written by Easy DocFX on every build; put your own script in the Custom CSS/JS folder's main.js.
            {{(userScript ? $"import custom from './{k_UserScript}'" : "const custom = {}")}}

            const dates = document.querySelectorAll('.easydocfx-date')
            if (dates.length > 0) {
              fetch(new URL('../{{STAMP_FILE}}', import.meta.url), { cache: 'no-cache' })
                .then(response => response.ok ? response.json() : null)
                .then(stamp => stamp && stamp.date && dates.forEach(element => { element.textContent = stamp.date }))
                .catch(() => {})
            }

            export default custom

            """;
    }

    /// <summary>
    /// DocFX puts an interface's implementing types in the derived types list but shows that list on class
    /// pages only. This copy of its partial also shows it on interface pages, as "Implemented by".
    /// </summary>
    private void WriteHeaderPartial(string templatesFolder)
    {
        string original = File.ReadAllText(Path.Combine(templatesFolder, "modern", k_HeaderPartial)).ReplaceLineEndings("\n");
        const string start = "{{#inClass}}\n{{#derivedClasses.0}}";
        const string end = "{{/derivedClasses.0}}\n{{/inClass}}\n";
        int from = original.IndexOf(start, StringComparison.Ordinal);
        int to = from < 0 ? -1 : original.IndexOf(end, from, StringComparison.Ordinal);
        if (to < 0)
        {
            counts.Warn(log, $"Interface pages don't list their implementers: DocFX {DocfxHost.Version}'s {k_HeaderPartial} isn't the one Easy DocFX knows. Please report it.");
            return;
        }

        to += end.Length;
        string implementers = original[from..to]
            .Replace("inClass", "inInterface", StringComparison.Ordinal)
            .Replace("typelist derived", "typelist implementers", StringComparison.Ordinal)
            .Replace("{{__global.derived}}", "Implemented by", StringComparison.Ordinal);
        string partial = Path.Combine(work.TemplateFolder, k_HeaderPartial);
        Directory.CreateDirectory(Path.GetDirectoryName(partial)!);
        File.WriteAllText(partial, original.Insert(to, implementers));
    }
}
