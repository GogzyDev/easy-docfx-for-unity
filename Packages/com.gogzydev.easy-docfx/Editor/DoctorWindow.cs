using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>
    /// Shows the Doctor's checks in a window of their own, so a user setting up a new machine can keep it open
    /// next to Preferences or an installer and press Run checks after each fix.
    /// </summary>
    internal sealed class DoctorWindow : EditorWindow
    {
        private VisualElement m_Results;

        /// <summary>Opens the window, or focuses it and runs the checks again.</summary>
        public static void Open()
        {
            bool wasOpen = HasOpenInstances<DoctorWindow>();
            var window = GetWindow<DoctorWindow>();
            window.titleContent = new GUIContent("Easy DocFX Doctor");
            window.minSize = new Vector2(520, 260);
            if (wasOpen)
            {
                window.RunChecks();
            }
        }

        private void CreateGUI()
        {
            PackageStyles.Add(rootVisualElement, "DoctorWindow");

            var header = new VisualElement().WithClass("easydocfx-doctor__header");
            header.Add(new Label("Checks everything Generate needs. Fix what's marked, then run the checks again.").WithClass("easydocfx-doctor__intro"));
            header.Add(new Button(RunChecks) { text = "Run checks" });
            rootVisualElement.Add(header);

            var results = new ScrollView().WithClass("easydocfx-doctor__results");
            m_Results = results.contentContainer;
            rootVisualElement.Add(results);

            // Checks start processes, so they run when the window opens and on request, not on every repaint.
            RunChecks();
        }

        private void RunChecks()
        {
            if (m_Results == null)
            {
                return;
            }

            m_Results.Clear();
            foreach (DoctorCheck check in Doctor.Run())
            {
                m_Results.Add(CreateRow(check));
            }
        }

        private static VisualElement CreateRow(DoctorCheck check)
        {
            var row = new VisualElement().WithClass("easydocfx-doctor__row");
            row.Add(new Image { image = EditorGUIUtility.IconContent(IconName(check.Result)).image }.WithClass("easydocfx-doctor__icon"));
            row.Add(new Label(check.Title).WithClass("easydocfx-doctor__name"));
            var message = new Label(check.Message).WithClass("easydocfx-doctor__message");
            message.selection.isSelectable = true;
            row.Add(message);
            foreach ((string label, Action action) in check.Fixes)
            {
                row.Add(new Button(action) { text = label }.WithClass("easydocfx-doctor__fix"));
            }

            return row;
        }

        private static string IconName(CheckResult result)
        {
            switch (result)
            {
                case CheckResult.Passed:
                    return "TestPassed";
                case CheckResult.Warning:
                    return "console.warnicon.sml";
                default:
                    return "console.erroricon.sml";
            }
        }
    }
}
