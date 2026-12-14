using System.Collections.Generic;

namespace EasyDocFX
{
    /// <summary>
    /// What the collect stage reads from the settings, as plain values, so it can run on any profile, with a
    /// run's overrides (output folder, warnings as errors) and in tests, without touching the saved file.
    /// </summary>
    internal sealed class CollectOptions
    {
        public IReadOnlyList<AssemblyEntry> Assemblies = new List<AssemblyEntry>();
        public string OutputFolder = EasyDocFXSettings.DEFAULT_OUTPUT_FOLDER;
        public string SiteTitle = "";
        public ApiScope ApiScope = ApiScope.Public;
        public bool ExplicitInterfaceImplementations = true;
        public IReadOnlyList<string> AddDefines = new List<string>();
        public IReadOnlyList<string> RemoveDefines = new List<string>();
        public IReadOnlyList<ApiRule> Rules = ApiRule.CreateDefaults();
        public string HomePage = "";
        public IReadOnlyList<SiteSection> Sections = new List<SiteSection> { SiteSection.Api() };
        public Presentation Presentation = new Presentation();
        public bool WarningsAsErrors;
    }
}
