using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace EasyDocFX
{
    /// <summary>One warning or error of the last run, as the tool writes it to diagnostics.json.</summary>
    [Serializable]
    internal sealed class Diagnostic
    {
        public string Level = "";
        public string Code = "";
        public string Message = "";
        public string File = "";
        public int Line;

        public bool IsError => Level == "error";

        /// <summary>The last run's diagnostics, errors first; empty when there are none or no run yet.</summary>
        public static List<Diagnostic> ReadLast()
        {
            if (!System.IO.File.Exists(WorkFolder.DiagnosticsFile))
            {
                return new List<Diagnostic>();
            }

            // JsonUtility reads objects only, so the array gets a wrapper.
            string json = "{\"Items\":" + System.IO.File.ReadAllText(WorkFolder.DiagnosticsFile) + "}";
            return JsonUtility.FromJson<DiagnosticList>(json).Items.OrderBy(item => item.IsError ? 0 : 1).ToList();
        }

        [Serializable]
        private sealed class DiagnosticList
        {
            public List<Diagnostic> Items = new List<Diagnostic>();
        }
    }

    /// <summary>
    /// The last run's warnings and errors, each opening the file it's about (a script, a Markdown page, a toc.yml)
    /// on double-click, so broken links and comments get fixed without reading the log.
    /// </summary>
    internal sealed class LogWindow : EditorWindow
    {
        private Label m_Summary;
        private ListView m_List;
        private List<Diagnostic> m_Items = new List<Diagnostic>();

        public static void Open()
        {
            var window = GetWindow<LogWindow>();
            window.titleContent = new GUIContent("Easy DocFX Log");
            window.minSize = new Vector2(480, 200);
        }

        private void CreateGUI()
        {
            PackageStyles.Add(rootVisualElement, "LogWindow");
            var header = new VisualElement().WithClass("easydocfx-log__header");
            m_Summary = new Label().WithClass("easydocfx-log__summary");
            header.Add(m_Summary);
            header.Add(new Button(() => EditorUtility.OpenWithDefaultApp(WorkFolder.LogFile)) { text = "Full log", tooltip = "Everything the last run printed." });
            rootVisualElement.Add(header);

            m_List = new ListView(m_Items, -1, MakeRow, BindRow)
            {
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                selectionType = SelectionType.Single,
            }.WithClass("easydocfx-log__list");
            m_List.itemsChosen += chosen => OpenFile(chosen.OfType<Diagnostic>().FirstOrDefault());
            rootVisualElement.Add(m_List);

            Generator.Changed += Reload;
            Reload();
        }

        private void OnDestroy()
        {
            Generator.Changed -= Reload;
        }

        private void Reload()
        {
            if (m_List == null || Generator.IsRunning)
            {
                return;
            }

            m_Items = Diagnostic.ReadLast();
            m_List.itemsSource = m_Items;
            m_List.RefreshItems();
            BuildStatus status = BuildStatus.Read();
            string result = status == null ? "No run yet." : status.State == BuildStatus.FAILED ? $"Last run failed: {status.Message}" : $"Last run {status.State}.";
            m_Summary.text = $"{result} {m_Items.Count(item => item.IsError)} error(s), {m_Items.Count(item => !item.IsError)} warning(s). "
                + "Double-click one to open its file.";
        }

        private static VisualElement MakeRow()
        {
            var row = new VisualElement().WithClass("easydocfx-log__row");
            row.Add(new Image().WithClass("easydocfx-log__icon"));
            var text = new VisualElement().WithClass("easydocfx-log__text");
            text.Add(new Label().WithClass("easydocfx-log__message"));
            text.Add(new Label().WithClass("easydocfx-log__location"));
            row.Add(text);
            return row;
        }

        private void BindRow(VisualElement row, int index)
        {
            Diagnostic item = m_Items[index];
            row.Q<Image>().image = EditorGUIUtility.IconContent(item.IsError ? "console.erroricon.sml" : "console.warnicon.sml").image;
            row.Q<Label>(className: "easydocfx-log__message").text = string.IsNullOrEmpty(item.Code) ? item.Message : $"{item.Code}: {item.Message}";
            var location = row.Q<Label>(className: "easydocfx-log__location");
            location.text = string.IsNullOrEmpty(item.File) ? "" : ProjectPath(item.File) + (item.Line > 0 ? $":{item.Line}" : "");
            location.style.display = string.IsNullOrEmpty(item.File) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static void OpenFile(Diagnostic item)
        {
            if (item == null || string.IsNullOrEmpty(item.File) || !File.Exists(item.File))
            {
                return;
            }

            // The project's code editor opens scripts and Markdown alike, at the line.
            InternalEditorUtility.OpenFileAtLineExternal(item.File, Math.Max(item.Line, 1));
        }

        /// <summary>Paths inside the project are shown relative to it, as Unity shows them.</summary>
        private static string ProjectPath(string path)
        {
            string project = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
            string full = path.Replace('\\', '/');
            return full.StartsWith(project, StringComparison.OrdinalIgnoreCase) ? full.Substring(project.Length) : full;
        }
    }
}
