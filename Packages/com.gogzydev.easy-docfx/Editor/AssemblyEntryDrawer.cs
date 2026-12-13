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
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;

            var source = new EnumField(AssemblySource.Definition);
            source.style.width = 100;
            source.BindProperty(sourceProperty);

            var name = new TextField { tooltip = "The assembly's name, as Unity compiles it (e.g. Assembly-CSharp)." };
            name.style.flexGrow = 1;
            name.BindProperty(property.FindPropertyRelative("m_Name"));

            var definition = new ObjectField { objectType = typeof(AssemblyDefinitionAsset), allowSceneObjects = false };
            definition.style.flexGrow = 1;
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
