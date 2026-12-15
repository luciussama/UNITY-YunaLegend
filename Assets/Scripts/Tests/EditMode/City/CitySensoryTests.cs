using System;
using NUnit.Framework;
using YunaLegend.City.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CitySensoryTests
    {
        [Test]
        public void EarmuffActivation_ReplacesOverloadStressWithCalmReliefAndCameraBreath()
        {
            var run = new CityRun(CityMazeCatalog.CreateDefault());
            for (int i = 0; i < 40 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, true), 0.25f);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);

            // Activate earmuffs and advance until AudioMuffleFactor approaches 1.
            run.Step(new CityInputFrame(0f, 0f, triggerEarmuffs: true, advanceDialogue: false), 0.05f);
            for (int i = 0; i < 10; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), 0.05f);
            }

            CitySensoryFrame relief = CitySensoryEvaluator.Evaluate(run);
            Assert.Greater(relief.MuffleBlend, 0.9f, "Earmuffs must drive high muffle blend.");
            Assert.Greater(relief.ReliefGlow, 0.65f, "Earmuffs must activate calming relief halo.");
            Assert.Greater(relief.CameraBreathPullback, 0.35f, "Camera must pull back gently to create breathing room.");
            Assert.Less(relief.OverloadStress, 0.05f, "Sensory stress must dissolve while earmuffs are active.");
            Assert.Less(relief.NoiseRingIntensity, 0.05f, "Crowd noise ripples must dissolve under earmuffs.");
            Assert.AreEqual(0f, relief.CameraMicroShake, 0.0001f, "Camera micro-shake must be zero under earmuffs.");
            Assert.Less(relief.YunaTension, 0.05f, "Yuna posture tension must relax under earmuffs.");
        }

        [Test]
        public void SkeletonSolver_SensoryTensionHunchesPostureWithoutTiltingHeadRoll()
        {
            CityYunaSkeletonPose relaxed = CityYunaSkeletonSolver.Evaluate(
                walkCycle: 1.0f,
                speedNormalized: 0.8f,
                elapsedSeconds: 0f,
                isOverwhelmed: false,
                turnRateDegreesPerSec: 0f,
                turnHeadingDeltaDegrees: 0f,
                sensoryTension: 0f);

            CityYunaSkeletonPose tense = CityYunaSkeletonSolver.Evaluate(
                walkCycle: 1.0f,
                speedNormalized: 0.8f,
                elapsedSeconds: 0f,
                isOverwhelmed: false,
                turnRateDegreesPerSec: 0f,
                turnHeadingDeltaDegrees: 0f,
                sensoryTension: 1f);

            Assert.Greater(tense.HeadPitch, relaxed.HeadPitch + 4f,
                "High sensory tension should subtly lower Yuna's chin in protective posture.");
            Assert.Greater(tense.ChestPitch, relaxed.ChestPitch + 2f,
                "High sensory tension should subtly hunch chest forward.");
            Assert.AreEqual(0f, tense.HipsRoll + tense.ChestRoll + tense.HeadRoll, 0.01f,
                "Head must remain horizon-level even under sensory tension (zero stiff-neck tilt).");
        }
    }
}
