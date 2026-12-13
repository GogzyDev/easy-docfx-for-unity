using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace EasyDocFX.Tests
{
    internal sealed class CollectorTests
    {
        private const string k_FixtureAssembly = "EasyDocFX.TestFixtures";
        private const string k_FixtureDefinitionPath = "Assets/TestFixtures/EasyDocFX.TestFixtures.asmdef";

        /// <summary>
        /// Entries resolve by asset or by name, a duplicate counts once, and an assembly Unity doesn't compile
        /// (such as the default Assembly-CSharp in a project without loose scripts) is skipped with a warning.
        /// </summary>
        [Test]
        public void Collect_ResolvesEntriesAndSkipsMissingAssemblies()
        {
            var definition = AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(k_FixtureDefinitionPath);
            var entries = new[] { AssemblyEntry.FromDefinition(definition), AssemblyEntry.FromName(k_FixtureAssembly), AssemblyEntry.FromName("Missing.Assembly") };
            var warnings = new List<string>();

            Manifest manifest = Collector.Collect(entries, "site", "Fixture", warnings);

            Assert.That(manifest.Assemblies.Select(assembly => assembly.Name), Is.EqualTo(new[] { k_FixtureAssembly }));
            Assert.That(warnings, Has.Some.Contains("Missing.Assembly"));
        }

        /// <summary>
        /// The contract between the stages, end to end: the tool builds what the editor collects, with the
        /// editor's defines. Needs the .NET SDK and DocFX, so it runs on developer machines; CI's Unity image
        /// has no .NET SDK and covers the tool side in its own job.
        /// </summary>
        [Test]
        public void Collect_ToolBuildsTheFixtureAssembly()
        {
            if (!File.Exists(PackagePaths.ToolPath))
            {
                Assert.Ignore($"No build tool at {PackagePaths.ToolPath}; run Tooling/publish-tool.sh.");
            }

            string root = Path.Combine(Path.GetTempPath(), "EasyDocFX.Tests", Guid.NewGuid().ToString("N"));
            try
            {
                Manifest manifest = Collector.Collect(new[] { AssemblyEntry.FromName(k_FixtureAssembly) }, Path.Combine(root, "site"), "Fixture", new List<string>());
                string manifestFile = Path.Combine(root, "work", "manifest.json");
                Collector.Write(manifest, manifestFile);

                RunTool(manifestFile);

                var status = JsonUtility.FromJson<BuildStatus>(File.ReadAllText(Path.Combine(root, "work", "status.json")));
                Assert.That(status.State, Is.EqualTo(BuildStatus.SUCCEEDED), status.Message);
                string api = File.ReadAllText(Path.Combine(root, "work", "staging", "api", k_FixtureAssembly + ".FixtureComponent.yml"));
                Assert.That(api, Does.Contain("uid: EasyDocFX.TestFixtures.FixtureComponent.EditorOnlyMethod"));
                Assert.That(Path.Combine(root, "site", "index.html"), Does.Exist);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void RunTool(string manifestFile)
        {
            Process process;
            try
            {
                process = Generator.StartTool(PackagePaths.ToolPath, manifestFile, "test");
            }
            catch (Win32Exception)
            {
                Assert.Ignore("The 'dotnet' command isn't available.");
                return;
            }

            using (process)
            {
                if (!process.WaitForExit(120000))
                {
                    ProcessTree.Kill(process.Id);
                    Assert.Fail("The tool didn't finish within 2 minutes.");
                }
            }
        }
    }
}
