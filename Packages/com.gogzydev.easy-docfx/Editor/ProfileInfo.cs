using System;
using System.Collections.Generic;
using System.Linq;

namespace EasyDocFX
{
    /// <summary>
    /// A read-only copy of a profile's settings that other code may rely on, such as a package that exports pages into
    /// a folder and checks that a section of the profile reads it. Taken when <see cref="EasyDocFXGenerator.GetProfile"/>
    /// or <see cref="EasyDocFXGenerator.AddProfile"/> is called; later changes to the settings don't show in it.
    /// </summary>
    public sealed class ProfileInfo
    {
        internal ProfileInfo(Profile profile)
        {
            Name = profile.Name;
            Assemblies = profile.Assemblies.Select(entry => entry.AssemblyName).Where(name => name != null).ToList();
            HomePage = profile.HomePage;
            OutputFolder = profile.OutputFolder;
            SiteUrl = profile.SiteUrl;
            Sections = profile.Sections.Select(section => new SectionInfo(section.Name, section.Kind, section.Folder)).ToList();
        }

        /// <summary>The profile's name.</summary>
        public string Name { get; }

        /// <summary>The names of the assemblies the profile documents.</summary>
        public IReadOnlyList<string> Assemblies { get; }

        /// <summary>The site's home page, relative to the project folder, or empty for a generated one.</summary>
        public string HomePage { get; }

        /// <summary>Where the site is written, as in the settings: relative to the project folder, or absolute.</summary>
        public string OutputFolder { get; }

        /// <summary>Where the site is published, or empty.</summary>
        public string SiteUrl { get; }

        /// <summary>The site's sections, in navbar order.</summary>
        public IReadOnlyList<SectionInfo> Sections { get; }
    }

    /// <summary>
    /// One section of a site's navbar: in a <see cref="ProfileInfo"/>, or made with <see cref="Api"/> or
    /// <see cref="FromFolder"/> for <see cref="EasyDocFXGenerator.AddProfile"/>.
    /// </summary>
    public sealed class SectionInfo
    {
        internal SectionInfo(string name, SectionKind kind, string folder)
        {
            Name = name;
            Kind = kind;
            Folder = kind == SectionKind.Folder ? folder : "";
        }

        /// <summary>The name shown in the navbar.</summary>
        public string Name { get; }

        /// <summary>Whether the section is the API reference or a folder of pages.</summary>
        public SectionKind Kind { get; }

        /// <summary>
        /// The folder the pages are read from, as in the settings: relative to the project folder, or absolute. Empty
        /// for the API section. Compare paths with <c>System.IO.Path.GetFullPath</c>.
        /// </summary>
        public string Folder { get; }

        /// <summary>The generated API reference.</summary>
        /// <param name="name">The name shown in the navbar.</param>
        public static SectionInfo Api(string name = "API")
        {
            return new SectionInfo(name, SectionKind.Api, "");
        }

        /// <summary>A section of Markdown pages, with a table of contents made from the folder.</summary>
        /// <param name="name">The name shown in the navbar.</param>
        /// <param name="folder">The pages' folder, relative to the project folder, or absolute.</param>
        /// <exception cref="ArgumentException">The folder is empty.</exception>
        public static SectionInfo FromFolder(string name, string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException($"The section \"{name}\" needs a folder.");
            }

            return new SectionInfo(name, SectionKind.Folder, folder);
        }

        internal SiteSection ToSiteSection()
        {
            return Kind == SectionKind.Api ? SiteSection.Api(Name) : SiteSection.FromFolder(Name, Folder);
        }
    }
}
