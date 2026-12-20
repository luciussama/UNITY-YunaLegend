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
        public void JumpingTheBridgeBallsAvoidsTheSlowdown_ButABallHitNoLongerGuaranteesCollapse(bool jumpOnBridge)
        {
            // Balanceamento 2026-12-20: com Breakaway de 1,60 s e teto pos-acerto
            // de 18, levar a bola atrasa a travessia mas nao garante mais a queda
            // (antes, 1,15 s + teto 13 colapsava a ~1 unidade da saida da ponte).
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
            Assert.That(run.Lost, Is.False, "Um acerto de bola nao deve garantir a queda no novo balanceamento.");
            Assert.That(run.LostToCollapse, Is.False);
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finished));
        }

        [Test]
        public void BalanceValues_BreakawayTimesAndHitLimits_ByMode()
        {
            Assert.That(PlaygroundCourse.BreakawayTimeNormal, Is.EqualTo(1.60f));
            Assert.That(PlaygroundCourse.BreakawayTimeEasy, Is.EqualTo(2.2f));
            Assert.That(PlaygroundRun.PostHitSpeedCap, Is.EqualTo(18f));

            var normal = new PlaygroundRun(0, easyMode: false);
            Assert.That(normal.BreakawayTimeLimit, Is.EqualTo(1.60f));
            Assert.That(normal.HitLimit, Is.EqualTo(3));

            var easy = new PlaygroundRun(0, easyMode: true);
            Assert.That(easy.BreakawayTimeLimit, Is.EqualTo(2.2f));
            Assert.That(easy.HitLimit, Is.EqualTo(5));
        }

        [Test]
        public void EasyMode_CannonPeriodIsTwentyPercentLonger()
        {
            for (int i = 0; i < PlaygroundCourse.Cannons.Length; i++)
            {
                float normal = PlaygroundCourse.CannonPeriod(i, easyMode: false);
                float easy = PlaygroundCourse.CannonPeriod(i, easyMode: true);
                Assert.That(normal, Is.EqualTo(2.05f + i * 0.14f).Within(0.0001f));
                Assert.That(easy, Is.EqualTo(normal * 1.2f).Within(0.0001f),
                    "No Easy, o periodo de cada canhao deve ser o Normal x1,2.");
            }

            // A fase (tempo ate o proximo tiro) respeita o periodo do modo.
            float phase = PlaygroundCourse.CannonPhase(0, 10f, easyMode: true);
            Assert.That(phase, Is.InRange(0f, PlaygroundCourse.CannonPeriod(0, true)));
        }

        [Test]
        public void BallHitOnBreakaway_RespectsPostHitSpeedCapOf18()
        {
            var run = new PlaygroundRun(6);
            float maxHurtSpeed = 0f;
            bool wasHurt = false;
            while (!run.Lost && run.Section != PlaygroundSection.Finale && run.Time < 15f)
            {
                run.Tick(PlaygroundQaPilot.Steer(run), false);
                if (run.Section == PlaygroundSection.Breakaway && run.Hurt > 0f)
                {
                    wasHurt = true;
                    maxHurtSpeed = Math.Max(maxHurtSpeed, run.Speed);
                }
            }

            Assert.That(wasHurt, Is.True, "Sem pular, a bola da ponte deve acertar e desacelerar.");
            Assert.That(run.Lost, Is.False, "Com o teto de 18, a travessia pos-acerto deve vencer o colapso.");
            Assert.That(maxHurtSpeed, Is.GreaterThan(13f), "O teto antigo de 13 nao deve mais limitar a recuperacao.");
            Assert.That(maxHurtSpeed, Is.LessThanOrEqualTo(18.001f), "A velocidade pos-acerto deve respeitar o teto de 18.");
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Finale));
        }

        [TestCase(false, 1.60f)]
        [TestCase(true, 2.2f)]
        public void StallingOnBridge_CollapsesAtTheModeBreakawayLimit(bool easyMode, float expectedLimit)
        {
            var run = new PlaygroundRun(6, easyMode);
            while (run.BridgeAge(0) < 0f && run.Time < 10f)
                run.Tick(1f, false);
            Assert.That(run.BridgeAge(0), Is.GreaterThanOrEqualTo(0f), "A corrida deve entrar na primeira ponte.");

            float ageAtLoss = -1f;
            bool survivedPastNormalLimit = false;
            for (int step = 0; step < 120 * 6 && !run.Lost; step++)
            {
                run.Tick(0f, false);
                if (run.BridgeAge(0) > 1.65f && !run.Lost) survivedPastNormalLimit = true;
                if (run.Lost) ageAtLoss = run.BridgeAge(0);
            }

            Assert.That(run.LostToCollapse, Is.True, "Parar sobre a ponte deve colapsar.");
            Assert.That(ageAtLoss, Is.GreaterThanOrEqualTo(expectedLimit));
            Assert.That(ageAtLoss, Is.LessThan(expectedLimit + 0.1f));
            if (easyMode)
                Assert.That(survivedPastNormalLimit, Is.True, "No Easy, a ponte deve aguentar alem do limite Normal de 1,60 s.");

            run.Retry();
            Assert.That(run.X, Is.EqualTo(PlaygroundCourse.BreakawayStart - 6f));
            Assert.That(run.BridgeAge(0), Is.LessThan(0f));
            Assert.That(run.Lost, Is.False);
        }

        [Test]
        public void HitsResetWhenANewCheckpointIsReached()
        {
            var run = new PlaygroundRun(1);
            var checkpoints = new List<int>();
            run.CheckpointReached += checkpoints.Add;

            // Fica na zona do primeiro canhao ate levar uma bola: Hits = 1
            // (correr direto pode atravessar a janela da bola sem ser atingido)
            while (run.Hits == 0 && run.Time < 15f)
            {
                float wanted = Math.Max(-5f, Math.Min(8f, (53f - run.X) * 4f));
                float steer = run.Speed < wanted - 0.15f ? 1f : run.Speed > wanted + 0.15f ? -1f : 0f;
                run.Tick(steer, false);
            }
            Assert.That(run.Hits, Is.EqualTo(1));

            // Segue invulneravel ate o checkpoint da rampa (Launch): Hits deve zerar
            while (run.X < PlaygroundCourse.Launch && run.Time < 20f)
                run.Tick(1f, PlaygroundQaPilot.Jump(run), true);

            Assert.That(checkpoints, Does.Contain(2));
            Assert.That(run.Hits, Is.Zero, "Atingir um checkpoint novo deve zerar o contador de hits.");
            Assert.That(run.Lost, Is.False);
        }

        [Test]
        public void EasyMode_AllowsFiveBallHitsBeforeLosing()
        {
            var run = new PlaygroundRun(1, easyMode: true);
            bool survivedThirdHit = false;

            // Fica perto do primeiro canhao levando tiros separados, como no teste Normal.
            for (int step = 0; step < 120 * 40 && !run.Lost; step++)
            {
                float wanted = Math.Max(-5f, Math.Min(8f, (53f - run.X) * 4f));
                float steer = run.Speed < wanted - 0.15f ? 1f : run.Speed > wanted + 0.15f ? -1f : 0f;
                run.Tick(steer, false);
                if (run.Hits == 3 && !run.Lost) survivedThirdHit = true;
                if (run.Hits < 5) Assert.That(run.Lost, Is.False);
            }

            Assert.That(survivedThirdHit, Is.True, "No Easy, o terceiro acerto nao deve encerrar a corrida.");
            Assert.That(run.Hits, Is.EqualTo(5));
            Assert.That(run.Lost, Is.True);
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
