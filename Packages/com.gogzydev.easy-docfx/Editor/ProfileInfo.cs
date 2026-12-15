using System.Collections.Generic;
using System.Linq;

namespace EasyDocFX
{
    /// <summary>
    /// A read-only copy of a profile's settings that other code may rely on, such as a package that exports pages into
    /// a folder and checks that a section of the profile reads it. Taken when <see cref="EasyDocFXGenerator.GetProfile"/>
    /// is called; later changes to the settings don't show in it.
    /// </summary>
    public sealed class ProfileInfo
    {
        internal ProfileInfo(Profile profile)
        {
            Name = profile.Name;
            OutputFolder = profile.OutputFolder;
            SiteUrl = profile.SiteUrl;
            Sections = profile.Sections.Select(section => new SectionInfo(section)).ToList();
        }

        /// <summary>The profile's name.</summary>
        public string Name { get; }

        /// <summary>Where the site is written, as in the settings: relative to the project folder, or absolute.</summary>
        public string OutputFolder { get; }

        /// <summary>Where the site is published, or empty.</summary>
        public string SiteUrl { get; }

        /// <summary>The site's sections, in navbar order.</summary>
        public IReadOnlyList<SectionInfo> Sections { get; }
    }

    /// <summary>A read-only copy of one section of a <see cref="ProfileInfo"/>.</summary>
    public sealed class SectionInfo
    {
        internal SectionInfo(SiteSection section)
        {
            Name = section.Name;
            Kind = section.Kind;
            Folder = section.Kind == SectionKind.Folder ? section.Folder : "";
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
    }
}
