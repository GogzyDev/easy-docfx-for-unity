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
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.paddingLeft = 6;
            header.style.paddingRight = 6;
            header.style.paddingTop = 6;
            var intro = new Label("Checks everything Generate needs. Fix what's marked, then run the checks again.");
            intro.style.whiteSpace = WhiteSpace.Normal;
            intro.style.flexGrow = 1;
            intro.style.flexShrink = 1;
            header.Add(intro);
            header.Add(new Button(RunChecks) { text = "Run checks" });
            rootVisualElement.Add(header);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.paddingLeft = 6;
            scroll.contentContainer.style.paddingRight = 6;
            scroll.contentContainer.style.paddingBottom = 6;
            m_Results = scroll.contentContainer;
            rootVisualElement.Add(scroll);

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
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexStart;
            row.style.marginTop = 6;

            var icon = new Image { image = EditorGUIUtility.IconContent(IconName(check.Result)).image };
            icon.style.width = 16;
            icon.style.height = 16;
            icon.style.flexShrink = 0;
            icon.style.marginRight = 4;
            row.Add(icon);

            var name = new Label(check.Title);
            name.style.width = 100;
            name.style.flexShrink = 0;
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Add(name);

            var message = new Label(check.Message);
            message.style.whiteSpace = WhiteSpace.Normal;
            message.style.flexGrow = 1;
            message.style.flexShrink = 1;
            message.selection.isSelectable = true;
            row.Add(message);

            foreach ((string label, Action action) in check.Fixes)
            {
                var fix = new Button(action) { text = label };
                fix.style.flexShrink = 0;
                row.Add(fix);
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
