using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// One complete site configuration, such as "Public API" or "Internal": what to document, the content and the
    /// look. A project can keep several; the editor builds the active one, and code, batchmode and the Unity CLI can name another.
    /// </summary>
    [Serializable]
    internal sealed class Profile
    {
        [SerializeField]
        [Tooltip("The profile's name, shown in the profile list.")]
        private string m_Name = "Default";

        [SerializeField]
        [Tooltip("Where the site is written, relative to the project folder. It is emptied before each build, so Easy DocFX only uses an empty folder or one it made.")]
        private string m_OutputFolder = EasyDocFXSettings.DEFAULT_OUTPUT_FOLDER;

        [SerializeField]
        [Tooltip("Where the site is published, e.g. https://me.github.io/my-game/. Inspector help links and Open Documentation "
            + "go there; empty opens the local preview of the generated site.")]
        private string m_SiteUrl = "";

        [SerializeField]
        [Tooltip("Shown in the navbar and the browser tab. Empty uses the product name from Player Settings.")]
        private string m_SiteTitle = "";

        [SerializeField]
        [Tooltip("The assemblies to document: pick an assembly definition, or type the name of an assembly that has none, such as Assembly-CSharp.")]
        private List<AssemblyEntry> m_Assemblies = new List<AssemblyEntry> { AssemblyEntry.FromName("Assembly-CSharp") };

        [SerializeField]
        [Tooltip("The lowest visibility documented. Include rules can add members below it, such as serialized private fields.")]
        private ApiScope m_ApiScope = ApiScope.Public;

        [SerializeField]
        [Tooltip("Document members that explicitly implement an interface (void IService.Run()) whenever the interface is documented.")]
        private bool m_ExplicitInterfaceImplementations = true;

        [SerializeField]
        [Tooltip("Scripting defines added to the editor's, e.g. to document code under #if MY_FEATURE.")]
        private List<string> m_AddDefines = new List<string>();

        [SerializeField]
        [Tooltip("Scripting defines removed from the editor's. Remove UNITY_EDITOR to leave out code under #if UNITY_EDITOR.")]
        private List<string> m_RemoveDefines = new List<string>();

        [SerializeField]
        [Tooltip("Include rules document what the API scope leaves out; exclude rules leave things out and always win. "
            + "Attribute rules also match attributes derived from the one named.")]
        private List<ApiRule> m_Rules = ApiRule.CreateDefaults();

        [SerializeField]
        [Tooltip("The Markdown file the site opens on, relative to the project. Name it index.md. A missing file is created "
            + "with links to the sections on the next Generate; empty uses a generated page.")]
        private string m_HomePage = "Docs/index.md";

        [SerializeField]
        [Tooltip("The navbar, in order. Each folder section gets a table of contents made from its pages; a toc.yml in a folder "
            + "is used as written, and an order.yml lists what comes first.")]
        private List<SiteSection> m_Sections = new List<SiteSection> { SiteSection.Api() };

        [SerializeField]
        private Presentation m_Presentation = new Presentation();

        [SerializeField]
        [Tooltip("Fail the build when it has warnings, such as broken links or unresolved references, so CI catches them. "
            + "The site is still written.")]
        private bool m_WarningsAsErrors;

        public string Name => m_Name;

        public string OutputFolder => m_OutputFolder;

        public string SiteUrl => m_SiteUrl;

        public string SiteTitle => string.IsNullOrWhiteSpace(m_SiteTitle) ? PlayerSettings.productName : m_SiteTitle;

        public IReadOnlyList<AssemblyEntry> Assemblies => m_Assemblies;

        public Presentation Presentation => m_Presentation;

        public IReadOnlyList<SiteSection> Sections => m_Sections;

        public string HomePage => m_HomePage;

        /// <summary>Everything the collect stage reads, in the form it takes.</summary>
        public CollectOptions ToCollectOptions()
        {
            return new CollectOptions
            {
                Assemblies = m_Assemblies,
                OutputFolder = m_OutputFolder,
                SiteTitle = SiteTitle,
                ApiScope = m_ApiScope,
                ExplicitInterfaceImplementations = m_ExplicitInterfaceImplementations,
                AddDefines = m_AddDefines,
                RemoveDefines = m_RemoveDefines,
                Rules = m_Rules,
                HomePage = m_HomePage,
                Sections = m_Sections,
                Presentation = m_Presentation,
                WarningsAsErrors = m_WarningsAsErrors,
            };
        }

        /// <summary>A copy with another name, for Duplicate.</summary>
        public Profile Clone(string name)
        {
            var copy = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(this));
            copy.m_Name = name;
            return copy;
        }

        public static Profile Create(string name)
        {
            return new Profile { m_Name = name };
        }

        /// <summary>A profile with these assemblies, home page and sections, and defaults for the rest.</summary>
        public static Profile Create(string name, IEnumerable<AssemblyEntry> assemblies, string homePage, IEnumerable<SiteSection> sections)
        {
            return new Profile
            {
                m_Name = name,
                m_Assemblies = new List<AssemblyEntry>(assemblies),
                m_HomePage = homePage,
                m_Sections = new List<SiteSection>(sections),
            };
        }
    }
}
