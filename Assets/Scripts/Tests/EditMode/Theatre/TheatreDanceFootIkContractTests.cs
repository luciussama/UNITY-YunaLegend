using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceFootIkContractTests
    {
        private const string ControllerPath = "Assets/Art/Theatre/Resources/TheatreDance/Animations/TheatreDanceDancer.controller";

        [Test]
        public void AllFourteenSectionMocapStatesUseContactGatedIkPassInsteadOfGlobalFootIk()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.layers[0].iKPass, Is.True, "Base layer must enable iKPass for contact-gated Foot IK.");
            AnimatorState[] states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            AnimatorState[] dance = states.Where(state => state.name.StartsWith("mixamo-", StringComparison.Ordinal)).ToArray();
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(
                Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            Assert.That(dance.Length, Is.EqualTo(14));
            CollectionAssert.AreEquivalent(manifest.clips.Select(clip => clip.stateName), dance.Select(state => state.name));
            foreach (AnimatorState state in dance)
            {
                Assert.That(state.iKOnFeet, Is.False, state.name + " must not force global iKOnFeet during airborne/kick phases.");
                Assert.That(state.motion, Is.InstanceOf<AnimationClip>());
                Assert.That(((AnimationClip)state.motion).humanMotion, Is.True, state.name);
            }
        }

        [Test]
        public void FootIkPolicyGatesWeightByContactFlightAndSingleLegSwing()
        {
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFlightWeight(0f, false, true), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFlightWeight(0.002f, false, true), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFlightWeight(0.05f, false, true), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFlightWeight(0f, true, true), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFlightWeight(0f, false, false), Is.EqualTo(0f).Within(1e-6f));

            // Grounded support foot keeps IK while raised kicking foot is released
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFootWeight(0f, 0f, false, true), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(TheatreDanceFootIkPolicy.EvaluateFootWeight(0f, 0.15f, false, true), Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void ShortClipsAlternateFourPlusFourWithSectionPartnerWithinEightBeatPhrase()
        {
            var manifest = new TheatreDanceMixamoManifest
            {
                clips = new[]
                {
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-short-a", section = "IntroGroove", loopBeatCount = 4, playbackRate = 1.0f, clipLengthSeconds = 2.0f },
                    new TheatreDanceMixamoClipEntry { stateName = "mixamo-full-b", section = "IntroGroove", loopBeatCount = 8, playbackRate = 1.0f, clipLengthSeconds = 4.0f }
                }
            };

            // Phrase 0 starts on short-a (beats 0..3) and alternates to full-b on beats 4..7
            var firstHalf = manifest.ResolveClip(1, TheatreDanceDancerId.Yuna, out int start1);
            var secondHalf = manifest.ResolveClip(5, TheatreDanceDancerId.Yuna, out int start2);
            Assert.That(firstHalf.stateName, Is.EqualTo("mixamo-short-a"));
            Assert.That(start1, Is.EqualTo(0));
            Assert.That(secondHalf.stateName, Is.EqualTo("mixamo-full-b"));
            Assert.That(start2, Is.EqualTo(4));

            // Phrase 1 starts on full-b (8 beats) and holds full-b across all 8 beats
            var phrase1First = manifest.ResolveClip(9, TheatreDanceDancerId.Yuna, out int p1s1);
            var phrase1Second = manifest.ResolveClip(13, TheatreDanceDancerId.Yuna, out int p1s2);
            Assert.That(phrase1First.stateName, Is.EqualTo("mixamo-full-b"));
            Assert.That(phrase1Second.stateName, Is.EqualTo("mixamo-full-b"));
            Assert.That(p1s1, Is.EqualTo(8));
            Assert.That(p1s2, Is.EqualTo(8));
        }

        [Test]
        public void ProductionManifestKeepsAllClipsWithinNaturalSpeedAndRestoresFullLoopsWhereSupported()
        {
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(
                Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            Assert.That(manifest.clips.Length, Is.EqualTo(14));
            int fullEightBeatCount = 0;
            foreach (TheatreDanceMixamoClipEntry entry in manifest.clips)
            {
                Assert.That(entry.playbackRate, Is.InRange(0.9f, 1.1f), entry.stateName + " must stay in natural 0.9-1.1 rate window.");
                if (entry.loopBeatCount >= 8)
                {
                    fullEightBeatCount++;
                }
            }
            Assert.That(fullEightBeatCount, Is.GreaterThanOrEqualTo(11), "All 11 long Mixamo clips must run full 8-beat loops.");
        }

        [Test]
        public void AllThreeClumsyGagsDisableFootIkSoImpactAndRewindRemainUnconstrained()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimatorState[] states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            AnimatorState[] clumsy = states.Where(state => TheatreDanceClumsyCatalog.IsClumsyState(state.name)).ToArray();
            var catalog = JsonUtility.FromJson<TheatreDanceClumsyCatalog>(
                Resources.Load<TextAsset>("TheatreDance/clumsy-catalog").text);
            Assert.That(clumsy.Length, Is.EqualTo(3));
            CollectionAssert.AreEquivalent(catalog.clips.Select(clip => clip.stateName), clumsy.Select(state => state.name));
            foreach (AnimatorState state in clumsy)
            {
                Assert.That(state.iKOnFeet, Is.False, state.name + " must be able to leave the standing support pose.");
                Assert.That(state.motion, Is.InstanceOf<AnimationClip>());
                Assert.That(((AnimationClip)state.motion).humanMotion, Is.True, state.name);
            }
        }

        [Test]
        public void NineOriginalImprovisationsAndFinalBowKeepTheirOriginalMotions()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimatorState[] states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            var expected = Enumerable.Range((int)TheatreDanceClipId.ErrorSpin, 9)
                .Select(value => TheatreDanceChoreographyState.ClipStateName((TheatreDanceClipId)value))
                .Concat(new[] { TheatreDanceChoreographyState.ClipStateName(TheatreDanceClipId.Reverencia) });
            foreach (string name in expected)
            {
                AnimatorState[] matches = states.Where(state => state.name == name).ToArray();
                Assert.That(matches.Length, Is.EqualTo(1), name);
                Assert.That(matches[0].motion, Is.InstanceOf<AnimationClip>(), name);
                Assert.That(matches[0].motion.name, Is.EqualTo(name));
            }
        }
    }
}
