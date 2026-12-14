using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Tools > Documentation, and "Open Documentation" on scripts (Project window) and on components and
    /// ScriptableObjects (their Inspector menu): generate and browse the docs without opening Project Settings.
    /// </summary>
    internal static class DocumentationMenu
    {
        private const string k_Root = "Tools/Documentation/";
        private const string k_OpenForType = "Open Documentation";

        private static string SiteFolder => EasyDocFXSettings.instance.ActiveProfile.OutputFolder;

        [MenuItem(k_Root + "Open", priority = 1)]
        private static void Open()
        {
            Application.OpenURL(PreviewServer.PageUrl(SiteFolder));
        }

        [MenuItem(k_Root + "Open", true)]
        private static bool CanOpen()
        {
            return File.Exists(Path.Combine(Path.GetFullPath(SiteFolder), "index.html"));
        }

        [MenuItem(k_Root + "Generate", priority = 20)]
        private static void Generate()
        {
            Generator.Generate();
        }

        [MenuItem(k_Root + "Generate and Open", priority = 21)]
        private static void GenerateAndOpen()
        {
            Generator.Generate(openWhenDone: true);
        }

        [MenuItem(k_Root + "Generate", true)]
        [MenuItem(k_Root + "Generate and Open", true)]
        private static bool CanGenerate()
        {
            return !Generator.IsRunning;
        }

        [MenuItem(k_Root + "Cancel Generation", priority = 22)]
        private static void Cancel()
        {
            Generator.Cancel();
        }

        [MenuItem(k_Root + "Cancel Generation", true)]
        private static bool CanCancel()
        {
            return Generator.IsRunning;
        }

        [MenuItem(k_Root + "Log", priority = 40)]
        private static void OpenLog()
        {
            LogWindow.Open();
        }

        [MenuItem(k_Root + "Settings", priority = 41)]
        private static void OpenSettings()
        {
            SettingsService.OpenProjectSettings(EasyDocFXSettingsProvider.PATH);
        }

        [MenuItem(k_Root + "Doctor", priority = 42)]
        private static void OpenDoctor()
        {
            DoctorWindow.Open();
        }

        [MenuItem("Assets/" + k_OpenForType, priority = 2000)]
        private static void OpenForScript()
        {
            SiteIndex.Open(SelectedScriptType());
        }

        [MenuItem("Assets/" + k_OpenForType, true)]
        private static bool CanOpenForScript()
        {
            return SelectedScriptType() != null;
        }

        [MenuItem("CONTEXT/MonoBehaviour/" + k_OpenForType, priority = 2000)]
        [MenuItem("CONTEXT/ScriptableObject/" + k_OpenForType, priority = 2000)]
        private static void OpenForObject(MenuCommand command)
        {
            SiteIndex.Open(command.context.GetType());
        }

        private static Type SelectedScriptType()
        {
            return Selection.activeObject is MonoScript script ? script.GetClass() : null;
        }
    }
}
