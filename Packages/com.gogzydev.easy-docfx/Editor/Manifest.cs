using System;
using System.Collections.Generic;

namespace EasyDocFX
{
    /// <summary>
    /// What the collect stage hands to the tool (EasyDocFX.Tool.Manifest reads it). Field names are the JSON
    /// names, as JsonUtility writes them; any change bumps <see cref="SCHEMA_VERSION"/> on both sides.
    /// </summary>
    [Serializable]
    internal sealed class Manifest
    {
        public const int SCHEMA_VERSION = 1;

        public int SchemaVersion = SCHEMA_VERSION;
        public string ProjectFolder;
        public string OutputFolder;
        public string SiteTitle;
        public List<ManifestAssembly> Assemblies = new List<ManifestAssembly>();
    }

    /// <summary>One assembly as Unity compiles it; all paths are absolute.</summary>
    [Serializable]
    internal sealed class ManifestAssembly
    {
        public string Name;
        public List<string> SourceFiles = new List<string>();
        public List<string> References = new List<string>();
        public List<string> Defines = new List<string>();
        public List<string> Analyzers = new List<string>();
        public string LanguageVersion;
        public bool AllowUnsafeCode;
    }
}
