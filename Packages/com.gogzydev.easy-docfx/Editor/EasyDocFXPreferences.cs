using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>
    /// Per-user settings, kept in EditorPrefs because they describe this machine rather than the project:
    /// the path to <c>dotnet</c> differs between machines and must not be committed with the project settings.
    /// Shown in Preferences > Easy DocFX.
    /// </summary>
    internal static class EasyDocFXPreferences
    {
        public const string PATH = "Preferences/Easy DocFX";

        private const string k_DotnetPathKey = "EasyDocFX.DotnetPath";
        private const string k_PreviewServerKey = "EasyDocFX.UsePreviewServer";

        /// <summary>The dotnet executable to use instead of searching for one; empty to search.</summary>
        public static string DotnetPath
        {
            get => EditorPrefs.GetString(k_DotnetPathKey, "");
            set => EditorPrefs.SetString(k_DotnetPathKey, value?.Trim() ?? "");
        }

        /// <summary>Whether sites open through the local preview server; off opens them from disk.</summary>
        public static bool UsePreviewServer
        {
            get => EditorPrefs.GetBool(k_PreviewServerKey, true);
            set
            {
                EditorPrefs.SetBool(k_PreviewServerKey, value);
                if (!value)
                {
                    PreviewServer.Stop();
                }
            }
        }

        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider(PATH, SettingsScope.User, new[] { "DocFX", "dotnet", ".NET" })
            {
                activateHandler = (searchContext, rootElement) => rootElement.Add(CreatePage()),
            };
        }

        private static VisualElement CreatePage()
        {
            var page = new VisualElement().WithClass("easydocfx-page");
            PackageStyles.Add(page, "Common");
            page.Add(new Label("Easy DocFX").WithClass("easydocfx-page__title"));

            var found = new HelpBox("", HelpBoxMessageType.Info);
            var row = new VisualElement().WithClass("easydocfx-row");
            var path = new TextField("dotnet Path")
            {
                value = DotnetPath,
                tooltip = "The dotnet executable of a .NET SDK 10 or newer. Leave empty to find it on PATH or in its usual install folders.",
            }.WithClass("easydocfx-grow");
            var browse = new Button(() =>
            {
                string selected = EditorUtility.OpenFilePanel("Select the dotnet executable", "", "");
                if (!string.IsNullOrEmpty(selected))
                {
                    path.value = selected;
                }
            }) { text = "Browse…" };
            row.Add(path);
            row.Add(browse);
            page.Add(row);
            page.Add(found);

            void ShowFound()
            {
                string dotnet = DotnetLocator.Find(out string problem);
                found.text = dotnet != null ? $"Using {dotnet}" : problem;
                found.messageType = dotnet != null ? HelpBoxMessageType.Info : HelpBoxMessageType.Error;
            }

            var preview = new Toggle("Preview Server")
            {
                value = UsePreviewServer,
                tooltip = "Open generated sites through a web server on this computer (localhost only), which DocFX's table of contents "
                    + "and search need. It starts when a site is opened and stops after 30 idle minutes or when the editor quits. "
                    + "Off opens sites from disk.",
            };
            preview.RegisterValueChangedCallback(change => UsePreviewServer = change.newValue);
            page.Add(preview);

            path.RegisterValueChangedCallback(change =>
            {
                DotnetPath = change.newValue;
                ShowFound();
            });
            ShowFound();
            return page;
        }
    }
}
