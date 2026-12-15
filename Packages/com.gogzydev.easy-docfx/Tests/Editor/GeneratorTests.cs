using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EasyDocFX.Tests
{
    internal sealed class GeneratorTests
    {
        /// <summary>
        /// A GenerationStarting handler that calls Fail stops the run before anything is collected, and its message
        /// reaches the result and GenerationFinished: an integration whose export failed must not let a stale site
        /// pass as built.
        /// </summary>
        [Test]
        public void GenerationStarting_FailStopsTheRun()
        {
            GenerationResult finished = null;
            Action<GenerationStartingEventArgs> fail = args => args.Fail("The pages couldn't be exported.");
            Action<GenerationResult> record = result => finished = result;
            EasyDocFXEvents.GenerationStarting += fail;
            EasyDocFXEvents.GenerationFinished += record;
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("couldn't be exported"));

                GenerationResult result = EasyDocFXGenerator.GenerateAndWait();

                Assert.That(result.State, Is.EqualTo(GenerationState.Failed));
                Assert.That(result.Message, Is.EqualTo("The pages couldn't be exported."));
                Assert.That(finished, Is.SameAs(result));
            }
            finally
            {
                EasyDocFXEvents.GenerationStarting -= fail;
                EasyDocFXEvents.GenerationFinished -= record;
            }
        }

        /// <summary>
        /// AddProfile keeps an assembly with a definition asset (added by asset) and one without (added by name), adds
        /// the sections in order, leaves the active profile alone, and refuses a taken name.
        /// </summary>
        [Test]
        public void AddProfile_AddsAssembliesAndSections()
        {
            const string name = "Added By Test";
            string active = EasyDocFXGenerator.ActiveProfile;
            try
            {
                ProfileInfo added = EasyDocFXGenerator.AddProfile(name, new[] { "EasyDocFX.TestFixtures", "Assembly-CSharp" }, "",
                    new[] { SectionInfo.FromFolder("Manual", "Docs/Manual"), SectionInfo.Api("Reference") });

                Assert.That(added.Assemblies, Is.EqualTo(new[] { "EasyDocFX.TestFixtures", "Assembly-CSharp" }));
                Assert.That(added.Sections.Select(section => $"{section.Name}:{section.Kind}:{section.Folder}"),
                    Is.EqualTo(new[] { "Manual:Folder:Docs/Manual", "Reference:Api:" }));
                Assert.That(EasyDocFXGenerator.ActiveProfile, Is.EqualTo(active));
                Assert.Throws<ArgumentException>(() => EasyDocFXGenerator.AddProfile(name, null));
            }
            finally
            {
                Profile profile = EasyDocFXSettings.instance.FindProfile(name);
                if (profile != null)
                {
                    EasyDocFXSettings.instance.RemoveProfile(profile);
                }
            }
        }
    }
}
