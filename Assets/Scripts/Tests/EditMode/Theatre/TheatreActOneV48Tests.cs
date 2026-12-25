using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV48Tests
    {
        [Test]
        public void MechanicsIntervalsPreserveGeometry()
        {
            Assert.AreEqual(108, TheatreRhythmRoute.Count);
            Assert.AreEqual(-10.6f, TheatreRhythmRoute.X(0));
            Assert.AreEqual(275.35f, TheatreRhythmRoute.X(107), 0.001f);
            for (int i = -1; i < 110; i++)
            {
                Assert.AreEqual(i >= 45 && i <= 59, TheatreRhythmRoute.IsMoving(i));
                Assert.AreEqual(i == 60 || i == 63 || i == 66 || i == 69, TheatreRhythmRoute.IsDrum(i));
                Assert.AreEqual(i >= 72 && i <= 89, TheatreRhythmRoute.IsRopeDestination(i));
                Assert.AreEqual(i >= 90 && i <= 106 ? 1 : 2, TheatreRhythmRoute.BeatGapAfter(i));
            }
            foreach (int i in new[] { 18, 36, 54, 72, 90 })
            {
                Assert.IsTrue(TheatreRhythmRoute.IsCheckpoint(i));
            }
        }

        [Test]
        public void OnlyTheFourApprovedDrumSupportsUseTheAppendedKind()
        {
            Assert.AreEqual(9, (int)TheatreSupportKind.GridDeck);
            Assert.AreEqual(10, (int)TheatreSupportKind.Drum);
            int count = 0;
            for (int i = 0; i < TheatreRhythmRoute.Count; i++)
            {
                bool drum = TheatreRhythmRoute.Kind(i) == TheatreSupportKind.Drum;
                Assert.AreEqual(i == 60 || i == 63 || i == 66 || i == 69, drum);
                if (drum)
                {
                    count++;
                }
            }
            Assert.AreEqual(4, count);
        }

        [Test]
        public void MovingSupportsMeetEveryMeasuredBeatAndStayBounded()
        {
            var clock = new BeatClock(BeatGrid.Official);
            for (int i = 0; i <= 20; i++)
            {
                Assert.AreEqual(0f, TheatreMovingSupport.OffsetAt(46, clock, clock.TimeOfBeat(i)), 0.0001f);
            }
            for (double time = 0; time < 20; time += 0.007)
            {
                float offset = TheatreMovingSupport.OffsetAt(46, clock, time);
                Assert.LessOrEqual(System.Math.Abs(offset), 0.70001f);
                Assert.AreEqual(-offset, TheatreMovingSupport.OffsetAt(45, clock, time), 0.00001f);
            }
        }

        [Test]
        public void MovingSupportsAlsoMeetConstantBeatsAndStayInCounterphase()
        {
            var clock = new BeatClock(new BeatGrid(0.5341, 4, 0.0));
            for (int beat = 0; beat <= 20; beat++)
            {
                Assert.AreEqual(0f, TheatreMovingSupport.OffsetAt(46, clock, clock.TimeOfBeat(beat)), 0.0001f);
            }
            for (double time = 0; time < clock.TimeOfBeat(20); time += 0.003)
            {
                float offset = TheatreMovingSupport.OffsetAt(46, clock, time);
                Assert.LessOrEqual(System.Math.Abs(offset), 0.70001f);
                Assert.AreEqual(-offset, TheatreMovingSupport.OffsetAt(45, clock, time), 0.00001f);
            }
        }

        private static TheatreActOneQaObservation Observation(double time, int jumpCount, int requiredBeat, bool pending = false)
        {
            return new TheatreActOneQaObservation(TheatreActOneState.Traversal, time, 0f, 0f,
                false, true, jumpCount, requiredBeat, pending);
        }

        [Test]
        public void PilotLeavesArmedAutoLaunchToTheMachine()
        {
            var clock = new BeatClock(BeatGrid.Official);
            var pilot = new TheatreActOneQaPilot(clock);
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(2), 60, 3, true), 0.016f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(2), 60, 3), 0.016f).JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(4), 60, 3, true), 0.016f).JumpPressed);
        }

        [TestCase(89, false)]
        [TestCase(90, true)]
        public void PilotOnlyUsesConsecutiveBeatsInRunningSection(int support, bool consecutive)
        {
            var clock = new BeatClock(BeatGrid.Official);
            var pilot = new TheatreActOneQaPilot(clock);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(2), support - 1, 1), 0.016f).JumpPressed);
            Assert.AreEqual(consecutive,
                pilot.Decide(Observation(clock.TimeOfBeat(3), support, 3), 0.016f).JumpPressed);
            if (!consecutive)
            {
                Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(4), support, 3), 0.016f).JumpPressed);
            }
        }

        private static TheatreActOneMachine Drum()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var clock = new BeatClock(BeatGrid.Official);
            for (int i = 1; i <= 60; i++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(i * 2)));
                machine.ReportJumpLanded();
            }
            return machine;
        }

        [Test]
        public void DrumAutoLaunchWaitsForRealBeatAndConsumesOnce()
        {
            var machine = Drum();
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(122, machine.AutoLaunchBeatIndex);
            double time = clock.TimeOfBeat(machine.AutoLaunchBeatIndex);
            Assert.IsFalse(machine.TryAutoLaunch(time - 0.001));
            Assert.IsTrue(machine.TryAutoLaunch(time));
            Assert.AreEqual(61, machine.JumpCount);
            Assert.IsTrue(machine.JumpInProgress);
            Assert.AreEqual(-1, machine.AutoLaunchBeatIndex);
            Assert.IsFalse(machine.TryAutoLaunch(time));
        }

        [Test]
        public void OnBeatTouchConsumesArmedAutoWithoutDuplicating()
        {
            var machine = Drum();
            var clock = new BeatClock(BeatGrid.Official);
            double time = clock.TimeOfBeat(machine.AutoLaunchBeatIndex);
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(time));
            Assert.AreEqual(-1, machine.AutoLaunchBeatIndex);
            Assert.IsFalse(machine.TryAutoLaunch(time));
            Assert.AreEqual(61, machine.JumpCount);
        }

        [Test]
        public void ResetClearsArmedAuto()
        {
            var machine = Drum();
            Assert.IsTrue(machine.TryReset());
            Assert.AreEqual(-1, machine.AutoLaunchBeatIndex);
        }
    }
}
