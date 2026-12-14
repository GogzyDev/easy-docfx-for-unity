using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// The project's documentation settings, kept in ProjectSettings/ so the whole team, batchmode and CI
    /// build the same site. Every run reads them; nothing else is configured by hand.
    /// </summary>
    [FilePath("ProjectSettings/EasyDocFXSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class EasyDocFXSettings : ScriptableSingleton<EasyDocFXSettings>
    {
        public const string DEFAULT_OUTPUT_FOLDER = "_site";

        private const string k_ViewedProfileKey = "EasyDocFX.ViewedProfile";

        [SerializeField]
        private List<Profile> m_Profiles = new List<Profile> { Profile.Create("Default") };

        [SerializeField]
        [Tooltip("The profile Generate builds, for everyone working on the project and for CI unless it names another.")]
        private string m_ActiveProfile = "Default";

        public IReadOnlyList<Profile> Profiles => m_Profiles;

        /// <summary>The profile Generate builds: the one named active, or else the first.</summary>
        public Profile ActiveProfile => m_Profiles.Find(profile => profile.Name == m_ActiveProfile) ?? m_Profiles[0];


        private void OnEnable()
        {
            // ScriptableSingleton objects are read-only by default; the settings page edits this one. Set here,
            // not by the page, so the saved file always has the same flags.
            hideFlags = HideFlags.HideAndDontSave & ~HideFlags.NotEditable;
            if (m_Profiles.Count == 0)
            {
                m_Profiles.Add(Profile.Create("Default"));
            }
        }

        /// <summary>
        /// The profile the settings page shows, for this user only (UserSettings/, not committed), so looking at another
        /// profile changes nothing for the team. It is the active profile until the user picks another.
        /// </summary>
        public Profile ViewedProfile
        {
            get
            {
                string name = EditorUserSettings.GetConfigValue(k_ViewedProfileKey);
                return m_Profiles.Find(profile => profile.Name == name) ?? ActiveProfile;
            }
            set => EditorUserSettings.SetConfigValue(k_ViewedProfileKey, value?.Name);
        }

        public Profile FindProfile(string name) => m_Profiles.Find(profile => profile.Name == name);

        /// <summary>Makes a profile the one Generate builds, for the whole team.</summary>
        public void SetActiveProfile(Profile profile)
        {
            m_ActiveProfile = profile.Name;
            SaveSettings();
        }

        /// <summary>Adds a profile with a name no other profile has, and shows it; the active profile stays.</summary>
        public Profile AddProfile(Profile template, string name)
        {
            string unique = name;
            for (int i = 2; m_Profiles.Exists(profile => profile.Name == unique); i++)
            {
                unique = $"{name} {i}";
            }

            Profile added = template == null ? Profile.Create(unique) : template.Clone(unique);
            m_Profiles.Add(added);
            SaveSettings();
            ViewedProfile = added;
            return added;
        }

        /// <summary>Removes a profile; the last one stays. Removing the active one makes the first active.</summary>
        public void RemoveProfile(Profile profile)
        {
            bool wasActive = profile == ActiveProfile;
            if (m_Profiles.Count > 1 && m_Profiles.Remove(profile))
            {
                if (wasActive)
                {
                    m_ActiveProfile = m_Profiles[0].Name;
                }

                SaveSettings();
                ViewedProfile = ActiveProfile;
            }
        }

        /// <summary>Keeps the active and viewed profiles pointing at a profile whose name was just changed.</summary>
        public void OnProfileRenamed(string oldName, string newName)
        {
            if (m_ActiveProfile == oldName)
            {
                m_ActiveProfile = newName;
            }

            if (EditorUserSettings.GetConfigValue(k_ViewedProfileKey) == oldName)
            {
                EditorUserSettings.SetConfigValue(k_ViewedProfileKey, newName);
            }

            SaveSettings();
        }

        /// <summary>Writes the settings file; call after every change.</summary>
        public void SaveSettings()
        {
            Save(true);
        }
    }
}
