using UnityEditor;
using UnityEditor.UIElements;
using UnityEditorInternal;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>
    /// Shows an <see cref="AssemblyEntry"/> on one line: the source to pick from, then only the field that
    /// source reads, so an entry never shows a name and an asset that disagree.
    /// </summary>
    [CustomPropertyDrawer(typeof(AssemblyEntry))]
    internal sealed class AssemblyEntryDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedProperty sourceProperty = property.FindPropertyRelative("m_Source");
            var row = new VisualElement().WithClass("easydocfx-row");
            PackageStyles.Add(row, "Common");

            var source = new EnumField(AssemblySource.Definition).WithClass("easydocfx-assembly-entry__source");
            source.BindProperty(sourceProperty);

            var name = new TextField { tooltip = "The assembly's name, as Unity compiles it (e.g. Assembly-CSharp)." }.WithClass("easydocfx-grow");
            name.BindProperty(property.FindPropertyRelative("m_Name"));

            var definition = new ObjectField { objectType = typeof(AssemblyDefinitionAsset), allowSceneObjects = false }.WithClass("easydocfx-grow");
            definition.BindProperty(property.FindPropertyRelative("m_Definition"));

            row.Add(source);
            row.Add(name);
            row.Add(definition);

            void ShowSourceField()
            {
                bool byName = sourceProperty.enumValueIndex == (int)AssemblySource.Name;
                name.style.display = byName ? DisplayStyle.Flex : DisplayStyle.None;
                definition.style.display = byName ? DisplayStyle.None : DisplayStyle.Flex;
            }

            ShowSourceField();
            row.TrackPropertyValue(sourceProperty, _ => ShowSourceField());
            return row;
        }
    }
}
