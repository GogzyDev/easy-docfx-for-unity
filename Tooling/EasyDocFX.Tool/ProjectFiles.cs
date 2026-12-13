using System.Xml.Linq;

namespace EasyDocFX.Tool;

/// <summary>
/// Writes one SDK-style project file per assembly for DocFX to read through MSBuild. The files describe
/// Unity's own compilation (sources, defines, references, language version, source generators), so no
/// IDE-generated .csproj is needed and every <c>#if</c> resolves as it does in Unity. Everything implicit
/// in the .NET SDK is switched off: no restore, no framework references, no default items.
/// </summary>
internal static class ProjectFiles
{
    /// <summary>Writes the project files and removes those of assemblies no longer documented.</summary>
    /// <returns>The paths of the written files.</returns>
    public static IReadOnlyList<string> Write(Manifest manifest, WorkFolder work)
    {
        Directory.CreateDirectory(work.ProjectsFolder);
        var written = new List<string>();
        foreach (ManifestAssembly assembly in manifest.Assemblies)
        {
            string path = Path.Combine(work.ProjectsFolder, assembly.Name + ".csproj");
            string intermediate = Path.Combine(work.IntermediateFolder, assembly.Name) + Path.DirectorySeparatorChar;
            Create(assembly, intermediate).Save(path);
            written.Add(path);
        }

        foreach (string stale in Directory.GetFiles(work.ProjectsFolder, "*.csproj").Except(written))
        {
            File.Delete(stale);
        }

        return written;
    }

    internal static XDocument Create(ManifestAssembly assembly, string intermediateFolder)
    {
        var properties = new XElement("PropertyGroup",
            new XElement("AssemblyName", assembly.Name),
            new XElement("TargetFramework", "netstandard2.1"),
            new XElement("LangVersion", assembly.LanguageVersion),
            new XElement("DefineConstants", string.Join(';', assembly.Defines)),
            new XElement("AllowUnsafeBlocks", assembly.AllowUnsafeCode),
            new XElement("BaseIntermediateOutputPath", intermediateFolder),
            new XElement("IntermediateOutputPath", intermediateFolder),
            new XElement("OutputPath", Path.Combine(intermediateFolder, "bin") + Path.DirectorySeparatorChar),
            // Unity's references replace the .NET SDK's: they include its own netstandard and mscorlib.
            new XElement("DisableImplicitFrameworkReferences", true),
            new XElement("NoStdLib", true),
            new XElement("NoConfig", true),
            new XElement("AddAdditionalExplicitAssemblyReferences", false),
            new XElement("DisableHandlePackageFileConflicts", true),
            new XElement("EnableDefaultItems", false),
            new XElement("GenerateAssemblyInfo", false),
            new XElement("ImplicitUsings", "disable"));

        var items = new XElement("ItemGroup",
            assembly.SourceFiles.Select(file => new XElement("Compile", new XAttribute("Include", file))),
            assembly.References.Select(reference => new XElement("Reference",
                new XAttribute("Include", Path.GetFileNameWithoutExtension(reference)),
                new XElement("HintPath", reference),
                new XElement("Private", false))),
            assembly.Analyzers.Select(analyzer => new XElement("Analyzer", new XAttribute("Include", analyzer))));

        return new XDocument(new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"), properties, items));
    }
}
