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

        /// <summary>The dotnet executable to use instead of searching for one; empty to search.</summary>
        public static string DotnetPath
        {
            get => EditorPrefs.GetString(k_DotnetPathKey, "");
            set => EditorPrefs.SetString(k_DotnetPathKey, value?.Trim() ?? "");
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
