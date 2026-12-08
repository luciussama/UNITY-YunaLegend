using System;
using NUnit.Framework;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Tests
{
    public sealed class PlaygroundArrivalFallTests
    {
        [Test]
        public void ArrivalWalkAlternatesLegsAndCounterSwingsArms()
        {
            var first = PlaygroundArrivalMotion.EvaluateDistance(0f, 0f);
            var opposite = PlaygroundArrivalMotion.EvaluateDistance(PlaygroundArrivalMotion.NaturalCycleDistance * 0.5f, 0f);
            Assert.That(PlaygroundFootPlant.Target(0f, true).X,
                Is.EqualTo(PlaygroundFootPlant.Target(PlaygroundFootPlant.WalkCycleDistance * 0.5f, false).X).Within(0.001f));
            Assert.That(first.FrontKneeDeg, Is.Not.EqualTo(opposite.FrontKneeDeg));
            Assert.That(first.FrontLegDeg * first.FrontArmDeg, Is.LessThan(0f));
            var later = PlaygroundArrivalMotion.Evaluate(0.15f);
            Assert.That(later.FrontKneeDeg, Is.Not.EqualTo(first.FrontKneeDeg));
            Assert.That(first.HipsBobY, Is.EqualTo(opposite.HipsBobY).Within(0.001f));
        }

        [Test]
        public void ArrivalClockDoesNotRestartAtTheLastDialogueBeat()
        {
            var opening = new PlaygroundOpening(false);
            opening.Step(PlaygroundOpening.ArrivalStartSeconds, false);
            Assert.That(opening.Index, Is.EqualTo(5));
            opening.Step(1.1f, false);
            float before = opening.ArrivalElapsed;
            opening.Step(0f, true);
            Assert.That(opening.Index, Is.EqualTo(6));
            Assert.That(opening.ArrivalElapsed, Is.EqualTo(before));
            opening.Step(0.25f, false);
            Assert.That(opening.ArrivalElapsed, Is.EqualTo(before + 0.25f));
        }

        [Test]
        public void CollapsedBridgeContinuesFallingBelowTheCameraAndRetryResets()
        {
            var run = new PlaygroundRun(6);
            while (run.X < PlaygroundCourse.BreakawayStart + 1f && run.Time < 5f)
                run.Tick(1f, false, true);
            while (!run.Lost && run.Time < 8f) run.Tick(0f, false, true);
            Assert.That(run.LostToCollapse, Is.True);
            float origin = run.Y;
            Assert.That(run.CollapseFinished, Is.False);
            for (int tick = 0; tick < 240; tick++) run.Tick(0f, false);
            Assert.That(run.Y, Is.LessThan(origin - 40f));
            Assert.That(run.VerticalSpeed, Is.LessThan(0f));
            Assert.That(run.Grounded, Is.False);
            Assert.That(run.CollapseOriginY, Is.EqualTo(origin));
            Assert.That(run.CollapseFinished, Is.True);
            run.Retry();
            Assert.That(run.LostToCollapse, Is.False);
            Assert.That(run.CollapseFinished, Is.False);
            Assert.That(run.Y, Is.EqualTo(PlaygroundCourse.Height(run.X)));
        }
    }
}
