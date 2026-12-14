using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>
    /// A path setting with a Browse button. Picked paths inside the project are stored relative to it, so the
    /// settings file works on every teammate's machine.
    /// </summary>
    internal sealed class ProjectPathField : VisualElement
    {
        /// <param name="extension">A file extension to pick (without the dot), or null to pick a folder.</param>
        public ProjectPathField(SerializedProperty property, string label, string extension)
        {
            this.WithClass("easydocfx-row");
            var path = new TextField(label) { tooltip = property.tooltip }.WithClass("easydocfx-grow");
            path.BindProperty(property);
            Add(path);
            Add(new Button(() =>
            {
                string current = Path.GetFullPath(string.IsNullOrEmpty(path.value) ? "." : path.value);
                string selected = extension == null
                    ? EditorUtility.OpenFolderPanel("Select a folder", Directory.Exists(current) ? current : ".", "")
                    : EditorUtility.OpenFilePanel("Select a file", Path.GetDirectoryName(current), extension);
                if (!string.IsNullOrEmpty(selected))
                {
                    path.value = ToProjectPath(selected);
                }
            }) { text = "Browse…" });
        }

        private static string ToProjectPath(string path)
        {
            string project = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
            string full = Path.GetFullPath(path).Replace('\\', '/');
            return full.StartsWith(project, System.StringComparison.OrdinalIgnoreCase) ? full.Substring(project.Length) : full;
        }
    }
}
