using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundCreativeTests
    {
        [Test]
        public void EchoChargesEveryDifferentGroundedPlatformWithoutHiddenOrder()
        {
            var echo = new PlaygroundEchoPuzzle();
            echo.Tick(1160f, false);
            Assert.That(echo.Prefix, Is.Zero);
            echo.Tick(1160f, true);
            for (int i = 0; i < 240; i++) echo.Tick(1160f, true);
            Assert.That(echo.Prefix, Is.EqualTo(1));
            echo.Tick(1174f, true);
            Assert.That(echo.Prefix, Is.EqualTo(2));
            foreach (int note in new[] { 3, 1, 0, 2 })
            {
                echo.Tick(1140f, true);
                echo.Tick(PlaygroundCreativeCatalog.KeyStation(note), true);
            }
            Assert.That(echo.Solved, Is.True);
        }

        [Test]
        public void AllFourPlatformsLaunchOnceAndReleasingDirectionPreservesTheSpringFlight()
        {
            var run = new PlaygroundRun(8);
            int launches = 0;
            run.Cue += cue => { if (cue == "launch") launches++; };
            while (!run.EchoLeap && run.Time < 12f) run.Tick(1f, false);
            Assert.That(run.EchoLeap, Is.True);
            Assert.That(run.Creative.Echo.Prefix, Is.EqualTo(4));
            Assert.That(run.Grounded, Is.False);
            Assert.That(run.VerticalSpeed, Is.EqualTo(33f));
            float start = run.X;
            float apex = run.Y;
            while (run.EchoLeap && run.Time < 18f)
            {
                run.Tick(0f, false);
                apex = System.Math.Max(apex, run.Y);
            }
            Assert.That(run.X - start, Is.GreaterThan(85f));
            Assert.That(apex, Is.GreaterThan(PlaygroundEpilogue.MatHeight + 20f));
            Assert.That(run.Grounded, Is.True);
            Assert.That(run.EchoLeap, Is.False);
            Assert.That(launches, Is.EqualTo(1));
            for (int tick = 0; tick < 120; tick++) run.Tick(0f, false);
            Assert.That(run.Speed, Is.Zero);
            run.Retry();
            Assert.That(run.EchoLeap, Is.False);
        }

        [Test]
        public void LeapCameraIncludesBothFloorAndApexOnDesktopAndPortrait()
        {
            foreach (float aspect in new[] { 16f / 9f, 9f / 16f })
            foreach (float height in new[] { 2.2f, 12f, 24f })
            {
                float center = PlaygroundMobileCameraFraming.EchoLeapAnchorY(height);
                float size = PlaygroundMobileCameraFraming.EchoLeapHalfHeight(height, aspect);
                Assert.That(center - size, Is.LessThan(PlaygroundEpilogue.MatHeight));
                Assert.That(center + size, Is.GreaterThan(height + 2f));
            }
        }

        [Test]
        public void WeaveRequiresFourCompleteAlternationsAndCanPause()
        {
            var weave = new PlaygroundWeavePuzzle();
            weave.Tick(1464f, true);
            for (int i = 0; i < 120; i++) weave.Tick(1464f, true);
            Assert.That(weave.Turns, Is.Zero);
            weave.Tick(1484f, false);
            Assert.That(weave.Turns, Is.Zero);
            foreach (float x in new[] { 1484f, 1464f, 1484f, 1464f }) weave.Tick(x, true);
            Assert.That(weave.Open, Is.False);
            for (int i = 0; i < 120; i++) weave.Tick(1500f, true);
            Assert.That(weave.Open, Is.True);
        }

        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        public void InputOnlyPilotSolvesEachSectionAndRetriesRestorePreviousProgress(int checkpoint)
        {
            var run = new PlaygroundRun(checkpoint);
            float end = checkpoint == 8 ? PlaygroundCreativeCatalog.ParcelStart
                : checkpoint == 9 ? PlaygroundCreativeCatalog.WeaveStart : PlaygroundCreativeCatalog.End;
            for (int i = 0; i < 120 * 100 && run.X < end; i++)
                run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run));
            Assert.That(run.X, Is.GreaterThanOrEqualTo(end),
                "x=" + run.X + " echo=" + run.Creative.Echo.Prefix + " parcel=" + run.Creative.Parcel.X + " springs=" + run.Creative.FinalSprint.SpringLaunches);
            run.Retry();
            Assert.That(run.X, Is.EqualTo(end));
            if (checkpoint == 8) Assert.That(run.Creative.Echo.Solved, Is.True);
            if (checkpoint == 9) Assert.That(run.Creative.Parcel.Docked, Is.True);
            if (checkpoint == 10) Assert.That(run.Creative.Weave.Open, Is.True);
        }

        [Test]
        public void ParcelCanOvershootBePushedBackAndNeedsAQuietDock()
        {
            var parcel = new PlaygroundParcelPuzzle();
            for (int i = 0; i < 1800 && parcel.X < 1385.3f; i++)
                parcel.Move(parcel.X - 1.82f, parcel.X - 1.72f, 0f);
            Assert.That(parcel.X, Is.GreaterThan(1385.0f));
            Assert.That(parcel.Docked, Is.False);
            for (int i = 0; i < 300 && parcel.X > 1384.2f; i++)
                parcel.Move(parcel.X + 1.82f, parcel.X + 1.72f, 0f);
            Assert.That(parcel.Docked, Is.False);
            for (int i = 0; i < 35; i++) parcel.Move(parcel.X + 2.4f, parcel.X + 2.4f, 0f);
            Assert.That(parcel.Docked, Is.True);
            Assert.That(parcel.X, Is.EqualTo(PlaygroundCreativeCatalog.ParcelDock).Within(0.001f));
            float x = parcel.X;
            float stopped = parcel.Move(x - 1.82f, x + 0.1f, 0f);
            Assert.That(stopped, Is.LessThan(x));
            Assert.That(parcel.X, Is.EqualTo(x));
            Assert.That(parcel.Move(x - 2f, x + 2f, 1.7f), Is.EqualTo(x + 2f));
            Assert.That(parcel.SupportHeight(x, 3.8f), Is.EqualTo(3.8f).Within(0.001f));
            Assert.That(parcel.SupportHeight(x + 2f, 3.8f), Is.EqualTo(2.2f).Within(0.001f));
        }

        [Test]
        public void CreativeRouteRemainsManualAndPilotMeasuresItsAddedDuration()
        {
            var run = new PlaygroundRun(8);
            for (int i = 0; i < 120; i++) run.Tick(0f, false);
            Assert.That(run.X, Is.EqualTo(1131f));
            for (int i = 0; i < 120; i++) run.Tick(1f, false);
            for (int i = 0; i < 60; i++) run.Tick(0f, false);
            Assert.That(run.Speed, Is.Zero);
            float stopped = run.X;
            for (int i = 0; i < 60; i++) run.Tick(-1f, false);
            Assert.That(run.X, Is.LessThan(stopped));
            run = new PlaygroundRun(8);
            while (run.X < PlaygroundCreativeCatalog.End && run.Time < 150f)
                run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run));
            Assert.That(run.X, Is.GreaterThanOrEqualTo(PlaygroundCreativeCatalog.End));
            System.Console.WriteLine("CreativeRouteSeconds=" + run.Time.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
        }

        [Test]
        public void UnsolvedGatesCannotBeBypassedByJumping()
        {
            var progress = new PlaygroundCreativeProgress(8);
            Assert.That(progress.Move(1257f, 1262f, 5f), Is.LessThan(1258f));
            Assert.That(progress.Move(1257f, 1250f, 0f), Is.EqualTo(1250f));
        }

        [Test]
        public void ParcelPushDistanceIsShortAndHandsExtendForwardWhilePushing()
        {
            float distance = PlaygroundCreativeCatalog.ParcelDock - PlaygroundCreativeCatalog.ParcelOrigin;
            Assert.That(distance, Is.InRange(10f, 20f));

            var run = new PlaygroundRun(9);
            bool sawPushingPose = false;
            float maxFrontArm = 0f;
            float maxBackArm = 0f;
            for (int i = 0; i < 120 * 15 && !run.Creative.Parcel.Docked; i++)
            {
                run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run));
                if (run.Creative.Parcel.Pushing)
                {
                    var pose = PlaygroundPose.EvaluateTraversal(run, i * 0.04f);
                    sawPushingPose = true;
                    maxFrontArm = System.Math.Max(maxFrontArm, pose.FrontArmDeg);
                    maxBackArm = System.Math.Max(maxBackArm, pose.BackArmDeg);
                    Assert.That(pose.FrontArmDeg, Is.GreaterThan(85f));
                    Assert.That(pose.BackArmDeg, Is.GreaterThan(75f));
                    Assert.That(pose.TorsoLeanDeg, Is.LessThan(-14f));
                    Assert.That(pose.Expression, Is.EqualTo(YunaLegend.Picnic.Core.PicnicYunaExpression.Strain));
                }
            }
            Assert.That(sawPushingPose, Is.True);
            Assert.That(maxFrontArm, Is.GreaterThan(95f));
            Assert.That(maxBackArm, Is.GreaterThan(85f));
            Assert.That(run.Creative.Parcel.Docked, Is.True);
        }

        [Test]
        public void FinalStraightSprintHasGateRightNextToDockAndFlowsToSleepWithoutFailure()
        {
            Assert.That(PlaygroundCreativeCatalog.ParcelGate - PlaygroundCreativeCatalog.ParcelDock, Is.InRange(3.5f, 5.5f));
            // Ground jump (~3.07u) cannot clear the 3.22u fence, whereas jumping from the 1.60u blue block (~4.67u) clears it cleanly.
            var progress = new PlaygroundCreativeProgress(9);
            Assert.That(progress.Move(PlaygroundCreativeCatalog.ParcelGate - 1.2f, PlaygroundCreativeCatalog.ParcelGate + 0.5f, 3.07f),
                Is.LessThan(PlaygroundCreativeCatalog.ParcelGate));
            Assert.That(progress.Move(PlaygroundCreativeCatalog.ParcelGate - 1.2f, PlaygroundCreativeCatalog.ParcelGate + 0.5f, 4.2f),
                Is.GreaterThan(PlaygroundCreativeCatalog.ParcelGate));

            var run = new PlaygroundRun(10);
            float maxX = run.X;
            float maxSpeed = 0f;
            float maxFeetWeight = 0f;
            bool jumpedOverHurdle = false;
            for (int i = 0; i < 120 * 40 && run.NapTime <= 0f; i++)
            {
                run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run));
                Assert.That(run.Lost, Is.False);
                Assert.That(run.X, Is.GreaterThanOrEqualTo(maxX - 0.001f));
                maxX = run.X;
                if (run.X < PlaygroundCreativeCatalog.End)
                {
                    maxSpeed = System.Math.Max(maxSpeed, run.Speed);
                    maxFeetWeight = System.Math.Max(maxFeetWeight, PlaygroundSpeedFeet.Weight(run.Speed, run.Grounded, true, run.Lost));
                }
                if (run.X > PlaygroundCreativeCatalog.FinalHurdleStations[0] - 1f &&
                    run.X < PlaygroundCreativeCatalog.FinalHurdleStations[2] + 1f && !run.Grounded)
                    jumpedOverHurdle = true;
            }
            Assert.That(maxSpeed, Is.GreaterThanOrEqualTo(33f));
            Assert.That(maxFeetWeight, Is.GreaterThanOrEqualTo(0.95f));
            Assert.That(run.Creative.FinalSprint.SpringLaunches, Is.GreaterThanOrEqualTo(1));
            Assert.That(jumpedOverHurdle, Is.True);
            Assert.That(run.NapTime, Is.GreaterThan(0f));

            // Even holding pure right without ever pressing jump must finish gently without losing.
            var passive = new PlaygroundRun(10);
            float runoutStartSpeed = 0f;
            float runoutEndSpeed = float.MaxValue;
            for (int i = 0; i < 120 * 40 && passive.NapTime <= 0f; i++)
            {
                passive.Tick(1f, false);
                Assert.That(passive.Lost, Is.False);
                if (passive.X >= PlaygroundEpilogue.RunoutStart && passive.X <= PlaygroundEpilogue.RunoutStart + 3f)
                    runoutStartSpeed = System.Math.Max(runoutStartSpeed, passive.Speed);
                if (passive.X >= PlaygroundEpilogue.Rest - 4f && passive.X < PlaygroundEpilogue.Rest)
                    runoutEndSpeed = System.Math.Min(runoutEndSpeed, passive.Speed);
            }
            Assert.That(runoutStartSpeed, Is.GreaterThanOrEqualTo(22f));
            Assert.That(runoutEndSpeed, Is.LessThanOrEqualTo(6.5f));
            Assert.That(passive.NapTime, Is.GreaterThan(0f));
        }

        [Test]
        public void NapCinematicClosesCameraAndSnugglesNandaNextToSleepingYuna()
        {
            var drowsy = PlaygroundNapCinematic.Evaluate(0.4f);
            var settling = PlaygroundNapCinematic.Evaluate(2.0f);
            var snuggling = PlaygroundNapCinematic.Evaluate(3.6f);
            var close = PlaygroundNapCinematic.Evaluate(5.8f);

            Assert.That(drowsy.Phase, Is.EqualTo(PlaygroundNapPhase.Drowsy));
            Assert.That(drowsy.YunaAsleep, Is.False);
            Assert.That(settling.Phase, Is.EqualTo(PlaygroundNapPhase.Settling));
            Assert.That(settling.YunaAsleep, Is.True);
            Assert.That(snuggling.Phase, Is.EqualTo(PlaygroundNapPhase.Snuggling));
            Assert.That(close.Phase, Is.EqualTo(PlaygroundNapPhase.PeacefulClose));

            // Nanda descends from hovering above-left to snuggle closely beside Yuna's cheek and rests her wings.
            Assert.That(close.NandaOffsetY, Is.LessThan(drowsy.NandaOffsetY - 0.50f));
            Assert.That(close.NandaOffsetX, Is.InRange(0.45f, 0.75f));
            Assert.That(close.NandaWingRate, Is.Zero);
            Assert.That(close.NandaGlowAlpha, Is.GreaterThan(0.25f));
            Assert.That(close.CameraSize, Is.LessThan(1.5f));
            Assert.That(close.CameraSize, Is.LessThan(drowsy.CameraSize));
        }
    }
}
