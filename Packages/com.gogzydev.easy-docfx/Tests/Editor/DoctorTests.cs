using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace EasyDocFX.Tests
{
    internal sealed class DoctorTests
    {
        /// <summary>
        /// An override is used as given and a wrong one is reported, never swapped for another dotnet; without
        /// one, PATH comes before the usual install folders.
        /// </summary>
        [Test]
        public void DotnetLocator_PrefersOverrideThenPathThenKnownLocations()
        {
            string root = Path.Combine(Path.GetTempPath(), "EasyDocFX.Tests", Guid.NewGuid().ToString("N"));
            string executable = Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet";
            string onPath = Path.Combine(root, "on-path", executable);
            string known = Path.Combine(root, "known", executable);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(onPath));
                Directory.CreateDirectory(Path.GetDirectoryName(known));
                File.WriteAllText(onPath, "");
                File.WriteAllText(known, "");
                string pathVariable = Path.Combine(root, "empty") + Path.PathSeparator + Path.GetDirectoryName(onPath);

                Assert.That(DotnetLocator.Find(known, null, pathVariable, new string[0], out _), Is.EqualTo(known));
                Assert.That(DotnetLocator.Find(Path.Combine(root, "missing"), null, pathVariable, new[] { known }, out string problem), Is.Null);
                Assert.That(problem, Does.Contain("Preferences > Easy DocFX"));
                Assert.That(DotnetLocator.Find("", null, pathVariable, new[] { known }, out _), Is.EqualTo(onPath));
                Assert.That(DotnetLocator.Find("", null, "", new[] { known }, out _), Is.EqualTo(known));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>The SDK list decides whether the tool can run at all; previews and odd lines must not break it.</summary>
        [TestCase("10.0.115 [/usr/lib/dotnet/sdk]\n8.0.400 [/usr/lib/dotnet/sdk]\n", "10.0.115")]
        [TestCase("9.0.100 [C:\\Program Files\\dotnet\\sdk]\n11.0.100-preview.2.26001.1 [C:\\Program Files\\dotnet\\sdk]\r\n", "11.0.100")]
        [TestCase("", null)]
        public void NewestSdk_ReadsListSdksOutput(string output, string expected)
        {
            Assert.That(Doctor.NewestSdk(output)?.ToString(), Is.EqualTo(expected));
        }
    }
}
