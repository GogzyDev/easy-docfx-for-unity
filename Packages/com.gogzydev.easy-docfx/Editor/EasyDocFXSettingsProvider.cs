using System;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>
    /// The Project Settings > Easy DocFX page: the settings, the Generate button and the last result, so a
    /// user who never opens an IDE can build and open the docs from one place.
    /// </summary>
    internal sealed class EasyDocFXSettingsProvider : SettingsProvider
    {
        public const string PATH = "Project/Easy DocFX";

        private VisualElement m_SettingsFields;
        private Button m_RunButton;
        private Button m_OpenSiteButton;
        private Button m_OpenLogButton;
        private HelpBox m_Status;

        private EasyDocFXSettingsProvider()
            : base(PATH, SettingsScope.Project, new[] { "DocFX", "documentation", "docs", "API" })
        {
        }

        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new EasyDocFXSettingsProvider();
        }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            EasyDocFXSettings settings = EasyDocFXSettings.instance;
            var serializedSettings = new SerializedObject(settings);

            // The spacing Unity's own settings pages use.
            var page = new VisualElement();
            page.style.paddingLeft = 10;
            page.style.paddingTop = 1;
            page.style.paddingRight = 4;
            rootElement.Add(page);

            var title = new Label("Easy DocFX");
            title.style.fontSize = 19;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 10;
            page.Add(title);

            m_SettingsFields = new VisualElement();
            m_SettingsFields.Add(new PropertyField(serializedSettings.FindProperty("m_OutputFolder")));
            m_SettingsFields.Add(new PropertyField(serializedSettings.FindProperty("m_SiteTitle")));
            m_SettingsFields.Add(new PropertyField(serializedSettings.FindProperty("m_Assemblies")));
            page.Add(m_SettingsFields);

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.marginTop = 10;
            m_RunButton = new Button(OnRunClicked);
            m_RunButton.style.width = 120;
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            m_OpenSiteButton = new Button(OpenSite) { text = "Open site" };
            m_OpenLogButton = new Button(() => EditorUtility.OpenWithDefaultApp(WorkFolder.LogFile)) { text = "Open log" };
            var doctor = new Button(DoctorWindow.Open)
            {
                text = "Doctor",
                tooltip = "Checks the .NET SDK, DocFX and these settings, and says how to fix what Generate needs.",
            };
            buttons.Add(m_RunButton);
            buttons.Add(spacer);
            buttons.Add(m_OpenSiteButton);
            buttons.Add(m_OpenLogButton);
            buttons.Add(doctor);
            page.Add(buttons);

            m_Status = new HelpBox();
            m_Status.style.marginTop = 6;
            page.Add(m_Status);

            page.Bind(serializedSettings);
            page.TrackSerializedObjectValue(serializedSettings, _ =>
            {
                settings.SaveSettings();
                Refresh();
            });
            Generator.Changed += Refresh;
            Refresh();
        }

        public override void OnDeactivate()
        {
            Generator.Changed -= Refresh;
        }

        private static string SitePage => Path.Combine(Path.GetFullPath(EasyDocFXSettings.instance.OutputFolder), "index.html");

        private static void OnRunClicked()
        {
            if (Generator.IsRunning)
            {
                Generator.Cancel();
            }
            else
            {
                Generator.Generate();
            }
        }

        private static void OpenSite()
        {
            Application.OpenURL(new Uri(SitePage).AbsoluteUri);
        }

        /// <summary>Brings buttons and the status line up to date with the run and the files on disk.</summary>
        private void Refresh()
        {
            bool running = Generator.IsRunning;
            m_SettingsFields.SetEnabled(!running);
            m_RunButton.text = running ? "Cancel" : "Generate";
            m_OpenSiteButton.SetEnabled(File.Exists(SitePage));
            m_OpenLogButton.SetEnabled(File.Exists(WorkFolder.LogFile));

            BuildStatus status = BuildStatus.Read();
            bool known = status != null && (status.State == BuildStatus.RUNNING || status.IsFinished);
            m_Status.style.display = known ? DisplayStyle.Flex : DisplayStyle.None;
            if (known)
            {
                m_Status.text = Describe(status);
                m_Status.messageType = status.State == BuildStatus.FAILED ? HelpBoxMessageType.Error
                    : status.Warnings > 0 ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
            }
        }

        private static string Describe(BuildStatus status)
        {
            switch (status.State)
            {
                case BuildStatus.RUNNING:
                    return $"{status.Stage}…";
                case BuildStatus.SUCCEEDED:
                    return $"Last run succeeded with {status.Warnings} warning(s). Site: {status.OutputFolder}";
                case BuildStatus.CANCELLED:
                    return "Last run was cancelled.";
                default:
                    return $"Last run failed: {status.Message} See the log for details.";
            }
        }
    }
}
