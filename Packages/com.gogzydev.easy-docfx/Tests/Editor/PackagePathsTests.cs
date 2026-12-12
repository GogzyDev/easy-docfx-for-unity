using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace EasyDocFX.Tests
{
    internal sealed class PackagePathsTests
    {
        /// <summary>Everything the editor runs or reads from the package is found from this folder.</summary>
        [Test]
        public void PackageRoot_IsTheFolderOfThisPackage()
        {
            string manifestPath = Path.Combine(PackagePaths.PackageRoot, "package.json");

            Assert.That(manifestPath, Does.Exist);
            Assert.That(JsonUtility.FromJson<PackageManifest>(File.ReadAllText(manifestPath)).name, Is.EqualTo(PackagePaths.PACKAGE_NAME));
        }

        [System.Serializable]
        private sealed class PackageManifest
        {
            public string name;
        }
    }
}
