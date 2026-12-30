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
        public void AllFourteenSectionMocapStatesRetainHumanoidFootIkAfterImport()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            AnimatorState[] states = controller.layers[0].stateMachine.states.Select(child => child.state).ToArray();
            AnimatorState[] dance = states.Where(state => state.name.StartsWith("mixamo-", StringComparison.Ordinal)).ToArray();
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(
                Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            Assert.That(dance.Length, Is.EqualTo(14));
            CollectionAssert.AreEquivalent(manifest.clips.Select(clip => clip.stateName), dance.Select(state => state.name));
            foreach (AnimatorState state in dance)
            {
                Assert.That(state.iKOnFeet, Is.True, state.name + " must preserve retargeted foot orientation.");
                Assert.That(state.motion, Is.InstanceOf<AnimationClip>());
                Assert.That(((AnimationClip)state.motion).humanMotion, Is.True, state.name);
            }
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
