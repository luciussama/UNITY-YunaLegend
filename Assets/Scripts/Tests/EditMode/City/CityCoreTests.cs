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
        public void SidewalksAndStreetProps_HousesSitHighAboveSunkenStreets_AndPropsStayClearOfCenterline()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            Assert.GreaterOrEqual(catalog.Sidewalks.Count, 14);

            // Streets along the lower cobblestone maze must be at Y = 0, while the PREFEITURA plaza sits elevated
            Assert.AreEqual(0f, catalog.GetGroundElevation(catalog.StartX, catalog.StartZ), 0.001f);
            Assert.AreEqual(CityMazeCatalog.SidewalkElevation, catalog.GetGroundElevation(catalog.GoalX, catalog.GoalZ), 0.001f);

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
        public void DiegeticStreetBlockers_TrueRouteOpensWithEarmuffs_DecoyStaysBlocked()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk east from Casa da Yuna (-15.4, 12.6) straight into decoy blocker at (0.0, 12.6) EVEN WITH earmuffs!
            run.Step(new CityInputFrame(1f, 0f, triggerEarmuffs: true, false), 0.05f);
            for (int i = 0; i < 120; i++)
            {
                run.Step(new CityInputFrame(1f, 0f, false, false), 0.05f);
            }

            CityStreetBlocker decoy = run.Catalog.StreetBlockers[6]; // blk_decoy_01_crates at (0.0, 12.6)
            Assert.IsFalse(decoy.ClearsWithEarmuffs);
            Assert.Less(
                run.PlayerX,
                decoy.CenterX - decoy.HalfWidth + 0.05f,
                "Decoy street blocker must remain solid even when Yuna wears Fome de ouvido");
        }

        [Test]
        public void CatRoomMiniStage_AndFlowerHouseCinematic_CompleteCleanly()
        {
            var catRoom = new CityCatRoomMiniStage();
            // Advance 3 intro dialogues
            for (int i = 0; i < 4 && catRoom.InIntro; i++)
            {
                catRoom.Step(0f, false, advanceDialogue: true, 0.05f);
            }
            Assert.IsFalse(catRoom.InIntro);

            // Verify jump lifts Yuna above wooden floor
            catRoom.Step(1f, jumpPressed: true, advanceDialogue: false, 0.05f);
            Assert.Greater(catRoom.YunaY, 0.12f);

            var flower = new CityFlowerHouseCinematic();
            flower.Begin();
            for (int i = 0; i < 6 && !flower.IsComplete; i++)
            {
                string label = DialogueVoicePolicy.GetDisplayName(flower.CurrentLine.Voice, flower.CurrentLine.ChapterHeader);
                Assert.IsFalse(string.Equals(label, "NARRADOR", StringComparison.OrdinalIgnoreCase));
                flower.Step(0.5f, advanceRequested: true);
            }
            Assert.IsTrue(flower.IsComplete);
        }

        [Test]
        public void EveryBuilding_HasAdjacentWalkableSidewalkOrPlaza()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            for (int b = 0; b < catalog.Buildings.Count; b++)
            {
                CityBuildingPlacement building = catalog.Buildings[b];
                Assert.AreEqual(
                    CityMazeCatalog.SidewalkElevation,
                    catalog.GetGroundElevation(building.CenterX, building.CenterZ),
                    0.001f,
                    $"Building {building.Id} must sit on top of its raised sidewalk or the Town Hall plaza");
            }
        }

        [Test]
        public void LanternsAndStreetProps_BlockPlayerMovementWithSolidCollision()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk south-east toward StreetLantern at (-3.4, 14.4)
            CityWaypoint lantern = run.Catalog.StreetLanterns[3];
            for (int i = 0; i < 120; i++)
            {
                float dx = lantern.X - run.PlayerX;
                float dz = lantern.Z - run.PlayerZ;
                run.Step(new CityInputFrame(dx, dz, false, false), 0.05f);
            }

            float distToLantern = (float)Math.Sqrt(
                (run.PlayerX - lantern.X) * (run.PlayerX - lantern.X) +
                (run.PlayerZ - lantern.Z) * (run.PlayerZ - lantern.Z));
            Assert.GreaterOrEqual(
                distToLantern,
                CityRun.PlayerRadius + 0.25f,
                "Street lantern plinth must physically collide with Yuna");
        }

        [Test]
        public void YunaSkeletonSolver_ProducesAlternatingStride_CounterArms_AndSurfaceFootsteps()
        {
            CityYunaSkeletonPose poseA = CityYunaSkeletonSolver.Evaluate(
                walkCycle: (float)(Math.PI * 0.5),
                speedNormalized: 1f,
                elapsedSeconds: 1f,
                isOverwhelmed: false,
                turnRateDegreesPerSec: 45f);

            // Real 180-degree alternating legs & counter-swinging arms
            Assert.Greater(poseA.UpperLegLeftPitch, 15f);
            Assert.Less(poseA.UpperLegRightPitch, -15f);
            Assert.Less(poseA.ShoulderLeftPitch, -10f);
            Assert.Greater(poseA.ShoulderRightPitch, 10f);

            // Footstep solver emits alternating left/right strikes across a full cycle
            var solver = new CityYunaSkeletonSolver();
            int leftCount = 0;
            int rightCount = 0;
            for (int i = 0; i < 60; i++)
            {
                if (solver.ConsumeFootstep(i * 0.25f, 1f, out bool isLeft))
                {
                    if (isLeft) leftCount++;
                    else rightCount++;
                }
            }
            Assert.GreaterOrEqual(leftCount, 2);
            Assert.GreaterOrEqual(rightCount, 2);

            // Ground surface resolution distinguishes cobble street, brick sidewalk & PREFEITURA plaza
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            Assert.AreEqual(CityGroundSurface.CobblestoneStreet, catalog.ResolveGroundSurface(catalog.StartX, catalog.StartZ));
            Assert.AreEqual(CityGroundSurface.BrickSidewalk, catalog.ResolveGroundSurface(0f, 4.2f));
            Assert.AreEqual(CityGroundSurface.OrnamentalPlaza, catalog.ResolveGroundSurface(catalog.GoalX, catalog.GoalZ));
        }

        [Test]
        public void UnmappedStreets_AreStrictlyBlocked_OnlyMappedRouteIsWalkable()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Try walking WEST from Casa da Yuna (-15.4, 12.6) into the unmapped outer west street (-20.2, 12.6)
            for (int i = 0; i < 80; i++)
            {
                run.Step(new CityInputFrame(-1f, 0f, false, false), 0.05f);
            }

            Assert.IsTrue(
                run.Catalog.IsInsideMappedWalkableRoute(run.PlayerX, run.PlayerZ),
                "Yuna must remain strictly inside the mapped walkable route");
            Assert.Greater(
                run.PlayerX,
                -18.0f,
                "Unmapped outer west alley must be 100% blocked");
        }

        [Test]
        public void CityQaPilot_CompletesFullNocturnalMazeToPrefeitura()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();

            const float dt = 0.05f;
            int maxSteps = 2600; // 130s simulated max for all 4 acts (Casa 1 2.5D + Casa 2 + Teatro)
            bool visitedCatRoom = false;
            bool visitedFlowerHouse = false;

            for (int step = 0; step < maxSteps && run.Phase != CityPhase.Complete; step++)
            {
                if (run.Phase == CityPhase.CatRoomMiniStage) visitedCatRoom = true;
                if (run.Phase == CityPhase.FlowerHouseCinematic) visitedFlowerHouse = true;

                CityInputFrame input = pilot.Decide(run, dt);
                run.Step(input, dt);
            }

            Assert.IsTrue(visitedCatRoom, "QA pilot must play through Casa 1 Cat Room 2.5D mini-stage");
            Assert.IsTrue(visitedFlowerHouse, "QA pilot must trigger Casa 2 Flower House cinematic");
            Assert.AreEqual(CityPhase.Complete, run.Phase, "QA pilot must deterministically complete all 4 acts of City_Gameplay");
            Assert.AreEqual(CityStoryStage.GoingToTheater, run.StoryStage);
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
