using System.IO;
using NUnit.Framework;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyDocFX.Tests
{
    internal sealed class PackagePathsTests
    {
        /// <summary>Everything the editor runs or reads from the package is found from this folder.</summary>
        [Test]
        public void PackageRoot_IsTheFolderOfThisPackage()
        {
            PackageInfo package = PackageInfo.FindForAssetPath(Path.Combine("Packages", PackagePaths.PACKAGE_NAME, "package.json"));

            Assert.That(Path.Combine(PackagePaths.PackageRoot, "package.json"), Does.Exist);
            Assert.That(package?.resolvedPath, Is.EqualTo(PackagePaths.PackageRoot));
        }
    }
}
