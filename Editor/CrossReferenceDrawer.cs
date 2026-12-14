using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>Shows a <see cref="CrossReference"/> on one line: its kind, then a URL field or a file picker.</summary>
    [CustomPropertyDrawer(typeof(CrossReference))]
    internal sealed class CrossReferenceDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedProperty kindProperty = property.FindPropertyRelative("m_Kind");
            SerializedProperty valueProperty = property.FindPropertyRelative("m_Value");
            var row = new VisualElement().WithClass("easydocfx-row");
            PackageStyles.Add(row, "Common");

            var kind = new EnumField(CrossReferenceKind.Url)
            {
                tooltip = "Unity: the Scripting Reference for this Unity version. URL or File: another site's xrefmap.yml.",
            }.WithClass("easydocfx-cross-reference__kind");
            kind.BindProperty(kindProperty);

            var url = new TextField { tooltip = "The xrefmap.yml URL, e.g. https://example.com/docs/xrefmap.yml." }.WithClass("easydocfx-grow");
            url.BindProperty(valueProperty);
            var file = new ProjectPathField(valueProperty, null, "yml").WithClass("easydocfx-grow");
            file.tooltip = "The xrefmap.yml file, relative to the project.";

            row.Add(kind);
            row.Add(url);
            row.Add(file);

            void ShowValue()
            {
                var current = (CrossReferenceKind)kindProperty.enumValueIndex;
                url.style.display = current == CrossReferenceKind.Url ? DisplayStyle.Flex : DisplayStyle.None;
                file.style.display = current == CrossReferenceKind.File ? DisplayStyle.Flex : DisplayStyle.None;
            }

            ShowValue();
            row.TrackPropertyValue(kindProperty, _ => ShowValue());
            return row;
        }
    }
}
