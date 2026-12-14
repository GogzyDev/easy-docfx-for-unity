using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>Shows a <see cref="SiteSection"/> on one line: kind, navbar name, and the folder for a folder section.</summary>
    [CustomPropertyDrawer(typeof(SiteSection))]
    internal sealed class SiteSectionDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedProperty kindProperty = property.FindPropertyRelative("m_Kind");
            var row = new VisualElement().WithClass("easydocfx-row");
            PackageStyles.Add(row, "Common");

            var kind = new EnumField(SectionKind.Folder) { tooltip = "API: the generated API reference. Folder: Markdown pages from a folder." }
                .WithClass("easydocfx-site-section__kind");
            kind.BindProperty(kindProperty);

            var name = new TextField { tooltip = "The section's name in the navbar. Its URL folder is made from it, e.g. \"Release Notes\" is release-notes/." }
                .WithClass("easydocfx-site-section__name");
            name.BindProperty(property.FindPropertyRelative("m_Name"));

            var folder = new ProjectPathField(property.FindPropertyRelative("m_Folder"), null, null).WithClass("easydocfx-grow");
            folder.tooltip = "The folder with the section's pages, relative to the project. A missing folder is created with a starter page on the next Generate.";

            row.Add(kind);
            row.Add(name);
            row.Add(folder);

            void ShowFolder()
            {
                folder.style.display = kindProperty.enumValueIndex == (int)SectionKind.Folder ? DisplayStyle.Flex : DisplayStyle.None;
            }

            ShowFolder();
            row.TrackPropertyValue(kindProperty, _ => ShowFolder());
            return row;
        }
    }
}
