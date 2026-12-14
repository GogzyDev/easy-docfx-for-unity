namespace EasyDocFX.Tool;

/// <summary>
/// The files of one run under <c>Library/EasyDocFX/</c>, the folder that holds the manifest. Everything the
/// tool writes, except the site, goes here, so user folders never collect intermediate files.
/// </summary>
internal sealed class WorkFolder(string root)
{
    public string Root { get; } = Path.GetFullPath(root);

    public string StatusFile => Path.Combine(Root, "status.json");

    public string LogFile => Path.Combine(Root, "build.log");

    /// <summary>The run's warnings and errors, written before its final status.</summary>
    public string DiagnosticsFile => Path.Combine(Root, "diagnostics.json");

    public string DocfxConfigFile => Path.Combine(Root, "docfx.json");

    /// <summary>One generated project file per documented assembly.</summary>
    public string ProjectsFolder => Path.Combine(Root, "projects");

    /// <summary>MSBuild's obj/ for the generated projects; it would otherwise land next to them.</summary>
    public string IntermediateFolder => Path.Combine(Root, "obj");

    /// <summary>DocFX's build input: generated API YAML, tables of contents and pages.</summary>
    public string StagingFolder => Path.Combine(Root, "staging");

    public string ApiFolder => Path.Combine(StagingFolder, "api");

    /// <summary>A template layered over DocFX's own: branding, custom CSS/JS and the partials the settings need.</summary>
    public string TemplateFolder => Path.Combine(Root, "template");
}
