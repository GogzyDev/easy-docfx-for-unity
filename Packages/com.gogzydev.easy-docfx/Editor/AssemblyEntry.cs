using System;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>How an <see cref="AssemblyEntry"/> names its assembly.</summary>
    internal enum AssemblySource
    {
        /// <summary>By assembly definition asset, so renaming the assembly doesn't break the entry.</summary>
        Definition,

        /// <summary>By name, for assemblies without a definition asset, such as Assembly-CSharp or precompiled ones.</summary>
        Name,
    }

    /// <summary>
    /// One assembly to document. Picking the assembly definition asset is the safe default: it follows renames
    /// and can't be misspelled. A name is still needed for assemblies that have no asset, so both are kept
    /// and <see cref="AssemblySource"/> says which one counts.
    /// </summary>
    [Serializable]
    internal sealed class AssemblyEntry
    {
        [SerializeField]
        private AssemblySource m_Source;

        [SerializeField]
        private string m_Name;

        [SerializeField]
        private AssemblyDefinitionAsset m_Definition;

        public static AssemblyEntry FromName(string name)
        {
            return new AssemblyEntry { m_Source = AssemblySource.Name, m_Name = name };
        }

        public static AssemblyEntry FromDefinition(AssemblyDefinitionAsset definition)
        {
            return new AssemblyEntry { m_Source = AssemblySource.Definition, m_Definition = definition };
        }

        /// <summary>The assembly's name, or null when the entry is empty.</summary>
        public string AssemblyName
        {
            get
            {
                if (m_Source == AssemblySource.Name)
                {
                    return string.IsNullOrWhiteSpace(m_Name) ? null : m_Name.Trim();
                }

                if (m_Definition == null)
                {
                    return null;
                }

                // Unity answers with the file name, e.g. "Game.Core.dll".
                string fileName = CompilationPipeline.GetAssemblyNameFromScriptPath(AssetDatabase.GetAssetPath(m_Definition));
                return string.IsNullOrEmpty(fileName) ? null : Path.GetFileNameWithoutExtension(fileName);
            }
        }
    }
}
