using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// A menu of the assemblies Unity compiles, so filling the Assemblies list needs no typing: an assembly with a
    /// definition is added by asset (follows renames), one without, such as Assembly-CSharp, by name.
    /// </summary>
    internal static class AssemblyPicker
    {
        public static void Show(Rect buttonRect, SerializedProperty entries)
        {
            var listed = new HashSet<string>();
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = (AssemblyEntry)entries.GetArrayElementAtIndex(i).boxedValue;
                if (entry.AssemblyName != null)
                {
                    listed.Add(entry.AssemblyName);
                }
            }

            var menu = new GenericMenu();
            foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.Editor).OrderBy(assembly => assembly.name))
            {
                string definitionPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assembly.name);
                string label = $"{Group(definitionPath)}/{assembly.name}";
                if (listed.Contains(assembly.name))
                {
                    menu.AddDisabledItem(new GUIContent(label), true);
                }
                else
                {
                    menu.AddItem(new GUIContent(label), false, () => Add(entries, assembly.name, definitionPath));
                }
            }

            menu.DropDown(buttonRect);
        }

        /// <summary>Menu folders: the project's own assemblies, each package's, and those without a definition.</summary>
        private static string Group(string definitionPath)
        {
            if (definitionPath == null)
            {
                return "Without Assembly Definition";
            }

            string[] parts = definitionPath.Split('/');
            return parts[0] == "Packages" && parts.Length > 1 ? $"Packages/{parts[1]}" : "Assets";
        }

        private static void Add(SerializedProperty entries, string name, string definitionPath)
        {
            var definition = definitionPath == null ? null : AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(definitionPath);
            entries.serializedObject.Update();
            int index = entries.arraySize;
            entries.InsertArrayElementAtIndex(index);
            entries.GetArrayElementAtIndex(index).boxedValue = definition != null ? AssemblyEntry.FromDefinition(definition) : AssemblyEntry.FromName(name);
            entries.serializedObject.ApplyModifiedProperties();
        }
    }
}
