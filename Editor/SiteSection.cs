using System;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>What a site section shows.</summary>
    public enum SectionKind
    {
        /// <summary>The generated API reference.</summary>
        [Tooltip("The generated API reference.")]
        Api,

        /// <summary>Markdown pages from a folder.</summary>
        [Tooltip("Markdown pages from a folder.")]
        Folder,
    }

    /// <summary>
    /// One entry of the site's navbar. The API is a section like any other, so it can be renamed, moved or left
    /// out; every other section is a folder of Markdown pages whose table of contents the tool generates.
    /// </summary>
    [Serializable]
    internal sealed class SiteSection
    {
        [SerializeField]
        private SectionKind m_Kind = SectionKind.Folder;

        [SerializeField]
        private string m_Name = "";

        [SerializeField]
        private string m_Folder = "";

        public SectionKind Kind => m_Kind;

        public string Name => m_Name;

        /// <summary>The pages' folder, relative to the project (or absolute); unused by the API section.</summary>
        public string Folder => m_Folder;

        public static SiteSection Api(string name = "API")
        {
            return new SiteSection { m_Kind = SectionKind.Api, m_Name = name };
        }

        public static SiteSection FromFolder(string name, string folder)
        {
            return new SiteSection { m_Kind = SectionKind.Folder, m_Name = name, m_Folder = folder };
        }
    }
}
