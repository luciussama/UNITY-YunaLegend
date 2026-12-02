using System.IO;
using NUnit.Framework;
using YunaLegend.Illustrated25D.Preview.Controllers;

namespace YunaLegend.Illustrated25D.Tests
{
    public sealed class TrueExitDoorTimelineTests
    {
        [Test]
        public void HasReachedDoorway_RequiresPlatform37GroundedAndWithinDoorThreshold()
        {
            const float platformX = 12.0f;

            // Ainda na plataforma 36 ou no ar nao deve acionar
            Assert.IsFalse(TrueExitDoorTimeline.HasReachedDoorway(36, true, false, platformX, platformX));
            Assert.IsFalse(TrueExitDoorTimeline.HasReachedDoorway(37, false, false, platformX, platformX));
            Assert.IsFalse(TrueExitDoorTimeline.HasReachedDoorway(37, true, true, platformX, platformX));

            // Borda direita da Plataforma 37: Yuna ainda precisa correr ate o vao da porta
            Assert.IsFalse(TrueExitDoorTimeline.HasReachedDoorway(37, true, false, platformX + 2.1f, platformX));

            // Ao alcancar a soleira / centro da porta de madeira (correndo da direita para a esquerda), aciona entrada
            Assert.IsTrue(TrueExitDoorTimeline.HasReachedDoorway(37, true, false, platformX + 0.35f, platformX));
            Assert.IsTrue(TrueExitDoorTimeline.HasReachedDoorway(37, true, false, platformX - 0.50f, platformX));
        }

        [Test]
        public void EvaluateIdleGlow_RemainsVisibleInPenumbra_AndIntensifiesAsYunaApproaches()
        {
            TrueExitDoorSample farSample = TrueExitDoorTimeline.EvaluateIdleGlow(0.5f, 12.0f);
            TrueExitDoorSample nearSample = TrueExitDoorTimeline.EvaluateIdleGlow(0.5f, 0.5f);

            Assert.Greater(farSample.InteriorGlowAlpha, 0.30f, "Luz quente interior deve permanecer visivel a distancia.");
            Assert.Greater(farSample.HaloAlpha, 0.15f, "Halo ambar deve orientar a jogadora na penumbra.");
            Assert.Greater(nearSample.InteriorGlowAlpha, farSample.InteriorGlowAlpha);
            Assert.Greater(nearSample.ThresholdSpillAlpha, farSample.ThresholdSpillAlpha);
            Assert.IsFalse(nearSample.ReadyToTransition);
        }

        [Test]
        public void EvaluateDoorEntry_OpensWarmlyAndSignalsTransitionAtDuration()
        {
            TrueExitDoorSample start = TrueExitDoorTimeline.EvaluateDoorEntry(0f);
            TrueExitDoorSample mid = TrueExitDoorTimeline.EvaluateDoorEntry(TrueExitDoorTimeline.DoorEntryDurationSeconds * 0.55f);
            TrueExitDoorSample end = TrueExitDoorTimeline.EvaluateDoorEntry(TrueExitDoorTimeline.DoorEntryDurationSeconds);

            Assert.IsFalse(start.ReadyToTransition);
            Assert.IsFalse(mid.ReadyToTransition);
            Assert.IsTrue(end.ReadyToTransition);

            Assert.Greater(mid.OpenProgress, start.OpenProgress);
            Assert.Greater(end.OpenProgress, mid.OpenProgress);
            Assert.Greater(end.EntryBloomAlpha, 0.75f);
            Assert.AreEqual(1f, end.YunaEntryBlend, 0.001f);
        }

        [Test]
        public void Platform37ExitDoorSpec_HasValidWoodenLedgeGeometryAndAsset()
        {
            IllustratedPlatformSpec[] specs = DarkRoomFullStageCatalog.BuildSpecsUpTo(37);
            IllustratedPlatformSpec doorSpec = specs[specs.Length - 1];

            Assert.AreEqual(TrueExitDoorTimeline.PlatformIndex, doorSpec.index);
            Assert.Greater(doorSpec.SupportWidth, 4.5f, "Soleira da porta de saida deve oferecer pouso seguro.");
            Assert.Greater(doorSpec.PixelsPerMetre, 100f);
            Assert.Greater(doorSpec.targetX, -5f);

            string texturePath = DarkRoomFullStageCatalog.GetTextureAssetPath(37);
            Assert.IsTrue(File.Exists(texturePath), $"Textura da porta real ausente: {texturePath}");
        }
    }
}
