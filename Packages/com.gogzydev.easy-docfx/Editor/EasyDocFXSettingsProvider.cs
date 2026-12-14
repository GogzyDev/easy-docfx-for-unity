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
            PropertyField Field(string name, string label = null) => new PropertyField(serializedSettings.FindProperty(name), label);

            // The settings scroll (the window doesn't scroll a page on its own, and would squeeze long lists); the
            // buttons and the status stay in view below them.
            PackageStyles.Add(rootElement, "Common", "SettingsPage");
            var scroll = new ScrollView().WithClass("easydocfx-settings__scroll");
            var page = new VisualElement().WithClass("easydocfx-page");
            var footer = new VisualElement().WithClass("easydocfx-page").WithClass("easydocfx-settings__footer");
            scroll.Add(page);
            rootElement.Add(scroll);
            rootElement.Add(footer);
            page.Add(new Label("Easy DocFX").WithClass("easydocfx-page__title"));

            SerializedProperty assemblies = serializedSettings.FindProperty("m_Assemblies");
            var addAssembly = new Button { text = "Add Compiled Assembly…", tooltip = "Pick from the assemblies Unity compiles in this project." }
                .WithClass("easydocfx-settings__add-assembly");
            addAssembly.clicked += () => AssemblyPicker.Show(addAssembly.worldBound, assemblies);

            m_SettingsFields = new VisualElement();
            m_SettingsFields.Add(Field("m_OutputFolder"));
            m_SettingsFields.Add(Field("m_SiteTitle"));
            m_SettingsFields.Add(new Label("What to Document").WithClass("easydocfx-settings__header"));
            m_SettingsFields.Add(Section(new PropertyField(assemblies), addAssembly));
            m_SettingsFields.Add(Section(Field("m_ApiScope", "API Scope"), Field("m_ExplicitInterfaceImplementations")));
            m_SettingsFields.Add(Section(Field("m_AddDefines"), Field("m_RemoveDefines")));
            m_SettingsFields.Add(Section(Field("m_Rules")));
            m_SettingsFields.Add(new Label("Site Content").WithClass("easydocfx-settings__header"));
            m_SettingsFields.Add(Section(new ProjectPathField(serializedSettings.FindProperty("m_HomePage"), "Home Page", "md"), Field("m_Sections")));
            m_SettingsFields.Add(new Label("Presentation").WithClass("easydocfx-settings__header"));
            m_SettingsFields.Add(CreatePresentationFields(serializedSettings, settings));
            page.Add(m_SettingsFields);

            m_RunButton = new Button(OnRunClicked).WithClass("easydocfx-settings__run");
            m_OpenSiteButton = new Button(OpenSite) { text = "Open site" };
            m_OpenLogButton = new Button(() => EditorUtility.OpenWithDefaultApp(WorkFolder.LogFile)) { text = "Open log" };
            var doctor = new Button(DoctorWindow.Open)
            {
                text = "Doctor",
                tooltip = "Checks the .NET SDK, DocFX and these settings, and says how to fix what Generate needs.",
            };
            var buttons = new VisualElement().WithClass("easydocfx-settings__buttons");
            buttons.Add(m_RunButton);
            buttons.Add(new VisualElement().WithClass("easydocfx-settings__spacer"));
            buttons.Add(m_OpenSiteButton);
            buttons.Add(m_OpenLogButton);
            buttons.Add(doctor);
            footer.Add(buttons);

            m_Status = new HelpBox().WithClass("easydocfx-settings__status");
            footer.Add(m_Status);

            page.Bind(serializedSettings);
            page.TrackSerializedObjectValue(serializedSettings, _ =>
            {
                settings.SaveSettings();
                Refresh();
            });
            Generator.Changed += Refresh;
            Refresh();
        }

        private static VisualElement CreatePresentationFields(SerializedObject serializedSettings, EasyDocFXSettings settings)
        {
            SerializedProperty Property(string name) => serializedSettings.FindProperty("m_Presentation." + name);
            PropertyField Field(string name, string label = null) => new PropertyField(Property(name), label);

            var repository = Section(Field("m_RepositoryUrl", "Repository URL"), Field("m_RepositoryBranch"));
            repository.AddToClassList("easydocfx-settings__indented");
            SerializedProperty sourceLinks = Property("m_SourceLinks");
            void ShowRepository()
            {
                repository.style.display = sourceLinks.boolValue ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var tooltipWarning = new HelpBox("[Tooltip] texts appear nowhere: Tooltip Handling is None and Hidden Attributes hide them "
                + "from the code. Pick Summary Or Remarks, or remove Tooltip from Hidden Attributes.", HelpBoxMessageType.Warning);
            void ShowTooltipWarning()
            {
                tooltipWarning.style.display = settings.Presentation.LosesTooltipTexts ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var fields = new VisualElement();
            fields.Add(Section(
                new ProjectPathField(Property("m_LogoFile"), "Logo", "png,svg,jpg"),
                new ProjectPathField(Property("m_FaviconFile"), "Favicon", "ico,png,svg"),
                Field("m_FooterText")));
            fields.Add(Section(Field("m_PageElements")));
            fields.Add(Section(Field("m_SourceLinks"), repository));
            fields.Add(Section(Field("m_InheritanceLists"), Field("m_InheritedMembers")));
            fields.Add(Section(Field("m_CrossReferences", "Cross-References")));
            fields.Add(Section(new ProjectPathField(Property("m_CustomFolder"), "Custom CSS/JS", null)));
            fields.Add(Section(Field("m_HiddenAttributes"), Field("m_TooltipHandling"), tooltipWarning));

            ShowRepository();
            ShowTooltipWarning();
            fields.TrackPropertyValue(sourceLinks, _ => ShowRepository());
            fields.TrackSerializedObjectValue(serializedSettings, _ => ShowTooltipWarning());
            return fields;
        }

        /// <summary>A group of related fields, spaced from the next group.</summary>
        private static VisualElement Section(params VisualElement[] children)
        {
            var section = new VisualElement().WithClass("easydocfx-settings__section");
            foreach (VisualElement child in children)
            {
                section.Add(child);
            }

            return section;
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
