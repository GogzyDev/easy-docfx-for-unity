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

        [SerializeField]
        [Tooltip("Where the site is written, relative to the project folder. It is emptied before each build, so Easy DocFX only uses an empty folder or one it made.")]
        private string m_OutputFolder = DEFAULT_OUTPUT_FOLDER;

        [SerializeField]
        [Tooltip("Shown in the navbar and the browser tab. Empty uses the product name from Player Settings.")]
        private string m_SiteTitle = "";

        [SerializeField]
        [Tooltip("The assemblies to document: pick an assembly definition, or type the name of an assembly that has none, such as Assembly-CSharp.")]
        private List<AssemblyEntry> m_Assemblies = new List<AssemblyEntry> { AssemblyEntry.FromName("Assembly-CSharp") };

        [SerializeField]
        [Tooltip("The lowest visibility documented. Include rules can add members below it, such as serialized private fields.")]
        private ApiScope m_ApiScope = ApiScope.Public;

        [SerializeField]
        [Tooltip("Document members that explicitly implement an interface (void IService.Run()) whenever the interface is documented.")]
        private bool m_ExplicitInterfaceImplementations = true;

        [SerializeField]
        [Tooltip("Scripting defines added to the editor's, e.g. to document code under #if MY_FEATURE.")]
        private List<string> m_AddDefines = new List<string>();

        [SerializeField]
        [Tooltip("Scripting defines removed from the editor's. Remove UNITY_EDITOR to leave out code under #if UNITY_EDITOR.")]
        private List<string> m_RemoveDefines = new List<string>();

        [SerializeField]
        [Tooltip("Include rules document what the API scope leaves out; exclude rules leave things out and always win. "
            + "Attribute rules also match attributes derived from the one named.")]
        private List<ApiRule> m_Rules = ApiRule.CreateDefaults();

        public string OutputFolder => m_OutputFolder;

        public string SiteTitle => string.IsNullOrWhiteSpace(m_SiteTitle) ? PlayerSettings.productName : m_SiteTitle;

        public IReadOnlyList<AssemblyEntry> Assemblies => m_Assemblies;

        /// <summary>Everything the collect stage reads, in the form it takes.</summary>
        public CollectOptions ToCollectOptions()
        {
            return new CollectOptions
            {
                Assemblies = m_Assemblies,
                OutputFolder = m_OutputFolder,
                SiteTitle = SiteTitle,
                ApiScope = m_ApiScope,
                ExplicitInterfaceImplementations = m_ExplicitInterfaceImplementations,
                AddDefines = m_AddDefines,
                RemoveDefines = m_RemoveDefines,
                Rules = m_Rules,
            };
        }

        private void OnEnable()
        {
            // ScriptableSingleton objects are read-only by default; the settings page edits this one. Set here,
            // not by the page, so the saved file always has the same flags.
            hideFlags = HideFlags.HideAndDontSave & ~HideFlags.NotEditable;
        }

        /// <summary>Writes the settings file; call after every change.</summary>
        public void SaveSettings()
        {
            Save(true);
        }
    }
}
