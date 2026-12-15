using System;
using System.Collections.Generic;
using NUnit.Framework;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Dialogue.Core;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundRunTests
    {
        [Test]
        public void OpeningSupportsFullAndCampaignTimingsAndReadingWindow()
        {
            var full = new PlaygroundOpening(false);
            full.Step(0.1f, true);
            Assert.That(full.Index, Is.Zero);
            full.Step(DialogueCommandContract.MinimumAdvanceSeconds, false);
            full.Step(0f, true);
            Assert.That(full.Index, Is.EqualTo(1));
            Assert.That(full.Elapsed, Is.Zero);

            full = new PlaygroundOpening(false);
            full.Step(PlaygroundOpening.FullDurationSeconds - 0.01f, false);
            Assert.That(full.Finished, Is.False);
            full.Step(0.02f, false);
            Assert.That(full.Finished, Is.True);

            var campaign = new PlaygroundOpening(true);
            Assert.That(campaign.Index, Is.EqualTo(3));
            campaign.Step(PlaygroundOpening.CampaignDurationSeconds - 0.01f, false);
            Assert.That(campaign.Finished, Is.False);
            campaign.Step(0.02f, false);
            Assert.That(campaign.Finished, Is.True);
        }

        [Test]
        public void FreshRunAndRetriesWaitForDirection()
        {
            for (int checkpoint = 0; checkpoint <= 7; checkpoint++)
            {
                var run = new PlaygroundRun(checkpoint);
                float start = run.X;
                for (int step = 0; step < 240; step++) run.Tick(0f, false);
                Assert.That(run.X, Is.EqualTo(start), "checkpoint " + checkpoint);
                Assert.That(run.Speed, Is.Zero);
                for (int step = 0; step < 16; step++) run.Tick(1f, false);
                Assert.That(run.X, Is.GreaterThan(start));
                run.Retry();
                Assert.That(run.Speed, Is.Zero);
            }
        }

        [Test]
        public void FirstOpeningCannonPunishesRunningStraightButCanBeJumped()
        {
            foreach (bool jump in new[] { false, true })
            {
                var run = new PlaygroundRun();
                while (run.X < 54f && run.Hits == 0 && run.Time < 4f)
                    run.Tick(1f, jump && PlaygroundQaPilot.Jump(run));
                Assert.That(run.Hits, Is.EqualTo(jump ? 0 : 1));
                if (jump) Assert.That(run.X, Is.GreaterThanOrEqualTo(54f));
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PilotVisitsAllSectionsAndCheckpoints(int frameRate)
        {
            var run = new PlaygroundRun();
            var checkpoints = new List<int>();
            run.CheckpointReached += checkpoints.Add;
            var visited = new HashSet<PlaygroundSection> { run.Section };
            for (int frame = 0; frame < frameRate * 180 && !run.Lost && run.Section != PlaygroundSection.Finished; frame++)
            {
                for (int step = 0; step < 120 / frameRate; step++)
                {
                    run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run), true);
                    visited.Add(run.Section);
                }
            }

            Assert.That(run.Lost, Is.False);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
            Assert.That(visited.Count, Is.EqualTo(17));
            Assert.That(checkpoints, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }));
        }

        [Test]
        public void BallPitRequiresAcceleration()
        {
            var run = new PlaygroundRun(4);
            for (int step = 0; step < 120 * 12; step++) run.Tick(0f, false);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.BallPit));
            Assert.That(run.Speed, Is.Zero);
            for (int step = 0; step < 120 * 6 && run.Section == PlaygroundSection.BallPit; step++)
                run.Tick(1f, false);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.MegaLoop));
            Assert.That(run.X, Is.EqualTo(PlaygroundCourse.PoolEnd));
            run.Retry();
            Assert.That(run.X, Is.EqualTo(PlaygroundCourse.PoolEnd));
        }

        [Test]
        public void BridgeCanBeRunWithoutJumping()
        {
            var run = new PlaygroundRun(1);
            while (run.Section == PlaygroundSection.Bridges && run.Time < 5f)
            {
                run.Tick(1f, false, true);
                Assert.That(run.Grounded, Is.True);
            }
            Assert.That(run.X, Is.EqualTo(PlaygroundCourse.Launch));
            Assert.That(run.Lost, Is.False);
        }

        [Test]
        public void TrampolineLandsAtCastleThenSlideCompletesThreeInversions()
        {
            var run = new PlaygroundRun(2);
            float peak = run.Y;
            while (run.Section == PlaygroundSection.Trampolines && run.Time < 5f)
            {
                run.Tick(1f, false);
                peak = Math.Max(peak, run.Y);
            }
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Castle));
            Assert.That(run.Y, Is.EqualTo(PlaygroundCourse.CastleHeight));
            Assert.That(peak, Is.GreaterThan(run.Y + 6f));

            int inversions = 0;
            bool reversed = false;
            while (run.X < PlaygroundCourse.LoopsEnd && run.Time < 10f)
            {
                float previousX = PlaygroundCourse.WorldX(run.X);
                run.Tick(1f, false);
                bool nowReversed = PlaygroundCourse.InLoops(run.X) && PlaygroundCourse.WorldX(run.X) < previousX;
                if (nowReversed && !reversed) inversions++;
                reversed = nowReversed;
            }
            Assert.That(inversions, Is.EqualTo(3));
            Assert.That(run.X, Is.GreaterThanOrEqualTo(PlaygroundCourse.LoopsEnd));
        }

        [Test]
        public void HeldDirectionCompletesMegaLoopReboundsAndTubeLoops()
        {
            var run = new PlaygroundRun(5);
            float slowest = float.MaxValue;
            float fastestDescent = 0f;
            int rebounds = 0;
            int tubeInversions = 0;
            bool reversed = false;
            run.Cue += cue => { if (cue == "bounce") rebounds++; };
            while (run.X < PlaygroundCourse.SprintStart && run.Time < 15f)
            {
                float previous = PlaygroundCourse.WorldX(run.X);
                run.Tick(1f, false);
                if (Math.Abs(run.X - PlaygroundCourse.MegaArcTop) < 0.40f)
                    slowest = Math.Min(slowest, run.Speed);
                if (run.X > PlaygroundCourse.MegaArcTop && run.Section == PlaygroundSection.MegaLoop)
                    fastestDescent = Math.Max(fastestDescent, run.Speed);
                bool next = run.Section == PlaygroundSection.LoopTube && PlaygroundCourse.WorldX(run.X) < previous;
                if (next && !reversed) tubeInversions++;
                reversed = next;
            }
            Assert.That(slowest, Is.InRange(0.1f, 52f));
            Assert.That(fastestDescent, Is.GreaterThan(slowest));
            Assert.That(rebounds, Is.EqualTo(3));
            Assert.That(tubeInversions, Is.EqualTo(2));
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Sprint));
        }

        [Test]
        public void MegaArcProjectsAsAnOpenCircleWithContinuousConnections()
        {
            for (int i = 0; i <= 32; i++)
            {
                float progress = PlaygroundCourse.MegaArcStart + i;
                float dx = PlaygroundCourse.WorldX(progress) - PlaygroundCourse.MegaCenterX;
                float dy = PlaygroundCourse.Height(progress) - (3f + PlaygroundCourse.MegaRadius);
                Assert.That(Math.Sqrt(dx * dx + dy * dy),
                    Is.EqualTo(PlaygroundCourse.MegaRadius).Within(0.002));
            }
            foreach (float joint in new[] { PlaygroundCourse.MegaArcStart, PlaygroundCourse.MegaArcEnd, PlaygroundCourse.SideBounceStart })
            {
                Assert.That(PlaygroundCourse.WorldX(joint - 0.001f),
                    Is.EqualTo(PlaygroundCourse.WorldX(joint)).Within(0.01f));
                Assert.That(PlaygroundCourse.Depth(joint - 0.001f),
                    Is.EqualTo(PlaygroundCourse.Depth(joint)).Within(0.01f));
            }
        }

        [Test]
        public void CrestZoomAndRubberProfileHaveBoundedPeaks()
        {
            float top = PlaygroundCourse.MegaArcTop;
            Assert.That(PlaygroundMobileCameraFraming.CrestFocus(top), Is.EqualTo(1f));
            Assert.That(PlaygroundMobileCameraFraming.CrestFocus(top - 6f), Is.InRange(0.01f, 0.99f));
            Assert.That(PlaygroundMobileCameraFraming.CrestFocus(top + 13f), Is.Zero);
            Assert.That(PlaygroundCourse.TriangleTop(0f), Is.EqualTo(PlaygroundCourse.TriangleHeight));
            Assert.That(PlaygroundCourse.TriangleTop(0.3f), Is.LessThan(0.3f));
            Assert.That(PlaygroundCourse.TriangleTop(PlaygroundCourse.TriangleHalfWidth), Is.Zero);
        }

        [Test]
        public void TriangleImpactsKnockBackAndThirdHitEndsRun()
        {
            var run = new PlaygroundRun(5);
            float speedOnImpact = 0f;
            run.Cue += cue => { if (cue == "trip") speedOnImpact = run.Speed; };
            while (!run.Lost && run.Time < 180f)
                run.Tick(1f, false);
            Assert.That(speedOnImpact, Is.LessThan(0f));
            Assert.That(run.Hits, Is.EqualTo(3));
            Assert.That(run.Lost, Is.True);
            Assert.That(run.LostToCollapse, Is.False);
        }

        [Test]
        public void SpringFlightsContinueButFinishPoolWaitsForDirection()
        {
            var run = new PlaygroundRun(6);
            while (!run.Lost && run.Section != PlaygroundSection.Finale && run.Time < 10f)
                run.Tick(1f, PlaygroundQaPilot.Jump(run));
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finale));

            var motions = new List<FinaleMotion>();
            float backwardFlightTime = 0f;
            float rocketAscentTime = 0f;
            int ricochetReversals = 0;
            bool wasBackward = false;
            while (run.Section == PlaygroundSection.Finale && run.Time < 24f)
            {
                FinaleMotion motion = PlaygroundFinale.Motion(run.X);
                if (motions.Count == 0 || motions[motions.Count - 1] != motion) motions.Add(motion);
                float previousX = PlaygroundFinale.WorldX(run.X);
                run.Tick(motion == FinaleMotion.Tube ? 1f : 0f, false);
                bool backward = PlaygroundFinale.WorldX(run.X) < previousX;
                if (motion == FinaleMotion.BackLaunch) backwardFlightTime += PlaygroundRun.StepSeconds;
                if (motion == FinaleMotion.BalloonFlight && run.VerticalSpeed > 0f)
                    rocketAscentTime += PlaygroundRun.StepSeconds;
                if (motion == FinaleMotion.Ricochet && backward && !wasBackward) ricochetReversals++;
                wasBackward = backward;
            }
            Assert.That(motions, Is.EqualTo(new[] { FinaleMotion.BackLaunch, FinaleMotion.DescendingWalls,
                FinaleMotion.BallLaunch, FinaleMotion.Tube, FinaleMotion.Ricochet, FinaleMotion.BalloonFlight }));
            Assert.That(PlaygroundFinale.WorldX(PlaygroundFinale.Start + 5f), Is.LessThan(PlaygroundFinale.Start));
            Assert.That(PlaygroundFinale.Height(PlaygroundFinale.Start + 12f), Is.GreaterThan(32f));
            Assert.That(backwardFlightTime, Is.GreaterThan(0.5f));
            Assert.That(rocketAscentTime, Is.GreaterThan(0.5f));
            Assert.That(PlaygroundFinale.Closeup(PlaygroundFinale.Start + 12f), Is.EqualTo(1f));
            Assert.That(PlaygroundFinale.Closeup(PlaygroundFinale.FlightStart + 25f), Is.EqualTo(1f));
            Assert.That(ricochetReversals, Is.GreaterThanOrEqualTo(2));
            for (int i = 1; i < PlaygroundFinale.DescendingContacts.Length; i++)
                Assert.That(PlaygroundFinale.Height(PlaygroundFinale.DescendingContacts[i]),
                    Is.LessThan(PlaygroundFinale.Height(PlaygroundFinale.DescendingContacts[i - 1])));
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.FinishPool));

            float entrySpeed = run.Speed;
            for (int step = 0; step < 240; step++) run.Tick(0f, false);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.FinishPool));
            Assert.That(run.Speed, Is.Zero);
            while (run.Section == PlaygroundSection.FinishPool && run.Time < 180f)
                run.Tick(1f, false);
            Assert.That(entrySpeed, Is.GreaterThan(0f));
            Assert.That(run.Speed, Is.LessThan(9f));
            Assert.That(run.Hits, Is.Zero);
            Assert.That(run.Lost, Is.False);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Epilogue));
        }

        [Test]
        public void CastleEpilogueKicksBallsSlowsAndEndsOnlyAfterNap()
        {
            var run = new PlaygroundRun(7);
            int launches = 0;
            int hops = 0;
            run.Cue += cue => { if (cue == "bounce") launches++; else if (cue == "hop") hops++; };
            float maxBallHeight = 0f;
            while (run.X < PlaygroundEpilogue.MatEnd && run.Time < 20f)
            {
                run.Tick(1f, false);
                foreach (PlaygroundMatBall ball in run.MatBalls) maxBallHeight = Math.Max(maxBallHeight, ball.Height);
            }
            Assert.That(launches, Is.EqualTo(2));
            Assert.That(hops, Is.GreaterThan(7));
            Assert.That(maxBallHeight, Is.GreaterThan(0.5f));
            Assert.That(PlaygroundEpilogue.SecondBridgeEnd - PlaygroundEpilogue.SecondBridgeStart,
                Is.GreaterThan(PlaygroundEpilogue.FirstBridgeEnd - PlaygroundEpilogue.FirstBridgeStart));
            Assert.That(run.X, Is.GreaterThanOrEqualTo(PlaygroundEpilogue.MatEnd));
            float initialSpeed = run.Speed;
            run = new PlaygroundRun(11);
            for (int step = 0; step < 240; step++) run.Tick(0f, false);
            Assert.That(run.X, Is.LessThan(PlaygroundEpilogue.Rest));
            Assert.That(run.Speed, Is.Zero);
            while (run.NapTime <= 0f && run.Time < 180f) run.Tick(1f, false);
            Assert.That(initialSpeed, Is.GreaterThan(18f));
            Assert.That(run.X, Is.EqualTo(PlaygroundEpilogue.Rest));
            Assert.That(run.Speed, Is.Zero);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Epilogue));
            while (run.Section != PlaygroundSection.Finished && run.Time < 180f) run.Tick(1f, false);
            Assert.That(run.NapTime, Is.GreaterThanOrEqualTo(2.4f));
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
        }

        [TestCase(4.5f)]
        [TestCase(10f)]
        public void BreakawayAllowsEarlyAndLateJumps(float lead)
        {
            var run = new PlaygroundRun(6);
            while (!run.Lost && run.Section != PlaygroundSection.Finished && run.Time < 180f)
            {
                bool jump = false;
                for (int i = 0; i < PlaygroundCourse.BreakawayBridges.Length; i++)
                {
                    float distance = PlaygroundCourse.BreakawayBallX(i) - run.X;
                    jump |= run.Grounded && distance >= lead && distance < lead + 0.3f;
                }
                run.Tick(PlaygroundQaPilot.Steer(run), run.Section == PlaygroundSection.Creative ? PlaygroundQaPilot.Jump(run) : jump);
                Assert.That(run.Hurt, Is.Zero);
            }
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void JumpingTheBridgeBallsDeterminesWhetherYunaBeatsTheCollapse(bool jumpOnBridge)
        {
            var run = new PlaygroundRun(5);
            bool slowed = false;
            while (!run.Lost && run.Section != PlaygroundSection.Finished && run.Time < 180f)
            {
                bool jump = (run.Section != PlaygroundSection.Breakaway || jumpOnBridge) && PlaygroundQaPilot.Jump(run);
                run.Tick(PlaygroundQaPilot.Steer(run), jump);
                if (run.Section == PlaygroundSection.Breakaway && run.Hurt > 0f) slowed = true;
            }
            Assert.That(run.Hits, Is.Zero, "The bridge ball slows Yuna without using a life.");
            Assert.That(slowed, Is.EqualTo(!jumpOnBridge));
            Assert.That(run.LostToCollapse, Is.EqualTo(!jumpOnBridge));
            Assert.That(run.Lost, Is.EqualTo(!jumpOnBridge));
            if (jumpOnBridge) Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
            else
            {
                run.Retry();
                Assert.That(run.X, Is.EqualTo(PlaygroundCourse.BreakawayStart - 6f));
                Assert.That(run.BridgeAge(0), Is.LessThan(0f));
                Assert.That(run.Speed, Is.EqualTo(new PlaygroundRun(6).Speed));
                while (!run.Lost && run.Section != PlaygroundSection.Finished && run.Time < 180f)
                    run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run));
                Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
                Assert.That(run.LostToCollapse, Is.False);
            }
        }

        [Test]
        public void ThreeBallImpactsEndTheRunAfterTwoRecoverableHits()
        {
            var run = new PlaygroundRun(1);
            var speedsOnImpact = new List<float>();
            run.Cue += cue =>
            {
                if (cue == "hit") speedsOnImpact.Add(run.Speed);
            };

            // Stay near the first launcher long enough to take three separate shots.
            for (int step = 0; step < 120 * 8 && !run.Lost; step++)
            {
                float wanted = Math.Max(-5f, Math.Min(8f, (53f - run.X) * 4f));
                float steer = run.Speed < wanted - 0.15f ? 1f : run.Speed > wanted + 0.15f ? -1f : 0f;
                run.Tick(steer, false);
                if (run.Hits < 3) Assert.That(run.Lost, Is.False);
            }

            Assert.That(speedsOnImpact, Is.EqualTo(new[] { -4.5f, -4.5f, -4.5f }));
            Assert.That(run.Hits, Is.EqualTo(3));
            Assert.That(run.Lost, Is.True);
            Assert.That(run.Speed, Is.Zero);
        }

        [Test]
        public void SlideAndBounceUseDistinctHappyPoses()
        {
            var slide = new PlaygroundRun();
            var bounce = new PlaygroundRun(2);
            PicnicYunaRigPose slidePose = PlaygroundPose.Evaluate(slide, true);
            PicnicYunaRigPose compression = PlaygroundPose.Evaluate(bounce, false);
            for (int step = 0; step < 30; step++) bounce.Tick(1f, false);
            PicnicYunaRigPose flight = PlaygroundPose.Evaluate(bounce, false);

            Assert.That(slidePose.FrontLegDeg, Is.GreaterThan(compression.FrontLegDeg));
            Assert.That(compression.ScaleY, Is.LessThan(flight.ScaleY));
            Assert.That(flight.Expression, Is.EqualTo(PicnicYunaExpression.Happy));
        }

        [Test]
        public void PortraitKeepsLookAheadAndCameraBlendComposesAcrossFrameRates()
        {
            const float portrait = 390f / 844f;
            Assert.That(PlaygroundMobileCameraFraming.HalfHeight(portrait) * portrait,
                Is.GreaterThanOrEqualTo(5.7f));
            float remainingAt120 = 1f - PlaygroundMobileCameraFraming.Blend(1f / 120f);
            Assert.That(1f - PlaygroundMobileCameraFraming.Blend(1f / 30f),
                Is.EqualTo(remainingAt120 * remainingAt120 * remainingAt120 * remainingAt120).Within(0.00001f));
        }
    }
}
