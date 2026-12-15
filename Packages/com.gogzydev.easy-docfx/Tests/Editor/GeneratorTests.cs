using System;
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
    }
}
