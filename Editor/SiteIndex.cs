using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EasyDocFX
{
    /// <summary>
    /// Finds the page of a type in the active profile's generated site, from the xrefmap.yml DocFX writes next to
    /// it, and makes its address: on the published site when the profile has a site URL, otherwise in the local
    /// preview. Read again only when the site is regenerated.
    /// </summary>
    internal static class SiteIndex
    {
        private const string k_GlobalNamespaceId = "Global";

        private static string s_File;
        private static DateTime s_ReadAt;
        private static Dictionary<string, string> s_Pages = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The page of a type, such as api/MyGame.Player.html, or null when the site doesn't have one.</summary>
        public static string PageFor(Type type)
        {
            return type == null ? null : PageFor(Uid(type));
        }

        /// <summary>The page of a DocFX uid (a type's full name, a namespace, or a page's own uid), or null.</summary>
        public static string PageFor(string uid)
        {
            return PageFor(EasyDocFXSettings.instance.ActiveProfile.OutputFolder, uid);
        }

        internal static string PageFor(string siteFolder, string uid)
        {
            Load(Path.Combine(Path.GetFullPath(siteFolder), "xrefmap.yml"));
            return uid != null && s_Pages.TryGetValue(uid, out string page) ? page : null;
        }

        /// <summary>The address to open a page at.</summary>
        public static string UrlFor(string page)
        {
            Profile profile = EasyDocFXSettings.instance.ActiveProfile;
            string site = profile.SiteUrl?.Trim();
            return string.IsNullOrEmpty(site) ? PreviewServer.PageUrl(profile.OutputFolder, page) : site.TrimEnd('/') + "/" + page;
        }

        /// <summary>Opens a type's page, or says why there's none.</summary>
        public static void Open(Type type)
        {
            string page = PageFor(type);
            if (page == null)
            {
                Debug.LogWarning($"Easy DocFX: the documentation has no page for {type?.FullName}. Generate it, and check that its "
                    + "assembly and the rules in Project Settings > Easy DocFX include it.");
                return;
            }

            Application.OpenURL(UrlFor(page));
        }

        /// <summary>
        /// DocFX's uid of a type: its full name, with nested types joined by a dot and generics as Name`1. Types outside
        /// any namespace are under the tool's global namespace ID (EasyDocFX.Tool.DocfxConfig.GLOBAL_NAMESPACE_ID).
        /// </summary>
        internal static string Uid(Type type)
        {
            string name = (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName?.Replace('+', '.');
            return string.IsNullOrEmpty(type.Namespace) && name != null ? k_GlobalNamespaceId + "." + name : name;
        }

        private static void Load(string file)
        {
            DateTime written = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
            if (file == s_File && written == s_ReadAt)
            {
                return;
            }

            s_File = file;
            s_ReadAt = written;
            s_Pages = new Dictionary<string, string>(StringComparer.Ordinal);
            if (written == DateTime.MinValue)
            {
                return;
            }

            // Entries are "- uid: X" followed by their keys, "href: Y" among them.
            string uid = null;
            foreach (string line in File.ReadLines(file))
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("- uid: ", StringComparison.Ordinal))
                {
                    uid = trimmed.Substring(7).Trim();
                }
                else if (uid != null && trimmed.StartsWith("href: ", StringComparison.Ordinal))
                {
                    s_Pages[uid] = trimmed.Substring(6).Trim();
                    uid = null;
                }
            }
        }
    }
}
