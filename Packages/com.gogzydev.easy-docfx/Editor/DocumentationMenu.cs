using UnityEditor;

namespace EasyDocFX
{
    /// <summary>Tools > Documentation: generate without opening Project Settings.</summary>
    internal static class DocumentationMenu
    {
        private const string k_Root = "Tools/Documentation/";

        [MenuItem(k_Root + "Generate", priority = 1)]
        private static void Generate()
        {
            Generator.Generate();
        }

        [MenuItem(k_Root + "Generate", true)]
        private static bool CanGenerate()
        {
            return !Generator.IsRunning;
        }

        [MenuItem(k_Root + "Cancel Generation", priority = 2)]
        private static void Cancel()
        {
            Generator.Cancel();
        }

        [MenuItem(k_Root + "Cancel Generation", true)]
        private static bool CanCancel()
        {
            return Generator.IsRunning;
        }

        [MenuItem(k_Root + "Doctor", priority = 21)]
        private static void OpenDoctor()
        {
            DoctorWindow.Open();
        }

        [MenuItem(k_Root + "Settings", priority = 20)]
        private static void OpenSettings()
        {
            SettingsService.OpenProjectSettings(EasyDocFXSettingsProvider.PATH);
        }
    }
}
