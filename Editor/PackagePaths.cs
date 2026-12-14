using System.IO;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyDocFX
{
    /// <summary>
    /// Where the package's own files are. The package may be embedded (Packages/), or installed from a
    /// git URL or a registry (Library/PackageCache/), so its folder is asked from the Package Manager
    /// instead of being assumed.
    /// </summary>
    internal static class PackagePaths
    {
        public const string PACKAGE_NAME = "com.gogzydev.easy-docfx";

        private const string k_ToolsFolderName = "Tools~";
        private const string k_ToolFileName = "EasyDocFX.Tool.dll";

        /// <summary>Absolute path of the package folder.</summary>
        public static string PackageRoot => PackageInfo.FindForAssembly(typeof(PackagePaths).Assembly).resolvedPath;

        /// <summary>
        /// The bundled build-stage tool. Releases ship it; in this repository it exists after
        /// Tooling/publish-tool.sh has run.
        /// </summary>
        public static string ToolPath => Path.Combine(PackageRoot, k_ToolsFolderName, k_ToolFileName);
    }
}
