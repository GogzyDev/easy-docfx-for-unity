using System;
using System.Collections.Generic;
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
        /// Added and removed defines change what the compiler sees, e.g. removing UNITY_EDITOR.
        /// </summary>
        [Test]
        public void Collect_ResolvesEntriesAndAppliesDefines()
        {
            var definition = AssetDatabase.LoadAssetAtPath<AssemblyDefinitionAsset>(k_FixtureDefinitionPath);
            var options = new CollectOptions
            {
                Assemblies = new[] { AssemblyEntry.FromDefinition(definition), AssemblyEntry.FromName(k_FixtureAssembly), AssemblyEntry.FromName("Missing.Assembly") },
                AddDefines = new[] { "FIXTURE_EXTRA" },
                RemoveDefines = new[] { "UNITY_EDITOR" },
            };
            var warnings = new List<string>();

            Manifest manifest = Collector.Collect(options, warnings);

            Assert.That(manifest.Assemblies.Select(assembly => assembly.Name), Is.EqualTo(new[] { k_FixtureAssembly }));
            Assert.That(warnings, Has.Some.Contains("Missing.Assembly"));
            Assert.That(manifest.Assemblies[0].Defines, Does.Contain("FIXTURE_EXTRA").And.Not.Contain("UNITY_EDITOR"));
        }

        /// <summary>
        /// Section folders become absolute, a section without a folder is skipped with a warning, and a site
        /// without the API section needs no assemblies at all.
        /// </summary>
        [Test]
        public void Collect_ResolvesSections()
        {
            var options = new CollectOptions
            {
                Assemblies = new AssemblyEntry[0],
                Sections = new[] { SiteSection.FromFolder("Manual", "Docs/Manual"), SiteSection.FromFolder("Empty", "") },
            };
            var warnings = new List<string>();

            Manifest manifest = Collector.Collect(options, warnings);

            Assert.That(manifest.Sections.Select(section => section.Name), Is.EqualTo(new[] { "Manual" }));
            Assert.That(manifest.Sections[0].Folder, Is.EqualTo(Path.GetFullPath("Docs/Manual")));
            Assert.That(manifest.Assemblies, Is.Empty);
            Assert.That(warnings, Has.Some.Contains("Section 2"));
        }

        /// <summary>
        /// The contract between the stages, end to end: the tool builds what the editor collects, with the
        /// editor's defines and the default rules. The manifest is a collect-only one, as CI builds it elsewhere: the
        /// tool runs from the copy beside it, and reads its relative paths and copied references. Needs the .NET SDK and DocFX, so it runs on developer machines; CI's Unity image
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
                var options = new CollectOptions { Assemblies = new[] { AssemblyEntry.FromName(k_FixtureAssembly) }, OutputFolder = Path.Combine(root, "site"), SiteTitle = "Fixture" };
                Manifest manifest = Collector.Collect(options, new List<string>());
                string work = Path.Combine(root, "work");
                Collector.MakePortable(manifest, work);
                string manifestFile = Path.Combine(work, "manifest.json");
                Collector.Write(manifest, manifestFile);
                Assert.That(Path.IsPathRooted(manifest.ProjectFolder) || manifest.Assemblies[0].References.Any(Path.IsPathRooted), Is.False);

                RunTool(Collector.PortableToolPath(work), manifestFile);

                var status = JsonUtility.FromJson<BuildStatus>(File.ReadAllText(Path.Combine(root, "work", "status.json")));
                Assert.That(status.State, Is.EqualTo(BuildStatus.SUCCEEDED), status.Message);
                string api = File.ReadAllText(Path.Combine(root, "work", "staging", "api", k_FixtureAssembly + ".FixtureComponent.yml"));
                Assert.That(api, Does.Contain("uid: EasyDocFX.TestFixtures.FixtureComponent.EditorOnlyMethod"));
                // The default rules, with Unity's own attributes: serialized private fields in, other private ones out.
                Assert.That(api, Does.Contain("uid: EasyDocFX.TestFixtures.FixtureComponent.m_SerializedPrivateValue"));
                Assert.That(api, Does.Not.Contain("uid: EasyDocFX.TestFixtures.FixtureComponent.m_PrivateValue"));
                // The default presentation, with Unity's real [Tooltip] and the Unity xref map (downloaded on first use).
                Assert.That(api, Does.Contain("summary: <p>Shown in the Inspector.</p>"));
                string page = File.ReadAllText(Path.Combine(root, "site", "api", k_FixtureAssembly + ".FixtureComponent.html"));
                Assert.That(page, Does.Contain("https://docs.unity3d.com/").And.Contain("ScriptReference/MonoBehaviour.html"));
                // Open Documentation and [DocsHelpURL] find a type's page through the site's xref map.
                Type component = Type.GetType("EasyDocFX.TestFixtures.FixtureComponent, " + k_FixtureAssembly);
                Assert.That(SiteIndex.PageFor(Path.Combine(root, "site"), SiteIndex.Uid(component)), Is.EqualTo("api/EasyDocFX.TestFixtures.FixtureComponent.html"));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        private static void RunTool(string toolPath, string manifestFile)
        {
            string dotnet = DotnetLocator.Find(out string problem);
            if (dotnet == null)
            {
                Assert.Ignore(problem);
            }

            Process process = Generator.StartTool(dotnet, toolPath, manifestFile, "test");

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
