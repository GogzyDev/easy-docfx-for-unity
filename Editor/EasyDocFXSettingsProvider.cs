using System;
using System.IO;
using System.Linq;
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

        private EasyDocFXSettings m_Settings;
        private SerializedObject m_SerializedSettings;
        private VisualElement m_SettingsFields;
        private VisualElement m_ProfileFields;
        private DropdownField m_ProfileChoice;
        private VisualElement m_ViewingNote;
        private HelpBox m_ViewingText;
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
            m_Settings = EasyDocFXSettings.instance;
            m_SerializedSettings = new SerializedObject(m_Settings);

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

            m_SettingsFields = new VisualElement();
            m_ProfileChoice = new DropdownField("Profile")
            {
                tooltip = "The profile shown below, for you only: picking one doesn't change the active profile, which Generate, the "
                    + "Tools > Documentation menu and CI build. Each profile is a complete site configuration.",
            }.WithClass("easydocfx-grow");
            m_ProfileChoice.RegisterValueChangedCallback(change =>
            {
                int index = m_ProfileChoice.index;
                if (index >= 0 && index < m_Settings.Profiles.Count && m_Settings.Profiles[index] != m_Settings.ViewedProfile)
                {
                    m_Settings.ViewedProfile = m_Settings.Profiles[index];
                    ShowViewedProfile();
                }
            });
            var profileMenu = new Button(ShowProfileMenu) { text = "Profiles…", tooltip = "Make the shown profile active, or add, duplicate or delete profiles." };
            var profileBar = new VisualElement().WithClass("easydocfx-row");
            profileBar.Add(m_ProfileChoice);
            profileBar.Add(profileMenu);

            m_ViewingNote = new VisualElement().WithClass("easydocfx-row").WithClass("easydocfx-settings__viewing");
            m_ViewingText = new HelpBox("", HelpBoxMessageType.Info).WithClass("easydocfx-grow");
            m_ViewingNote.Add(m_ViewingText);
            m_ViewingNote.Add(new Button(() =>
            {
                m_Settings.SetActiveProfile(m_Settings.ViewedProfile);
                RefreshProfileChoice();
                Refresh();
            }) { text = "Set Active", tooltip = "Make this profile the one Generate builds, for the whole team." });
            m_SettingsFields.Add(Section(profileBar, m_ViewingNote));
            m_ProfileFields = new VisualElement();
            m_SettingsFields.Add(m_ProfileFields);
            page.Add(m_SettingsFields);

            m_RunButton = new Button(OnRunClicked).WithClass("easydocfx-settings__run");
            m_OpenSiteButton = new Button(OpenSite) { text = "Open site" };
            m_OpenLogButton = new Button(LogWindow.Open) { text = "Log", tooltip = "The last run's warnings and errors, each linked to its file." };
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

            page.TrackSerializedObjectValue(m_SerializedSettings, _ =>
            {
                m_Settings.SaveSettings();
                RefreshProfileChoice();
                Refresh();
            });
            ShowViewedProfile();
            Generator.Changed += Refresh;
            Refresh();
        }

        /// <summary>Rebuilds the fields for the viewed profile; only that one is shown and edited.</summary>
        private void ShowViewedProfile()
        {
            m_SerializedSettings.Update();
            m_ProfileFields.Unbind();
            m_ProfileFields.Clear();
            Profile viewed = m_Settings.ViewedProfile;
            string path = $"m_Profiles.Array.data[{m_Settings.Profiles.ToList().IndexOf(viewed)}].";
            SerializedProperty Property(string name) => m_SerializedSettings.FindProperty(path + name);
            PropertyField Field(string name, string label = null) => new PropertyField(Property(name), label);

            SerializedProperty assemblies = Property("m_Assemblies");
            var addAssembly = new Button { text = "Add Compiled Assembly…", tooltip = "Pick from the assemblies Unity compiles in this project." }
                .WithClass("easydocfx-settings__add-assembly");
            addAssembly.clicked += () => AssemblyPicker.Show(addAssembly.worldBound, assemblies);

            // A renamed profile stays active, or shown, under its new name.
            SerializedProperty name = Property("m_Name");
            string previousName = name.stringValue;
            var nameField = new PropertyField(name, "Profile Name");
            nameField.TrackPropertyValue(name, changed =>
            {
                m_Settings.OnProfileRenamed(previousName, changed.stringValue);
                previousName = changed.stringValue;
            });

            m_ProfileFields.Add(Section(nameField, Field("m_OutputFolder"), Field("m_SiteTitle"), Field("m_SiteUrl", "Site URL"), Field("m_WarningsAsErrors")));
            m_ProfileFields.Add(new Label("What to Document").WithClass("easydocfx-settings__header"));
            m_ProfileFields.Add(Section(new PropertyField(assemblies), addAssembly));
            m_ProfileFields.Add(Section(Field("m_ApiScope", "API Scope"), Field("m_ExplicitInterfaceImplementations")));
            m_ProfileFields.Add(Section(Field("m_AddDefines"), Field("m_RemoveDefines")));
            m_ProfileFields.Add(Section(Field("m_Rules")));
            m_ProfileFields.Add(new Label("Site Content").WithClass("easydocfx-settings__header"));
            m_ProfileFields.Add(Section(new ProjectPathField(Property("m_HomePage"), "Home Page", "md"), Field("m_Sections")));
            m_ProfileFields.Add(new Label("Presentation").WithClass("easydocfx-settings__header"));
            m_ProfileFields.Add(CreatePresentationFields(path + "m_Presentation.", viewed.Presentation));
            m_ProfileFields.Bind(m_SerializedSettings);
            RefreshProfileChoice();
        }

        /// <summary>The profile list, with the active profile marked, and the note shown while another one is viewed.</summary>
        private void RefreshProfileChoice()
        {
            Profile active = m_Settings.ActiveProfile;
            Profile viewed = m_Settings.ViewedProfile;
            m_ProfileChoice.choices = m_Settings.Profiles.Select(profile => profile == active ? $"{profile.Name} (active)" : profile.Name).ToList();
            m_ProfileChoice.index = m_Settings.Profiles.ToList().IndexOf(viewed);
            m_ViewingNote.style.display = viewed == active ? DisplayStyle.None : DisplayStyle.Flex;
            m_ViewingText.text = $"Viewing \"{viewed.Name}\". Generate, Open site and the Tools > Documentation menu use the active profile, \"{active.Name}\".";
        }

        private void ShowProfileMenu()
        {
            Profile viewed = m_Settings.ViewedProfile;
            var menu = new GenericMenu();
            if (viewed != m_Settings.ActiveProfile)
            {
                menu.AddItem(new GUIContent($"Set \"{viewed.Name}\" Active"), false, () =>
                {
                    m_Settings.SetActiveProfile(viewed);
                    RefreshProfileChoice();
                    Refresh();
                });
            }
            else
            {
                menu.AddDisabledItem(new GUIContent($"\"{viewed.Name}\" Is Active"));
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("New Profile"), false, () => AddProfile(null, "New Profile"));
            menu.AddItem(new GUIContent($"Duplicate \"{viewed.Name}\""), false, () => AddProfile(viewed, viewed.Name + " Copy"));
            if (m_Settings.Profiles.Count > 1)
            {
                menu.AddItem(new GUIContent($"Delete \"{viewed.Name}\""), false, () => DeleteProfile(viewed));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Delete Profile (the last one stays)"));
            }

            menu.ShowAsContext();
        }

        private void AddProfile(Profile template, string name)
        {
            m_Settings.AddProfile(template, name);
            ShowViewedProfile();
        }

        private void DeleteProfile(Profile profile)
        {
            string active = profile == m_Settings.ActiveProfile ? " It is the active profile; the first remaining profile becomes active." : "";
            if (EditorUtility.DisplayDialog("Delete Profile", $"Delete the profile \"{profile.Name}\" and all its settings?{active}", "Delete", "Cancel"))
            {
                m_Settings.RemoveProfile(profile);
                ShowViewedProfile();
                Refresh();
            }
        }

        private VisualElement CreatePresentationFields(string path, Presentation presentation)
        {
            SerializedProperty Property(string name) => m_SerializedSettings.FindProperty(path + name);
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
                tooltipWarning.style.display = presentation.LosesTooltipTexts ? DisplayStyle.Flex : DisplayStyle.None;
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
            fields.TrackSerializedObjectValue(m_SerializedSettings, _ => ShowTooltipWarning());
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

        private static string SitePage => Path.Combine(Path.GetFullPath(EasyDocFXSettings.instance.ActiveProfile.OutputFolder), "index.html");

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
            Application.OpenURL(PreviewServer.PageUrl(EasyDocFXSettings.instance.ActiveProfile.OutputFolder));
        }

        /// <summary>Brings buttons and the status line up to date with the run and the files on disk.</summary>
        private void Refresh()
        {
            bool running = Generator.IsRunning;
            m_SettingsFields.SetEnabled(!running);
            m_RunButton.text = running ? "Cancel" : "Generate";
            m_OpenSiteButton.SetEnabled(File.Exists(SitePage));
            m_OpenLogButton.SetEnabled(File.Exists(WorkFolder.LogFile) || File.Exists(WorkFolder.DiagnosticsFile));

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
