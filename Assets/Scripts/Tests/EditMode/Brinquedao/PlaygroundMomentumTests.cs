using System;
using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundMomentumTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void ReleasingDirectionStopsAndHoldingBackReturnsAcrossSectionBoundary(int hz)
        {
            var run = new PlaygroundRun(1);
            Step(run, 1f, 0.4f, hz);
            float forward = run.X;
            Assert.That(forward, Is.GreaterThan(44f));
            Step(run, 0f, 1f, hz);
            float stopped = run.X;
            Assert.That(run.Speed, Is.Zero);
            Step(run, 0f, 1f, hz);
            Assert.That(run.X, Is.EqualTo(stopped));
            Step(run, -1f, 1.6f, hz);
            Assert.That(run.X, Is.LessThan(44f));
            Assert.That(run.Section, Is.EqualTo(PlaygroundSection.Spiral));
            Assert.That(run.Speed, Is.LessThan(0f));
        }

        [Test]
        public void WeakApproachCannotClimbTheMegaLoopAndRollsBack()
        {
            var run = new PlaygroundRun(5);
            float peak = run.X;
            bool rolledBack = false;
            for (int step = 0; step < 120 * 20; step++)
            {
                run.Tick(0.18f, false);
                peak = Math.Max(peak, run.X);
                rolledBack |= run.X > PlaygroundCourse.MegaArcStart && run.Speed < -0.1f;
            }
            Assert.That(peak, Is.GreaterThan(PlaygroundCourse.MegaArcStart));
            Assert.That(peak, Is.LessThan(PlaygroundCourse.MegaArcTop));
            Assert.That(rolledBack, Is.True);
        }

        [TestCase(0f, false)]
        [TestCase(34f, true)]
        public void FullDirectionInsideTheLoopCannotReplaceEntryMomentum(float entrySpeed, bool clears)
        {
            float station = PlaygroundCourse.MegaArcStart;
            float speed = entrySpeed;
            bool reversed = false;
            for (int tick = 0; tick < 120 * 16 && station < PlaygroundCourse.MegaArcEnd; tick++)
            {
                speed = PlaygroundMomentum.Step(station, speed, 1f, false, false);
                station += PlaygroundMomentum.ProgressStep(station, speed);
                if (speed >= 0f) continue;
                reversed = true;
                break;
            }
            Assert.That(station >= PlaygroundCourse.MegaArcEnd, Is.EqualTo(clears));
            Assert.That(reversed, Is.EqualTo(!clears));
        }

        [Test]
        public void RunUpBuildsEnoughMomentumForTheSameLoop()
        {
            var run = new PlaygroundRun(5);
            float entrySpeed = 0f;
            for (int step = 0; step < 120 * 12 && run.X < PlaygroundCourse.MegaArcEnd; step++)
            {
                run.Tick(1f, false);
                if (run.X < PlaygroundCourse.MegaArcStart) entrySpeed = run.Speed;
            }
            Assert.That(entrySpeed, Is.GreaterThan(20f));
            Assert.That(run.X, Is.GreaterThanOrEqualTo(PlaygroundCourse.MegaArcEnd));
        }

        [Test]
        public void NeutralDirectionNeverCreatesGroundSpeedAndAirKeepsSpringImpulse()
        {
            foreach (float x in new[] { 22f, 44f, 152f, 278f, 314f, 469f, 615f, 913f, 962f })
                Assert.That(PlaygroundMomentum.Step(x, 0f, 0f, false, false), Is.Zero);
            Assert.That(PlaygroundMomentum.Step(100f, 23f, 0f, true, false), Is.EqualTo(23f));
            Assert.That(PlaygroundMomentum.Facing(-2f, 1), Is.EqualTo(-1));
            Assert.That(PlaygroundMomentum.Facing(0f, -1), Is.EqualTo(-1));
        }

        [Test]
        public void FinaleTubeAlsoBrakesAndReversesInsteadOfTreatingTheFloorAsFlight()
        {
            var run = new PlaygroundRun(6);
            while (run.X < PlaygroundFinale.TubeStart + 5f && run.Time < 30f)
                run.Tick(PlaygroundQaPilot.Steer(run), PlaygroundQaPilot.Jump(run), true);
            Assert.That(PlaygroundFinale.Motion(run.X), Is.EqualTo(FinaleMotion.Tube));
            for (int tick = 0; tick < 120; tick++) run.Tick(0f, false, true);
            Assert.That(run.Speed, Is.Zero);
            float stopped = run.X;
            for (int tick = 0; tick < 120; tick++) run.Tick(0f, false, true);
            Assert.That(run.X, Is.EqualTo(stopped));
            for (int tick = 0; tick < 60; tick++) run.Tick(-1f, false, true);
            Assert.That(run.X, Is.LessThan(stopped));
        }

        [Test]
        public void BreakawayRetryHasAStationaryRunUpBeforeTheTimedBridge()
        {
            var run = new PlaygroundRun(6);
            for (int step = 0; step < 120 * 3; step++) run.Tick(0f, false);
            Assert.That(run.X, Is.LessThan(PlaygroundCourse.BreakawayStart));
            Assert.That(run.BridgeAge(0), Is.LessThan(0f));
            Assert.That(run.Lost, Is.False);
        }

        private static void Step(PlaygroundRun run, float steer, float seconds, int hz)
        {
            for (int frame = 0; frame < (int)(seconds * hz); frame++)
            for (int tick = 0; tick < 120 / hz; tick++) run.Tick(steer, false, true);
        }
    }
}
