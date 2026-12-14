using System;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("EasyDocFX.Editor")]

namespace EasyDocFX
{
    /// <summary>
    /// Points the help icon in a component's or ScriptableObject's Inspector header at its page in the documentation
    /// Easy DocFX generates: the published site when the active profile has a Site URL, otherwise the local preview.
    /// Write it without arguments on the class; the page is found from the script file it's written in, which for
    /// MonoBehaviours and ScriptableObjects always holds the class of the same name.
    /// </summary>
    /// <remarks>
    /// Only the editor resolves the address; in a player build the attribute is inert. A class that inherits the
    /// attribute without declaring its own opens its base class's page.
    /// </remarks>
    /// <example><code>
    /// [DocsHelpURL]
    /// public class Player : MonoBehaviour { }
    /// </code></example>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DocsHelpURLAttribute : HelpURLAttribute
    {
        private readonly string m_Page;
        private readonly string m_SourceFile;

        /// <param name="page">Another page to open instead: a DocFX uid, such as a type's full name or an article's uid.</param>
        /// <param name="sourceFile">Filled in by the compiler; leave it out.</param>
        public DocsHelpURLAttribute(string page = null, [CallerFilePath] string sourceFile = "")
            : base("")
        {
            m_Page = page;
            m_SourceFile = sourceFile;
        }

        /// <summary>The page's address, or empty when the documentation has no page for the class.</summary>
        public override string URL => Resolver?.Invoke(m_Page, m_SourceFile) ?? "";

        /// <summary>Set by the editor: (page uid or null, source file) to an address, or null.</summary>
        internal static Func<string, string, string> Resolver { get; set; }
    }
}
