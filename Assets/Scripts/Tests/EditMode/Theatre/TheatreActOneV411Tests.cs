using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV411Tests
    {
        private static TheatreActOneMachine AtEntry()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var clock = new BeatClock(BeatGrid.Official);
            for (int i = 1; i <= 90; i++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(i * 2)));
                machine.ReportJumpLanded();
            }
            return machine;
        }

        [Test]
        public void CurveEndpointsKeepTheOriginalEntryAndFinalAnchors()
        {
            var start = TheatreCurtainSlide.Sample(0);
            var end = TheatreCurtainSlide.Sample(4.5);
            Assert.AreEqual(TheatreRhythmRoute.X(90), start.X);
            Assert.AreEqual(TheatreRhythmRoute.Top(90), start.Y);
            Assert.AreEqual(275.35f, end.X, 0.001f);
            Assert.AreEqual(TheatreRhythmRoute.Top(107), end.Y);
            Assert.AreEqual(4.5f, TheatreCurtainSlide.DurationSeconds);
            Assert.IsFalse(TheatreCurtainSlide.IsEntry(89));
            Assert.IsTrue(TheatreCurtainSlide.IsEntry(90));
            Assert.IsFalse(TheatreCurtainSlide.IsEntry(91));
            Assert.AreEqual(91, TheatreRhythmRoute.Count);
        }

        [Test]
        public void ClothSagsBelowTheChordAndTurnsUpAtTheExit()
        {
            var start = TheatreCurtainSlide.AtParameter(0);
            var middle = TheatreCurtainSlide.AtParameter(0.5f);
            var end = TheatreCurtainSlide.AtParameter(1);
            Assert.Less(middle.Y, (start.Y + end.Y) * 0.5f - 1f);
            Assert.Less(start.TangentY, 0f);
            Assert.Greater(end.TangentY, 0f);
        }

        [Test]
        public void TimeEasingIsMonotonicAndFasterInTheMiddleThird()
        {
            float previous = -1f;
            for (int i = 0; i <= 450; i++)
            {
                var sample = TheatreCurtainSlide.Sample(i * 0.01);
                Assert.GreaterOrEqual(sample.Parameter, previous);
                previous = sample.Parameter;
            }
            float first = TheatreCurtainSlide.Sample(1.5).X - TheatreCurtainSlide.Sample(0).X;
            float middle = TheatreCurtainSlide.Sample(3).X - TheatreCurtainSlide.Sample(1.5).X;
            float last = TheatreCurtainSlide.Sample(4.5).X - TheatreCurtainSlide.Sample(3).X;
            Assert.Greater(middle, first);
            Assert.Greater(middle, last);
        }

        [Test]
        public void LandingAtEntryStartsAnUninterruptibleRestAndEndsExactlyOnce()
        {
            var machine = AtEntry();
            Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            Assert.AreEqual(90, machine.RespawnJumpIndex);
            int completions = 0;
            machine.StateChanged += (_, next) => { if (next == TheatreActOneState.ActComplete) completions++; };
            for (int i = 0; i < 44; i++)
            {
                Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportJumpInput(i * 0.273));
                Assert.IsFalse(machine.ReportStageFloor());
                Assert.IsFalse(machine.AdvanceTraversal(10000));
                Assert.IsFalse(machine.AdvanceSliding(0.1f));
                Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            }
            Assert.IsTrue(machine.AdvanceSliding(0.1f));
            Assert.AreEqual(TheatreActOneState.ActComplete, machine.State);
            Assert.AreEqual(4.5f, machine.SlidingElapsedSeconds);
            Assert.IsFalse(machine.AdvanceSliding(1f));
            Assert.AreEqual(1, completions);
        }

        [Test]
        public void RestoredCheckpoint90AutomaticallyRestartsTheSlide()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            typeof(TheatreActOneMachine).GetProperty("RespawnJumpIndex").SetValue(machine, 90);
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(4) + 0.25));
            Assert.IsTrue(machine.ReportStageFloor());
            Assert.IsTrue(machine.AdvanceDisturbance(TheatreRhythmRules.DisturbanceSeconds));
            Assert.AreEqual(TheatreActOneState.Sliding, machine.State);
            Assert.AreEqual(90, machine.JumpCount);
            Assert.AreEqual(0f, machine.SlidingElapsedSeconds);
        }

        [Test]
        public void PilotRequiresNoInputDuringTheCurtain()
        {
            var pilot = new TheatreActOneQaPilot();
            var observation = new TheatreActOneQaObservation(TheatreActOneState.Sliding, 50, 0, 0, false, false,
                90, 1, false, true, false, 2f);
            Assert.IsFalse(pilot.Decide(observation, 0.016f).JumpPressed);
            Assert.IsTrue(observation.CurtainSlideStarted);
            Assert.IsFalse(observation.CurtainSlideCompleted);
            Assert.AreEqual(2f, observation.CurtainSlideDurationSeconds);
        }
    }
}
