using System.Reflection;
using System.Runtime.Loader;

namespace EasyDocFX.Tool;

/// <summary>
/// Loads DocFX from the pinned <c>docfx</c> tool package in the NuGet cache instead of shipping it: the tool
/// is compiled against Docfx.App and Docfx.Dotnet but carries none of their files. Two DocFX internals are
/// relied on, so the version is pinned and an end-to-end test covers upgrades: DocFX finds its built-in
/// plugins through <see cref="AppContext.BaseDirectory"/>, and its templates only by absolute path.
/// </summary>
internal static class DocfxHost
{
    private const string k_PackageId = "docfx";

    // DocFX builds for the newest runtimes only; net10.0 runs on every runtime the tool accepts.
    private const string k_ToolFramework = "net10.0";

    public static string Version { get; } = typeof(DocfxHost).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "DocfxVersion").Value!;

    /// <summary>The docfx package folder for <see cref="Version"/>, in the NuGet cache.</summary>
    public static string PackageFolder
    {
        get
        {
            string? cache = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
            if (string.IsNullOrEmpty(cache))
            {
                cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
            }

            return Path.Combine(cache, k_PackageId, Version);
        }
    }

    public static string TemplatesFolder => Path.Combine(PackageFolder, "templates");

    private static string AssembliesFolder => Path.Combine(PackageFolder, "tools", k_ToolFramework, "any");

    /// <summary>
    /// Points the runtime at DocFX's assemblies. Call it before any DocFX type is touched: DocFX reads the
    /// base directory in static constructors.
    /// </summary>
    /// <exception cref="ToolException">The docfx package isn't in the NuGet cache.</exception>
    public static void Initialize()
    {
        string folder = AssembliesFolder;
        if (!File.Exists(Path.Combine(folder, "Docfx.Dotnet.dll")))
        {
            throw new ToolException($"DocFX {Version} isn't installed: {folder} is missing. To put it in the NuGet cache, run "
                + $"\"dotnet new tool-manifest\" and then \"dotnet tool install docfx --version {Version}\" in any empty folder, then generate again.");
        }

        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", folder + Path.DirectorySeparatorChar);
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string path = Path.Combine(folder, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
    }
}
