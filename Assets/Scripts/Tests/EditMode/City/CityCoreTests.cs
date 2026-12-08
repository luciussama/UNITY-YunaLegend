using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.City.Core;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Tests
{
    [TestFixture]
    public sealed class CityCoreTests
    {
        [Test]
        public void MazeCatalog_IncludesAllTenUserBuildingKinds_AndGoldenPathIsCollisionFree()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            var kinds = new HashSet<CityBuildingKind>();
            for (int i = 0; i < catalog.Buildings.Count; i++)
            {
                kinds.Add(catalog.Buildings[i].Kind);
                Assert.IsFalse(string.IsNullOrWhiteSpace(catalog.Buildings[i].ResourceSlug));
            }

            foreach (CityBuildingKind kind in Enum.GetValues(typeof(CityBuildingKind)))
            {
                Assert.IsTrue(kinds.Contains(kind), "Missing building kind in default maze: " + kind);
            }

            for (int w = 0; w < catalog.GoldenPath.Count; w++)
            {
                CityWaypoint wp = catalog.GoldenPath[w];
                for (int b = 0; b < catalog.Buildings.Count; b++)
                {
                    CityBuildingPlacement building = catalog.Buildings[b];
                    bool inside =
                        Math.Abs(wp.X - building.CenterX) < (building.HalfWidth + CityRun.PlayerRadius) &&
                        Math.Abs(wp.Z - building.CenterZ) < (building.HalfDepth + CityRun.PlayerRadius);
                    Assert.IsFalse(inside, $"Waypoint {w} ({wp.X},{wp.Z}) overlaps building {building.Id}");
                }
            }
        }

        [Test]
        public void Earmuffs_FollowTimedSevenSecondPulseAndThreeSecondRecharge()
        {
            var run = new CityRun();
            SkipOpening(run);

            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);

            // Activate "Fome de ouvido"
            run.Step(new CityInputFrame(0f, 0f, triggerEarmuffs: true, advanceDialogue: false), 0.1f);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState);
            Assert.AreEqual(1, run.EarmuffActivationsCount);

            // Advance 2 seconds: audio muffled, luminous path visible, wave expanded
            StepSeconds(run, 2.0f);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState);
            Assert.Greater(run.AudioMuffleFactor, 0.9f);
            Assert.Greater(run.PathVisibility, 0.9f);
            Assert.Greater(run.SilenceWaveRadius, 10f);

            // Advance remaining 5.1s -> transitions to Recharging
            StepSeconds(run, 5.1f);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);

            // Advance 3.1s -> back to Ready
            StepSeconds(run, 3.1f);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
        }

        [Test]
        public void SensoryOverload_TriggersGentleNonPunitivePause_AndRecovers()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Move Yuna right next to pedestrian 01 and wait without earmuffs
            CityPedestrianState ped = run.Pedestrians[0];
            for (int i = 0; i < 160 && run.Phase == CityPhase.Exploring; i++)
            {
                float dx = ped.X - run.PlayerX;
                float dz = ped.Z - run.PlayerZ;
                run.Step(new CityInputFrame(dx, dz, false, false), 0.05f);
            }

            Assert.AreEqual(CityPhase.OverwhelmedPause, run.Phase, "Prolonged noise exposure should trigger OverwhelmedPause");
            Assert.AreEqual(1, run.OverwhelmedCount);

            // Recovers gently on its own after ~1.6s
            StepSeconds(run, CityRun.OverwhelmedPauseDuration + 0.2f);
            Assert.AreEqual(CityPhase.Exploring, run.Phase);
            Assert.Less(run.Overload, 0.6f);
        }

        [Test]
        public void DiabloCameraOcclusion_DetectsBuildingBetweenCameraAndPlayer()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            CityBuildingPlacement tallBuilding = catalog.Buildings[7]; // b08_building_mid_s (1.5, 17.8)

            // Place player directly behind the building relative to camera (north-east of building)
            float behindX = tallBuilding.CenterX + 1.4f;
            float behindZ = tallBuilding.CenterZ + 2.4f;
            CityCameraPose behindPose = CityCameraFraming.Evaluate(behindX, behindZ, 16f / 9f, false, 0f);
            Assert.IsTrue(
                CityCameraFraming.IsBuildingOccludingPlayer(tallBuilding, behindX, behindZ, behindPose),
                "Building between Diablo camera and Yuna must be flagged for occlusion fade");

            // Place player clearly in front of the building (south-west)
            float frontX = tallBuilding.CenterX - 3.5f;
            float frontZ = tallBuilding.CenterZ - 4.5f;
            CityCameraPose frontPose = CityCameraFraming.Evaluate(frontX, frontZ, 16f / 9f, false, 0f);
            Assert.IsFalse(
                CityCameraFraming.IsBuildingOccludingPlayer(tallBuilding, frontX, frontZ, frontPose),
                "Building behind Yuna relative to camera must not fade");
        }

        [Test]
        public void DialogueLines_RespectCanonicalDialogueVoicePolicy_NeverNarratorLabel()
        {
            var opening = new CityOpening();
            while (!opening.IsComplete)
            {
                CityDialogueLine line = opening.CurrentLine;
                string label = DialogueVoicePolicy.GetDisplayName(line.Voice, line.ChapterHeader);
                Assert.IsFalse(
                    string.Equals(label, "NARRADOR", StringComparison.OrdinalIgnoreCase),
                    "Narrator label is forbidden");
                Assert.IsFalse(string.IsNullOrWhiteSpace(line.Text));
                opening.Advance();
            }

            var ending = new CityEndingCinematic();
            ending.Begin();
            for (int i = 0; i < 12 && !ending.IsComplete; i++)
            {
                if (ending.HasVisibleDialogue)
                {
                    CityDialogueLine line = ending.CurrentLine;
                    string label = DialogueVoicePolicy.GetDisplayName(line.Voice, line.ChapterHeader);
                    Assert.IsFalse(string.Equals(label, "NARRADOR", StringComparison.OrdinalIgnoreCase));
                }

                ending.Step(0.5f, advanceRequested: true);
            }

            Assert.IsTrue(ending.IsComplete);
            Assert.IsTrue(ending.EarmuffsLowered);
        }

        [Test]
        public void SidewalksAndStreetProps_CoverGoldenPath_AndPropsStayClearOfCenterline()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            Assert.GreaterOrEqual(catalog.Sidewalks.Count, catalog.GoldenPath.Count - 1);

            for (int w = 0; w < catalog.GoldenPath.Count; w++)
            {
                CityWaypoint wp = catalog.GoldenPath[w];
                Assert.IsTrue(
                    catalog.IsOnSidewalkOrPlaza(wp.X, wp.Z),
                    $"Waypoint {w} ({wp.X},{wp.Z}) must sit on a raised sidewalk or the Town Hall plaza");
            }

            var propKinds = new HashSet<CityStreetPropKind>();
            for (int p = 0; p < catalog.StreetProps.Count; p++)
            {
                CityStreetPropPlacement prop = catalog.StreetProps[p];
                propKinds.Add(prop.Kind);
                for (int w = 0; w < catalog.GoldenPath.Count; w++)
                {
                    CityWaypoint wp = catalog.GoldenPath[w];
                    float dx = prop.X - wp.X;
                    float dz = prop.Z - wp.Z;
                    Assert.Greater(
                        dx * dx + dz * dz,
                        1.2f * 1.2f,
                        $"Street prop {prop.Id} is too close to GoldenPath waypoint {w}");
                }
            }

            foreach (CityStreetPropKind kind in Enum.GetValues(typeof(CityStreetPropKind)))
            {
                Assert.IsTrue(propKinds.Contains(kind), "Missing street prop kind: " + kind);
            }
        }

        [Test]
        public void NoiseBarriers_BlockPassageWithoutEarmuffs_AndOpenWhenEarmuffsActive()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk north to the first corner (-9.0, 6.5) and try to go east through barrier_01_alley (-5.2, 6.5) WITHOUT earmuffs
            for (int i = 0; i < 45; i++)
            {
                run.Step(new CityInputFrame(0f, 1f, false, false), 0.05f);
            }

            // Now try pushing east straight into barrier_01_alley without earmuffs
            for (int i = 0; i < 60; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), 0.05f);
            }

            CityNoiseBarrier firstBarrier = run.Catalog.NoiseBarriers[0];
            Assert.Less(
                run.PlayerX,
                firstBarrier.CenterX - firstBarrier.HalfWidth + 0.05f,
                "Noise barrier must physically block Yuna when she is NOT wearing Fome de ouvido");
            Assert.AreEqual(0f, run.PathVisibility, 0.01f, "Luminous path must stay hidden without earmuffs");

            // Now activate "Fome de ouvido" and walk straight through the opened passage!
            run.Step(new CityInputFrame(1f, 0f, triggerEarmuffs: true, false), 0.05f);
            for (int i = 0; i < 50; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), 0.05f);
            }

            Assert.Greater(
                run.PlayerX,
                firstBarrier.CenterX + firstBarrier.HalfWidth,
                "Activating Fome de ouvido must open the noise barrier so Yuna passes cleanly through");
            Assert.Greater(run.BarrierOpenFactor, 0.9f);
        }

        [Test]
        public void CityQaPilot_CompletesFullNocturnalMazeToPrefeitura()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();

            const float dt = 0.05f;
            int maxSteps = 900; // 45s simulated max
            for (int step = 0; step < maxSteps && run.Phase != CityPhase.Complete; step++)
            {
                CityInputFrame input = pilot.Decide(run, dt);
                run.Step(input, dt);
            }

            Assert.AreEqual(CityPhase.Complete, run.Phase, "QA pilot must deterministically complete City_Gameplay");
            Assert.AreEqual(CityDistrict.TownHallPlaza, run.CurrentDistrict);
            Assert.GreaterOrEqual(run.EarmuffActivationsCount, 1, "QA pilot must use Fome de ouvido at least once");
            Assert.IsTrue(run.Ending.IsComplete);
        }

        private static void SkipOpening(CityRun run)
        {
            for (int i = 0; i < 6 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, advanceDialogue: true), 0.05f);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);
        }

        private static void StepSeconds(CityRun run, float totalSeconds)
        {
            const float dt = 0.05f;
            int steps = (int)Math.Ceiling(totalSeconds / dt);
            for (int i = 0; i < steps; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), dt);
            }
        }
    }
}
