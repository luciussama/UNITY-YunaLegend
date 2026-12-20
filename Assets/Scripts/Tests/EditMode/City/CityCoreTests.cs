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
        public void Earmuffs_FollowNormalPulseAndRechargeDurations()
        {
            var run = new CityRun();
            SkipOpening(run);

            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
            Assert.AreEqual(1.8f, run.ActiveDurationSeconds, 0.0001f);
            Assert.AreEqual(3.0f, run.ExpiryRechargeSeconds, 0.0001f);

            // Activate "Fome de ouvido"
            run.Step(new CityInputFrame(0f, 0f, triggerEarmuffs: true, advanceDialogue: false), 0.1f);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState);
            Assert.AreEqual(1, run.EarmuffActivationsCount);

            // Advance 1.0 second: audio muffled, luminous path visible, wave expanded
            StepSeconds(run, 1.0f);
            Assert.AreEqual(CityEarmuffState.Active, run.EarmuffState);
            Assert.Greater(run.AudioMuffleFactor, 0.9f);
            Assert.Greater(run.PathVisibility, 0.9f);
            Assert.Greater(run.SilenceWaveRadius, 10f);

            // Advance 0.9s (past the 1.8s Normal window) -> transitions to Recharging
            StepSeconds(run, 0.9f);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.That(run.EarmuffTimer, Is.InRange(2.8f, 3.0f));

            // Advance 3.1s -> back to Ready
            StepSeconds(run, 3.1f);
            Assert.AreEqual(CityEarmuffState.Ready, run.EarmuffState);
        }

        [Test]
        public void SensoryOverload_TriggersGentleNonPunitivePause_AndRecovers()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Keep a noisy pedestrian right beside Yuna without earmuffs to verify prolonged sensory overload
            CityPedestrianState ped = run.Pedestrians[0];
            for (int i = 0; i < 160 && run.Phase == CityPhase.Exploring; i++)
            {
                ped.X = run.PlayerX + 0.9f;
                ped.Z = run.PlayerZ;
                run.Step(new CityInputFrame(0f, 0f, false, false), 0.05f);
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
            while (opening.HasVisibleDialogue)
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

            CityStreetBlocker decoy = null;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.Catalog.StreetBlockers[i].Id == "blk_decoy_01_crates")
                {
                    decoy = run.Catalog.StreetBlockers[i];
                    break;
                }
            }
            Assert.IsNotNull(decoy);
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
                catRoom.Step(0f, false, advanceDialogue: true, 0.25f);
            }
            Assert.IsFalse(catRoom.InIntro);

            // Verify jump lifts Yuna above grounded wooden floor
            catRoom.Step(1f, jumpPressed: true, advanceDialogue: false, 0.05f);
            Assert.Greater(catRoom.YunaY, catRoom.FloorY);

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
                CityRun.PlayerRadius + 0.16f,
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
        public void YunaSkeletonSolver_OrganicLateralTurns_HeadCoherence_AndRhythmicBreathing()
        {
            // 1) Organic lateral turns: head anticipates turn, hips shift laterally, legs & feet pivot into turn
            CityYunaSkeletonPose turnRight = CityYunaSkeletonSolver.Evaluate(
                walkCycle: (float)Math.PI, // left leg in swing lift (-cos = +1)
                speedNormalized: 0.9f,
                elapsedSeconds: 1.0f,
                isOverwhelmed: false,
                turnRateDegreesPerSec: 120f,
                turnHeadingDeltaDegrees: 45f);

            CityYunaSkeletonPose turnLeft = CityYunaSkeletonSolver.Evaluate(
                walkCycle: (float)Math.PI,
                speedNormalized: 0.9f,
                elapsedSeconds: 1.0f,
                isOverwhelmed: false,
                turnRateDegreesPerSec: -120f,
                turnHeadingDeltaDegrees: -45f);

            float worldHeadYawRight = turnRight.HipsYaw + turnRight.ChestYaw + turnRight.HeadYaw;
            float worldHeadYawLeft = turnLeft.HipsYaw + turnLeft.ChestYaw + turnLeft.HeadYaw;
            Assert.Greater(worldHeadYawRight, 12f, "Head must turn FIRST toward a right turn");
            Assert.Less(worldHeadYawLeft, -12f, "Head must turn FIRST toward a left turn");
            Assert.Greater(turnRight.ChestYaw, turnLeft.ChestYaw, "Chest must rotate organically into the turn");
            Assert.Greater(turnRight.HipsShiftX, turnLeft.HipsShiftX, "Hips must shift laterally into the turn");
            Assert.Greater(turnRight.UpperLegLeftYaw, 6f, "Swinging leg must pivot toward right turn");
            Assert.Less(turnLeft.UpperLegLeftYaw, -6f, "Swinging leg must pivot toward left turn");
            Assert.Greater(turnRight.AnkleLeftYaw, 4f, "Swinging foot must toe-out toward right turn");
            Assert.Less(turnLeft.AnkleLeftYaw, -4f, "Swinging foot must toe-out toward left turn");

            // 2) Straight walking: head looks dead-straight ahead (zero stiff-neck drift/tilt) with subtle vertical nod
            CityYunaSkeletonPose stepMid = CityYunaSkeletonSolver.Evaluate(0f, 1f, 0.5f, false, 0f, 0f);
            CityYunaSkeletonPose stepContact = CityYunaSkeletonSolver.Evaluate((float)(Math.PI * 0.5), 1f, 0.5f, false, 0f, 0f);
            CityYunaSkeletonPose stepOpposite = CityYunaSkeletonSolver.Evaluate((float)Math.PI, 1f, 0.5f, false, 0f, 0f);

            float straightWorldHeadYaw = stepContact.HipsYaw + stepContact.ChestYaw + stepContact.HeadYaw;
            float straightWorldHeadRollMid = stepMid.HipsRoll + stepMid.ChestRoll + stepMid.HeadRoll;
            float straightWorldHeadRollOpposite = stepOpposite.HipsRoll + stepOpposite.ChestRoll + stepOpposite.HeadRoll;
            Assert.Less(Math.Abs(straightWorldHeadYaw), 0.05f, "Head must look straight ahead when walking straight");
            Assert.Less(Math.Abs(straightWorldHeadRollMid), 0.05f, "Head must stay horizon-level in world space when walking straight");
            Assert.Less(Math.Abs(straightWorldHeadRollOpposite), 0.05f, "Head must remain horizon-level in world space when walking straight");
            Assert.Greater(Math.Abs(stepContact.HeadPitch - stepMid.HeadPitch), 2.0f, "Head pitch must nod coherently with walking cadence");

            // 3) Rhythmic chest breathing in both idle and walking
            CityYunaSkeletonPose idleInhale = CityYunaSkeletonSolver.Evaluate(0f, 0f, 0.68f, false, 0f, 0f);
            CityYunaSkeletonPose idleExhale = CityYunaSkeletonSolver.Evaluate(0f, 0f, 2.05f, false, 0f, 0f);
            Assert.Greater(idleInhale.ChestBreathScale, idleExhale.ChestBreathScale + 0.015f, "Chest must expand rhythmically on inhale");
            Assert.Greater(Math.Abs(idleInhale.ChestPitch - idleExhale.ChestPitch), 3.0f, "Chest pitch must rise and settle with breathing");
        }

        [Test]
        public void ObjectsAreDirectlyApproachable_NoVirtualWalls_OnlyPhysicalBlockersStopYuna()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk WEST from Casa da Yuna (-15.4, 12.6) toward the real physical vintage car blocker at (-19.75, 12.6)
            // With zero virtual corridor walls, Yuna walks RIGHT UP TO the car (center -19.75 + halfW 1.45 + radius 0.28 = -18.02)
            for (int i = 0; i < 80; i++)
            {
                run.Step(new CityInputFrame(-1f, 0f, false, false), 0.05f);
            }

            Assert.Less(run.PlayerX, -17.8f, "Yuna must be able to walk right up to the vintage car (no virtual wall far away)");
            Assert.Greater(run.PlayerX, -18.4f, "The physical vintage car at (-19.75, 12.6) must stop Yuna cleanly");
        }

        [Test]
        public void SidewalkCurbs_KeepYunaOnStreets_ExceptAllowedHouseDoorsPlazaAndTheater()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk SOUTH from Casa da Yuna street (-15.4, 12.6) toward sw_w1_humble curb (north edge z = 11.2)
            for (int i = 0; i < 40; i++)
            {
                run.Step(new CityInputFrame(0f, -1f, false, false), 0.05f);
            }

            Assert.GreaterOrEqual(run.PlayerZ, 11.2f + CityRun.PlayerRadius - 0.02f, "Yuna must stay on the street and not climb ordinary house sidewalks");
            Assert.IsTrue(run.Catalog.IsAllowedSidewalkStepUp(run.Catalog.Casa1X, run.Catalog.Casa1Z), "Casa 1 doorstep must allow stepping up");
            Assert.IsTrue(run.Catalog.IsAllowedSidewalkStepUp(run.Catalog.Casa2X, run.Catalog.Casa2Z), "Casa 2 doorstep must allow stepping up");
            Assert.IsTrue(run.Catalog.IsAllowedSidewalkStepUp(0f, 34.4f), "Grand Festival Plaza must allow stepping up");
            Assert.IsTrue(run.Catalog.IsAllowedSidewalkStepUp(run.Catalog.GoalX, run.Catalog.GoalZ), "PREFEITURA Teatro plaza must allow stepping up");
            Assert.IsFalse(run.Catalog.IsAllowedSidewalkStepUp(-15.4f, 10.0f), "Ordinary house block sidewalks must NOT allow stepping up");
        }

        [Test]
        public void HouseDoors_RequireExplicitAbrirAction_AndLockPreviousRouteAfterExiting()
        {
            var run = new CityRun();
            SkipOpening(run);

            // During Act 1 (GoingToCasa1), Act 2 blocker (blk_route_03_crowd) stays solid even when earmuffs are active
            CityStreetBlocker act2Blocker = null;
            CityStreetBlocker act1Blocker = null;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.Catalog.StreetBlockers[i].Id == "blk_route_03_crowd") act2Blocker = run.Catalog.StreetBlockers[i];
                if (run.Catalog.StreetBlockers[i].Id == "blk_route_01_car") act1Blocker = run.Catalog.StreetBlockers[i];
            }

            Assert.IsNotNull(act1Blocker);
            Assert.IsNotNull(act2Blocker);
            Assert.IsTrue(act1Blocker.IsOpenFor(CityStoryStage.GoingToCasa1, isEarmuffActive: true), "Act 1 blocker opens in Act 1");
            Assert.IsFalse(act2Blocker.IsOpenFor(CityStoryStage.GoingToCasa1, isEarmuffActive: true), "Act 2 route stays sealed during Act 1");
            Assert.IsFalse(act1Blocker.IsOpenFor(CityStoryStage.GoingToCasa2, isEarmuffActive: true), "Act 1 route seals behind Yuna in Act 2");
            Assert.IsTrue(act2Blocker.IsOpenFor(CityStoryStage.GoingToCasa2, isEarmuffActive: true), "Act 2 route opens after exiting Casa 1");

            // Walking up to Casa 1 door enables CanOpenDoor WITHOUT auto-entering
            var pilot = new CityQaPilot();
            bool sawCanOpenDoor = false;
            for (int step = 0; step < 1200 && !sawCanOpenDoor; step++)
            {
                CityInputFrame input = pilot.Decide(run, 0.05f);
                if (run.CanOpenDoor)
                {
                    sawCanOpenDoor = true;
                    // Standing near door without openDoor must keep Phase == Exploring
                    run.Step(new CityInputFrame(0f, 0f, false, false, openDoor: false), 0.05f);
                    Assert.AreEqual(CityPhase.Exploring, run.Phase, "Casa 1 must NOT auto-enter without Abrir action");
                    Assert.IsTrue(run.CanOpenDoor);

                    // Explicit Abrir action enters Casa 1!
                    run.Step(new CityInputFrame(0f, 0f, false, false, openDoor: true), 0.05f);
                    Assert.AreEqual(CityPhase.CatRoomMiniStage, run.Phase, "Explicit Abrir action must enter Casa 1");
                    break;
                }

                run.Step(input, 0.05f);
            }

            Assert.IsTrue(sawCanOpenDoor, "Yuna must reach Casa 1 door and see the Abrir prompt");
        }

        [Test]
        public void CityQaPilot_CompletesFullNocturnalMazeToPrefeitura()
        {
            var run = new CityRun();
            var pilot = new CityQaPilot();

            const float dt = 0.05f;
            int maxSteps = 4500; // 225s simulated max for all 4 acts + 5 Grand Plaza bottlenecks with 2s earmuffs!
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

        [Test]
        public void Pedestrians_NeverPenetrateSolidObjects_AndFaceVelocityDirection_Over30Seconds()
        {
            var run = new CityRun();
            SkipOpening(run);

            int count = run.Pedestrians.Count;
            Assert.Greater(count, 0, "City catalog must contain patrolling pedestrians");

            float[] prevX = new float[count];
            float[] prevZ = new float[count];
            for (int i = 0; i < count; i++)
            {
                CityPedestrianState p = run.Pedestrians[i];
                Assert.IsFalse(
                    run.IsPenetratingSolidObstacle(p.X, p.Z, CityRun.PedestrianRadius),
                    $"Pedestrian {p.Id} spawned inside a solid obstacle at ({p.X:F2}, {p.Z:F2})");
                prevX[i] = p.X;
                prevZ[i] = p.Z;
            }

            int forwardSamples = 0;
            const float dt = 0.05f;
            for (int step = 0; step < 600; step++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), dt);

                for (int i = 0; i < count; i++)
                {
                    CityPedestrianState p = run.Pedestrians[i];
                    Assert.IsFalse(
                        run.IsPenetratingSolidObstacle(p.X, p.Z, CityRun.PedestrianRadius),
                        $"Step {step}: Pedestrian {p.Id} penetrated a solid obstacle at ({p.X:F2}, {p.Z:F2})");

                    float dx = p.X - prevX[i];
                    float dz = p.Z - prevZ[i];
                    float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (dist > 0.01f && p.TurnPauseTimer <= 0f)
                    {
                        float dot = (dx / dist) * p.FacingX + (dz / dist) * p.FacingZ;
                        Assert.Greater(
                            dot,
                            0.9f,
                            $"Step {step}: Pedestrian {p.Id} must face velocity direction (dot={dot:F3})");
                        forwardSamples++;
                    }

                    prevX[i] = p.X;
                    prevZ[i] = p.Z;
                }
            }

            Assert.Greater(forwardSamples, 200, "Pedestrians must actively patrol forward across the 30s simulation");
        }

        [Test]
        public void Pedestrians_RoamStreetsFreelyWithoutGettingStuck_AndPassOpenedEarmuffBlockers()
        {
            var run = new CityRun();
            SkipOpening(run);

            int count = run.Pedestrians.Count;
            float[] totalDist = new float[count];
            float[] prevX = new float[count];
            float[] prevZ = new float[count];
            for (int i = 0; i < count; i++)
            {
                prevX[i] = run.Pedestrians[i].X;
                prevZ[i] = run.Pedestrians[i].Z;
            }

            // 1) Over 45 seconds of autonomous roaming, NO pedestrian may get trapped in place
            const float dt = 0.05f;
            for (int step = 0; step < 900; step++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, false), dt);
                for (int i = 0; i < count; i++)
                {
                    CityPedestrianState p = run.Pedestrians[i];
                    float dx = p.X - prevX[i];
                    float dz = p.Z - prevZ[i];
                    totalDist[i] += (float)Math.Sqrt(dx * dx + dz * dz);
                    prevX[i] = p.X;
                    prevZ[i] = p.Z;
                }
            }

            for (int i = 0; i < count; i++)
            {
                Assert.Greater(
                    totalDist[i],
                    20f,
                    $"Pedestrian {run.Pedestrians[i].Id} must roam freely without getting stuck (traveled {totalDist[i]:F1}m)");
            }

            // 2) True-route street blockers block pedestrians when earmuffs are OFF, and STOP blocking them when Yuna wears "Fome de ouvido"
            CityStreetBlocker earmuffBlocker = null;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.CanOpenBlocker(i))
                {
                    earmuffBlocker = run.Catalog.StreetBlockers[i];
                    break;
                }
            }

            Assert.IsNotNull(earmuffBlocker, "City catalog must contain at least one ClearsWithEarmuffs street blocker");
            Assert.IsFalse(run.IsEarmuffActive);
            Assert.IsTrue(
                run.IsPenetratingSolidObstacle(earmuffBlocker.CenterX, earmuffBlocker.CenterZ, CityRun.PedestrianRadius),
                "Blocker must block pedestrians while Fome de ouvido is OFF");

            // Activate Fome de ouvido and advance 0.15s so BarrierOpenFactor exceeds 0.35f (synchronized with visual slide)
            run.Step(new CityInputFrame(0f, 0f, triggerEarmuffs: true, advanceDialogue: false), dt);
            StepSeconds(run, 0.15f);
            Assert.IsTrue(run.IsEarmuffActive);
            Assert.Greater(run.BarrierOpenFactor, 0.35f);
            Assert.IsFalse(
                run.IsPenetratingSolidObstacle(earmuffBlocker.CenterX, earmuffBlocker.CenterZ, CityRun.PedestrianRadius),
                "Blocker must stop blocking pedestrians when Yuna wears Fome de ouvido");
        }

        [Test]
        public void EssentialRouteBlockers_StartClosed_AndFullRouteRemainsPlayable()
        {
            var run = new CityRun();
            SkipOpening(run);

            int act1HuddleIndex = -1;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.Catalog.StreetBlockers[i].Id == "blk_act1_detour_huddle")
                {
                    act1HuddleIndex = i;
                    break;
                }
            }

            Assert.GreaterOrEqual(act1HuddleIndex, 0, "Expected dynamic Act 1 detour pedestrian huddle");
            Assert.AreEqual(1f, run.GetBlockerArrivalFactor(act1HuddleIndex), 0.001f, "Essential road closure must exist before any progress trigger");
            Assert.IsTrue(run.IsBlockerPhysicallyBlocking(act1HuddleIndex), "Essential road closure must already block shortcuts at the start");

            // Pilot advances through the full 4-act + Grand Festival Plaza serpentine labyrinth
            var pilot = new CityQaPilot();
            bool sawDynamicArrival = false;
            for (int step = 0; step < 3600 && run.Phase != CityPhase.Complete; step++)
            {
                CityInputFrame frame = pilot.Decide(run, 0.05f);
                run.Step(frame, 0.05f);
                if (run.GetBlockerArrivalFactor(act1HuddleIndex) >= 0.99f)
                {
                    sawDynamicArrival = true;
                }
            }

            Assert.IsTrue(sawDynamicArrival, "Dynamic Act 1 detour huddle must arrive cleanly as Yuna progresses");
            Assert.AreEqual(CityPhase.Complete, run.Phase, $"QA pilot must complete the full 4-act + Grand Plaza serpentine (stuck at progress {run.LabyrinthProgress}, stage {run.StoryStage}, pos ({run.PlayerX:F1}, {run.PlayerZ:F1}))");
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void GateAuditPilot_VerifiesClosedProps_AndCompletesWithoutFreezingWalking(int hz)
        {
            var run = new CityRun();
            var pilot = new CityQaPilot(auditGates: true);
            float dt = 1f / hz;
            for (int i = 0; i < 300 * hz && run.Phase != CityPhase.Complete; i++)
            {
                run.Step(pilot.Decide(run, dt), dt);
            }

            Assert.AreEqual(CityPhase.Complete, run.Phase,
                $"Stopped at waypoint {pilot.CurrentWaypointIndex}, blocker {run.LastMovementBlockerId}");
            Assert.IsEmpty(pilot.AuditFailure);
            Assert.AreEqual(6, pilot.VerifiedWrongRouteCount);
            Assert.Greater(run.PlayerZ, CityMazeCatalog.TheaterGateZ, "Ending must require actually passing the theater gate");
            Assert.GreaterOrEqual(pilot.VerifiedClosedGateCount, 5,
                "Pilot must attempt closed gates without earmuffs before activating them");
        }

        [Test]
        public void EssentialStreetPortals_ArePresentAndSolidBeforeAnyProgress()
        {
            var run = new CityRun();
            int portalCount = 0;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker gate = run.Catalog.StreetBlockers[i];
                if (!gate.Id.StartsWith("blk_portal_"))
                {
                    continue;
                }

                portalCount++;
                Assert.IsFalse(gate.IsDynamic, gate.Id);
                Assert.IsTrue(run.IsBlockerPhysicallyBlocking(i), gate.Id);
                bool spansX = gate.HalfWidth >= gate.HalfDepth;
                for (int offset = -1; offset <= 1; offset++)
                {
                    float dx = spansX ? offset * (gate.HalfWidth - 0.05f) : 0f;
                    float dz = spansX ? 0f : offset * (gate.HalfDepth - 0.05f);
                    Assert.IsTrue(run.IsPenetratingSolidObstacle(gate.CenterX + dx,
                        gate.CenterZ + dz, CityRun.PlayerRadius), gate.Id + " flank " + offset);
                }
            }

            Assert.AreEqual(11, portalCount, "Only the three approved redundant portals were removed.");
        }

        [Test]
        public void ExpiredEarmuffs_CloseUnoccupiedGatesImmediately_WithoutVisualTail()
        {
            var run = new CityRun();
            SkipOpening(run);
            int gateIndex = -1;
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (run.Catalog.StreetBlockers[i].Id == "blk_portal_home_east")
                {
                    gateIndex = i;
                }
            }

            Assert.GreaterOrEqual(gateIndex, 0);
            run.Step(new CityInputFrame(0f, 0f, true, false), 1f / 60f);
            StepSeconds(run, 0.2f);
            Assert.IsFalse(run.IsBlockerPhysicallyBlocking(gateIndex));
            StepSeconds(run, 1.9f);
            Assert.AreEqual(CityEarmuffState.Recharging, run.EarmuffState);
            Assert.IsTrue(run.IsBlockerPhysicallyBlocking(gateIndex));
            Assert.AreEqual(0f, run.GetBlockerOpenFactor(gateIndex));
        }

        [Test]
        public void VehiclesAndCarts_MoveStrictlyAlongWheelAxis_NeverSideways()
        {
            CityMazeCatalog catalog = CityMazeCatalog.CreateDefault();
            int checkedCount = 0;

            for (int i = 0; i < catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker sb = catalog.StreetBlockers[i];
                if (sb.Kind != CityBlockerKind.VintageCar && sb.Kind != CityBlockerKind.FlowerCart)
                {
                    continue;
                }

                checkedCount++;
                bool spanAlongX = sb.HalfWidth >= sb.HalfDepth;
                float axisX = spanAlongX ? 1f : 0f;
                float axisZ = spanAlongX ? 0f : 1f;

                float stageLen = (float)Math.Sqrt(sb.StagingOffsetX * sb.StagingOffsetX + sb.StagingOffsetZ * sb.StagingOffsetZ);
                if (stageLen > 1e-4f)
                {
                    float dot = Math.Abs((sb.StagingOffsetX / stageLen) * axisX + (sb.StagingOffsetZ / stageLen) * axisZ);
                    Assert.GreaterOrEqual(
                        dot,
                        0.99f,
                        $"Blocker '{sb.Id}' ({sb.Kind}) StagingOffset ({sb.StagingOffsetX:F2}, {sb.StagingOffsetZ:F2}) is sideways to wheel axis ({axisX}, {axisZ})! |dot|={dot:F3}");
                }

                float slideLen = (float)Math.Sqrt(sb.SlideOffsetX * sb.SlideOffsetX + sb.SlideOffsetZ * sb.SlideOffsetZ);
                if (slideLen > 1e-4f)
                {
                    float dot = Math.Abs((sb.SlideOffsetX / slideLen) * axisX + (sb.SlideOffsetZ / slideLen) * axisZ);
                    Assert.GreaterOrEqual(
                        dot,
                        0.99f,
                        $"Blocker '{sb.Id}' ({sb.Kind}) SlideOffset ({sb.SlideOffsetX:F2}, {sb.SlideOffsetZ:F2}) is sideways to wheel axis ({axisX}, {axisZ})! |dot|={dot:F3}");
                }
            }

            Assert.Greater(checkedCount, 0, "Street vehicles must still be checked after plaza props become theater queues");
        }

        [Test]
        public void CityOpening_ShowsChapter2Card_AfterInteriorWalkOut_BeforeStreet()
        {
            var run = new CityRun();
            Assert.AreEqual(CityPhase.Opening, run.Phase);
            Assert.IsFalse(run.Opening.IsShowingChapterCard);

            // Advance through all 5 interior dialogue beats
            for (int i = 0; i < run.Opening.LineCount; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, advanceDialogue: true), 0.25f);
            }

            Assert.IsTrue(run.Opening.IsWalkingOut, "After interior dialogue, Yuna walks toward the door");
            Assert.IsFalse(run.Opening.IsShowingChapterCard);

            // Let walk-out finish naturally (1.65s -> triggers "Capítulo 2" full-screen card!)
            StepSeconds(run, 1.80f);
            Assert.AreEqual(CityPhase.Opening, run.Phase);
            Assert.IsTrue(run.Opening.IsShowingChapterCard, "Chapter 2 title card must appear right after opening scene ends");
            Assert.AreEqual("Capítulo 2", run.Opening.ChapterTitle);

            // Step into the solid hold window of the Chapter 2 card
            StepSeconds(run, 0.80f);
            Assert.Greater(run.Opening.ChapterCardAlpha, 0.9f, "Chapter 2 card must hold clearly visible before fading into the street");

            // Let Chapter 2 card fade out naturally -> transitions cleanly into the 3D nocturnal street
            StepSeconds(run, 2.20f);
            Assert.AreEqual(CityPhase.Exploring, run.Phase, "After Chapter 2 card ends, gameplay must open in the street");
            Assert.AreEqual(0f, run.StreetRevealFade, 0.001f);
        }

        [Test]
        public void OpeningUsesSharedReadingClockAndAdvanceDoesNotSkipWalkOut()
        {
            var opening = new CityOpening();
            opening.Step(0.1f, true);
            Assert.That(opening.CurrentIndex, Is.Zero);
            opening.Step(0.11f, true);
            Assert.That(opening.CurrentIndex, Is.EqualTo(1));
            for (int beat = 0; beat < opening.LineCount && opening.HasVisibleDialogue; beat++)
            {
                opening.Step(DialogueCommandContract.ReadingSeconds(opening.CurrentLine.Text) + 0.01f, false);
            }
            Assert.That(opening.HasVisibleDialogue, Is.False);
            Assert.That(opening.IsWalkingOut, Is.True);
            Assert.That(opening.WalkOutProgress, Is.Zero);
            opening.Step(1f, true);
            Assert.That(opening.IsWalkingOut, Is.True);
            Assert.That(opening.IsShowingChapterCard, Is.False);
        }

        private static void SkipOpening(CityRun run)
        {
            for (int i = 0; i < 80 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, advanceDialogue: i % 2 == 0), 0.25f);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);
        }

        [Test]
        public void SkeletonSolver_KeepsHeadHorizonLevelAndPreventsStiffNeckTwist()
        {
            float[] turnRates = { -220f, -90f, 0f, 90f, 220f };
            float[] headingDeltas = { -180f, -90f, 0f, 90f, 180f };

            for (int r = 0; r < turnRates.Length; r++)
            {
                for (int h = 0; h < headingDeltas.Length; h++)
                {
                    for (int s = 0; s < 12; s++)
                    {
                        float cycle = s * 0.52f;
                        CityYunaSkeletonPose pose = CityYunaSkeletonSolver.Evaluate(
                            cycle,
                            speedNormalized: 1f,
                            elapsedSeconds: s * 0.25f,
                            isOverwhelmed: false,
                            turnRateDegreesPerSec: turnRates[r],
                            turnHeadingDeltaDegrees: headingDeltas[h]);

                        float netWorldHeadRoll = pose.HipsRoll + pose.ChestRoll + pose.HeadRoll;
                        Assert.AreEqual(0f, netWorldHeadRoll, 0.01f,
                            "Head roll must compensate hips+chest roll so Yuna never tilts into a stiff-neck posture.");
                        float netWorldHeadYaw = pose.HipsYaw + pose.ChestYaw + pose.HeadYaw;
                        Assert.LessOrEqual(Math.Abs(netWorldHeadYaw), 24.01f,
                            "Head world anticipation yaw must stay within natural +/-24 deg turn lead.");
                    }
                }
            }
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
