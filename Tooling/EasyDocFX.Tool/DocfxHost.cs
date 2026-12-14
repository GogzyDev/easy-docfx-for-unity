using System.Reflection;
using System.Runtime.Loader;

namespace EasyDocFX.Tool;

/// <summary>
/// Loads DocFX from the pinned <c>docfx</c> tool package instead of shipping it: the tool is compiled against
/// Docfx.App and Docfx.Dotnet but carries none of their files. The package is installed once per user and
/// version into a folder this tool owns (see <see cref="InstallFolder"/>), so every project shares it and its
/// location never depends on NuGet's or dotnet's caches. Two DocFX internals are relied on, so the version is
/// pinned and an end-to-end test covers upgrades: DocFX finds its built-in plugins through
/// <see cref="AppContext.BaseDirectory"/>, and its templates only by absolute path.
/// </summary>
internal static class DocfxHost
{
    private const string k_PackageId = "docfx";

    // DocFX builds for the newest runtimes only; net10.0 runs on every runtime the tool accepts.
    private const string k_ToolFramework = "net10.0";

    public static string Version { get; } = typeof(DocfxHost).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "DocfxVersion").Value!;

    /// <summary>Where this DocFX version is installed, as a dotnet tool path, e.g. ~/.local/share/EasyDocFX/docfx/2.82.0.</summary>
    public static string InstallFolder => Path.Combine(UserDataFolder, k_PackageId, Version);

    /// <summary>Per-user downloads shared by all projects, e.g. ~/.local/share/EasyDocFX.</summary>
    public static string UserDataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        "EasyDocFX");

    /// <summary>The unpacked docfx package inside the tool path.</summary>
    private static string PackageFolder => Path.Combine(InstallFolder, ".store", k_PackageId, Version, k_PackageId, Version);

    public static string TemplatesFolder => Path.Combine(PackageFolder, "templates");

    public static bool IsInstalled => File.Exists(Path.Combine(AssembliesFolder, "Docfx.Dotnet.dll"));

    private static string AssembliesFolder => Path.Combine(PackageFolder, "tools", k_ToolFramework, "any");

    /// <summary>
    /// Downloads the pinned DocFX with <c>dotnet tool install</c>, which goes through NuGet and so keeps the
    /// user's feeds, proxy and credentials working. It installs next to <see cref="InstallFolder"/> and moves
    /// into place at the end, so a cancelled or parallel install never leaves a half-written folder behind.
    /// </summary>
    /// <exception cref="ToolException">The install failed, e.g. offline.</exception>
    public static void Install(TextWriter log)
    {
        string staging = InstallFolder + ".installing-" + Guid.NewGuid().ToString("N");
        // dotnet tool install reads project files in its working folder; give it one without any.
        string workingFolder = Directory.CreateTempSubdirectory("EasyDocFX-install-").FullName;
        try
        {
            (int exitCode, string output) = DotnetCli.Run(workingFolder, "tool", "install", k_PackageId, "--version", Version, "--tool-path", staging);
            log.WriteLine(output.TrimEnd());
            if (exitCode != 0)
            {
                throw new ToolException($"DocFX {Version} couldn't be downloaded from NuGet (dotnet tool install exited with {exitCode}). "
                    + "Check the internet connection, or the proxy and feeds in your NuGet.config, then generate again; the log has NuGet's message.");
            }

            try
            {
                Directory.Move(staging, InstallFolder);
            }
            catch (IOException) when (IsInstalled)
            {
                // Another run installed it meanwhile; theirs is as good as ours.
            }
        }
        finally
        {
            Directory.Delete(workingFolder, recursive: true);
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    /// <summary>
    /// Points the runtime at DocFX's assemblies. Call it before any DocFX type is touched: DocFX reads the
    /// base directory in static constructors.
    /// </summary>
    public static void Initialize()
    {
        string folder = AssembliesFolder;
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", folder + Path.DirectorySeparatorChar);
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string path = Path.Combine(folder, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
    }
}
