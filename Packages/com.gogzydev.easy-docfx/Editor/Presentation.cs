using System;
using System.Collections.Generic;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>Parts of each page that can be hidden.</summary>
    [Flags]
    internal enum PageElements
    {
        Search = 1 << 0,
        Navbar = 1 << 1,
        Breadcrumbs = 1 << 2,
        TableOfContents = 1 << 3,
        TableOfContentsFilter = 1 << 4,
        RightRail = 1 << 5,
        NextPrevious = 1 << 6,
    }

    internal enum InheritanceLists
    {
        [Tooltip("Neither implementing nor derived types.")]
        Off,

        [Tooltip("Interface pages list the types that implement them.")]
        Implementers,

        [Tooltip("Interface pages list implementing types, and class pages their derived types.")]
        ImplementersAndDerivedTypes,
    }

    internal enum InheritedMembers
    {
        [Tooltip("Every inherited member, including those of System.Object and MonoBehaviour.")]
        All,

        [Tooltip("Only members inherited from types documented in this site.")]
        FromDocumentedTypes,
    }

    internal enum TooltipHandling
    {
        [Tooltip("[Tooltip] texts don't appear in the documentation.")]
        None,

        [Tooltip("The tooltip becomes the summary of a member without one, or is added to its remarks.")]
        SummaryOrRemarks,
    }

    /// <summary>
    /// How the site looks and what API pages show. Kept apart from what gets documented: none of these settings
    /// change which types and members are in the site.
    /// </summary>
    [Serializable]
    internal sealed class Presentation
    {
        public const string DEFAULT_FOOTER = "Generated on {date}";

        [SerializeField]
        [Tooltip("An image shown in the navbar, relative to the project. Empty uses DocFX's logo.")]
        private string m_LogoFile = "";

        [SerializeField]
        [Tooltip("The browser tab icon, relative to the project. Empty uses DocFX's icon.")]
        private string m_FaviconFile = "";

        [SerializeField]
        [Tooltip("HTML shown at the bottom of every page. {date} is the generation date, {version} the version in Player "
            + "Settings and {unityVersion} the editor's. Empty shows \"Made with docfx\".")]
        private string m_FooterText = DEFAULT_FOOTER;

        [SerializeField]
        [Tooltip("The parts of each page to show.")]
        private PageElements m_PageElements = (PageElements)~0;

        [SerializeField]
        [Tooltip("\"View source\" and \"Edit this page\" links to the git repository the project is in.")]
        private bool m_SourceLinks = true;

        [SerializeField]
        [Tooltip("The repository the source links open, e.g. https://github.com/user/repo. Empty reads it from git.")]
        private string m_RepositoryUrl = "";

        [SerializeField]
        [Tooltip("The branch the source links open. Empty reads it from git.")]
        private string m_RepositoryBranch = "";

        [SerializeField]
        [Tooltip("Lists of related types on API pages.")]
        private InheritanceLists m_InheritanceLists = InheritanceLists.Implementers;

        [SerializeField]
        [Tooltip("Which inherited members API pages list. Documented types only leaves out the dozens every "
            + "MonoBehaviour inherits from Object and Component.")]
        private InheritedMembers m_InheritedMembers = InheritedMembers.FromDocumentedTypes;

        [SerializeField]
        [Tooltip("Other sites' APIs to link to. Unity links Unity types to the Scripting Reference for this Unity version "
            + "(a 30 MB download, kept for a month).")]
        private List<CrossReference> m_CrossReferences = new List<CrossReference> { CrossReference.Unity() };

        [SerializeField]
        [Tooltip("A folder whose main.css and main.js are added to every page, relative to the project; other files in it "
            + "are copied next to them (public/ in the site).")]
        private string m_CustomFolder = "";

        [SerializeField]
        [Tooltip("Attributes left out of code blocks and attribute lists; attributes derived from one are too. "
            + "Only changes what pages show, never what gets documented.")]
        private List<string> m_HiddenAttributes = new List<string> { "Tooltip", "DocsHelpURL" };

        [SerializeField]
        [Tooltip("What to do with the [Tooltip] text of fields.")]
        private TooltipHandling m_TooltipHandling = TooltipHandling.SummaryOrRemarks;

        public string LogoFile => m_LogoFile;

        public string FaviconFile => m_FaviconFile;

        public string FooterText => m_FooterText;

        public PageElements PageElements => m_PageElements;

        public bool SourceLinks => m_SourceLinks;

        public string RepositoryUrl => m_RepositoryUrl;

        public string RepositoryBranch => m_RepositoryBranch;

        public InheritanceLists InheritanceLists => m_InheritanceLists;

        public InheritedMembers InheritedMembers => m_InheritedMembers;

        public IReadOnlyList<CrossReference> CrossReferences => m_CrossReferences;

        public string CustomFolder => m_CustomFolder;

        public IReadOnlyList<string> HiddenAttributes => m_HiddenAttributes;

        public TooltipHandling TooltipHandling => m_TooltipHandling;

        /// <summary>True when [Tooltip] texts appear nowhere: not added to the docs, and hidden from the code.</summary>
        public bool LosesTooltipTexts => m_TooltipHandling == TooltipHandling.None && m_HiddenAttributes.Exists(HidesTooltip);

        private static bool HidesTooltip(string name)
        {
            string shortName = (name ?? "").Trim();
            shortName = shortName.Substring(shortName.LastIndexOf('.') + 1);
            return shortName == "Tooltip" || shortName == "TooltipAttribute" || shortName == "PropertyAttribute" || shortName == "Property";
        }
    }

    internal enum CrossReferenceKind
    {
        [Tooltip("The Unity Scripting Reference for this Unity version.")]
        Unity,

        [Tooltip("An xrefmap.yml at a URL, such as another DocFX site's.")]
        Url,

        [Tooltip("An xrefmap.yml file, relative to the project.")]
        File,
    }

    /// <summary>Where links to another site's API come from: DocFX's xref map of that site.</summary>
    [Serializable]
    internal sealed class CrossReference
    {
        [SerializeField]
        private CrossReferenceKind m_Kind = CrossReferenceKind.Url;

        [SerializeField]
        private string m_Value = "";

        public CrossReferenceKind Kind => m_Kind;

        /// <summary>The URL or file; unused by the Unity entry.</summary>
        public string Value => m_Value;

        public static CrossReference Unity()
        {
            return new CrossReference { m_Kind = CrossReferenceKind.Unity };
        }

        public static CrossReference From(CrossReferenceKind kind, string value)
        {
            return new CrossReference { m_Kind = kind, m_Value = value };
        }
    }
}
