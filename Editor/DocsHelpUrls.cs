using System;
using System.IO;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;

namespace EasyDocFX
{
    /// <summary>
    /// Resolves <see cref="DocsHelpURLAttribute"/> addresses: from the script file the attribute is written in to its
    /// class, and from the class to its page in the generated site.
    /// </summary>
    internal static partial class DocsHelpUrls
    {
        [OnCodeLoaded]
        private static void OnCodeLoaded()
        {
            DocsHelpURLAttribute.Resolver = Resolve;
        }

        [OnCodeUnloading]
        private static void OnCodeUnloading()
        {
            DocsHelpURLAttribute.Resolver = null;
        }

        internal static string Resolve(string uid, string sourceFile)
        {
            string page = uid != null ? SiteIndex.PageFor(uid) : SiteIndex.PageFor(ScriptClass(sourceFile));
            return page == null ? null : SiteIndex.UrlFor(page);
        }

        /// <summary>The class of the script at a path the compiler gave, absolute or relative to the project.</summary>
        private static Type ScriptClass(string sourceFile)
        {
            if (string.IsNullOrEmpty(sourceFile))
            {
                return null;
            }

            string project = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
            string path = sourceFile.Replace('\\', '/');
            path = path.StartsWith(project, StringComparison.OrdinalIgnoreCase) ? path.Substring(project.Length) : path;
            return AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass();
        }
    }
}
