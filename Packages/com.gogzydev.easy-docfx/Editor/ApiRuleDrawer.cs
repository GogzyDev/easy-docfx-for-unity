using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>Shows an <see cref="ApiRule"/> on one line that reads as a sentence: "Exclude, Attribute, X, Both".</summary>
    [CustomPropertyDrawer(typeof(ApiRule))]
    internal sealed class ApiRuleDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedProperty enabledProperty = property.FindPropertyRelative("m_Enabled");
            SerializedProperty matchByProperty = property.FindPropertyRelative("m_MatchBy");
            var row = new VisualElement().WithClass("easydocfx-row");
            PackageStyles.Add(row, "Common");

            var enabled = new Toggle { tooltip = "Whether the rule is used." };
            enabled.BindProperty(enabledProperty);

            var fields = new VisualElement().WithClass("easydocfx-row").WithClass("easydocfx-grow");

            var action = new EnumField(RuleAction.Include)
            {
                tooltip = "Include documents matches the API scope would leave out. Exclude leaves matches out, and always wins.",
            }.WithClass("easydocfx-api-rule__action");
            action.BindProperty(property.FindPropertyRelative("m_Action"));

            var matchBy = new EnumField(RuleMatch.Attribute) { tooltip = "What the value is compared with." }.WithClass("easydocfx-api-rule__match-by");
            matchBy.BindProperty(matchByProperty);

            var value = new TextField().WithClass("easydocfx-grow");
            value.BindProperty(property.FindPropertyRelative("m_Value"));

            var appliesTo = new EnumField(RuleTarget.Both)
            {
                tooltip = "Whether the rule looks at types, at members, or at both. Leaving out a type leaves out its members.",
            }.WithClass("easydocfx-api-rule__applies-to");
            appliesTo.BindProperty(property.FindPropertyRelative("m_AppliesTo"));

            fields.Add(action);
            fields.Add(matchBy);
            fields.Add(value);
            fields.Add(appliesTo);
            row.Add(enabled);
            row.Add(fields);

            void Refresh()
            {
                fields.SetEnabled(enabledProperty.boolValue);
                value.tooltip = ApiRule.DescribeValue((RuleMatch)matchByProperty.enumValueIndex);
            }

            Refresh();
            row.TrackPropertyValue(enabledProperty, _ => Refresh());
            row.TrackPropertyValue(matchByProperty, _ => Refresh());
            return row;
        }
    }
}
