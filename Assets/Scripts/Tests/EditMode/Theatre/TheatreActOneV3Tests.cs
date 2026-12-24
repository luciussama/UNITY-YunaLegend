using NUnit.Framework;
using YunaLegend.Theatre.Core;
namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV3Tests
    {
        [TestCase(-0.150, TheatreLandingResult.OnBeat)]
        [TestCase(0.150, TheatreLandingResult.OnBeat)]
        [TestCase(0.151, TheatreLandingResult.OffBeat)]
        [TestCase(-0.151, TheatreLandingResult.OffBeat)]
        [TestCase(0, TheatreLandingResult.OnBeat)]
        public void LandingWindow(double offset, TheatreLandingResult expected)
        {
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(expected, TheatreRhythmRules.ClassifyLanding(clock, clock.TimeOfBeat(4) + offset, false));
            Assert.AreEqual(TheatreLandingResult.StageFloor, TheatreRhythmRules.ClassifyLanding(clock, clock.TimeOfBeat(4) + offset, true));
        }
        [Test]
        public void DisturbanceRestartsAfterFacepalmOnly()
        {
            var machine = new TheatreActOneMachine();
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportLanding(0, true));
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            // v4: landings no longer drive the rhythm; the jump INPUT does.
            Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportLanding(0, false));
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(1)));
            Assert.AreEqual(1, machine.JumpCount);
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(2) + 0.2));
            Assert.AreEqual(TheatreActOneState.Falling, machine.State);
            Assert.IsTrue(machine.ReportStageFloor());
            Assert.AreEqual(TheatreActOneState.Disturbance, machine.State);
            Assert.IsFalse(machine.TryComplete());
            Assert.IsFalse(machine.AdvanceDisturbance(2.4f));
            Assert.IsTrue(machine.AdvanceDisturbance(0.1f));
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            Assert.AreEqual(1, machine.MusicRestartRevision);
            Assert.AreEqual(0, machine.JumpCount);
            Assert.IsFalse(machine.AdvanceDisturbance(2));
        }
        [Test]
        public void PulseAndRingFollowBeatAndNextPlatformIsStronger()
        {
            var clock = new BeatClock(BeatGrid.Official);
            Assert.Greater(TheatreRhythmRules.Pulse(clock, 0, true), TheatreRhythmRules.Pulse(clock, 0, false));
            Assert.Greater(TheatreRhythmRules.Pulse(clock, 0, true), TheatreRhythmRules.Pulse(clock, TheatreRhythmRules.FlightSeconds / 2, true));
            Assert.Greater(TheatreRhythmRules.RingScale(clock, 0.01), TheatreRhythmRules.RingScale(clock, TheatreRhythmRules.FlightSeconds - .01));
            Assert.AreEqual(TheatreRhythmRules.FlightSeconds, 2 * TheatreRhythmRules.JumpVelocity / TheatreRhythmRules.Gravity, 0.00001);
        }
        [Test]
        public void DisturbanceCannotBeSkippedByBeginTraversal()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            machine.ReportLanding(0, true);
            Assert.AreEqual(TheatreActOneState.Disturbance, machine.State);
            Assert.IsFalse(machine.TryBeginTraversal());
            Assert.IsFalse(machine.AdvanceDisturbance(2.49f));
            Assert.IsFalse(machine.TryBeginTraversal());
            Assert.IsTrue(machine.AdvanceDisturbance(0.01f));
        }

        [Test]
        public void NextPlatformRemainsDestinationUntilItsCenter()
        {
            float start = TheatreRhythmRoute.X(0);
            float end = TheatreRhythmRoute.X(1);
            Assert.AreEqual(1, TheatreRhythmRoute.NextIndex(start + (end - start) * 0.9f));
            Assert.AreEqual(2, TheatreRhythmRoute.NextIndex(end));
        }

        [Test]
        public void OffbeatAuditPressesEarlyOnlyOnceAcrossCheckpointReset()
        {
            var pilot = new TheatreActOneQaPilot(scenario: "offbeat");
            var clock = new BeatClock(BeatGrid.Official);
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            double early = clock.TimeOfBeat(1) - 0.215;
            Assert.IsTrue(pilot.Decide(Observation(early), 1f / 60f).JumpPressed);
            Assert.AreEqual(TheatreLandingResult.OffBeat, TheatreRhythmRules.ClassifyInput(clock, early));
            pilot.Reset();
            // The audit fires only once: after the reset the early moment no
            // longer produces a press, and the on-beat press works normally.
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(2) - 0.215), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(1) + 0.03), 1f / 60f).JumpPressed);
        }

        [Test]
        public void QaPressesInsideTheInputWindowWithoutChangingFlightOrWindow()
        {
            var pilot = new TheatreActOneQaPilot();
            var clock = new BeatClock(BeatGrid.Official);
            double period = TheatreRhythmRules.FlightSeconds;
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            // v4: the pilot no longer plans ahead of the beat; it presses
            // inside the input window, just after the beat.
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(1) - 0.05), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(1) + 0.05), 1f / 60f).JumpPressed);
            Assert.AreEqual(BeatGrid.OfficialBeatPeriodSeconds, period);
            Assert.AreEqual(0.150, TheatreRhythmRules.LandingWindowSeconds);
        }

        [Test]
        public void OmissionAuditNeverPressesThenRetriesNormally()
        {
            var pilot = new TheatreActOneQaPilot(scenario: "floor");
            var clock = new BeatClock(BeatGrid.Official);
            TheatreActOneQaCommand command = pilot.Decide(Observation(0), 1f / 60f);
            Assert.AreEqual(1f, command.MoveAxis);
            Assert.IsFalse(command.JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(1) + 0.151), 1f / 60f).JumpPressed);
            // The machine turns the omission into a fall once the window closes.
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            Assert.IsTrue(machine.AdvanceTraversal(clock.TimeOfBeat(1) + 0.151));
            Assert.AreEqual(TheatreActOneState.Falling, machine.State);
            pilot.Reset();
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(1) + 0.03), 1f / 60f).JumpPressed);
        }

        private static TheatreActOneQaObservation Observation(double time)
        {
            return new TheatreActOneQaObservation(TheatreActOneState.Traversal, time, TheatreRhythmRoute.X(0), 1.6f, false, true);
        }

        [Test]
        public void PortraitFramingKeepsPlayerAndFullNextSupportInsideAfterSmoothing()
        {
            float width = TheatreMobileCameraFraming.WorldWidth(390f / 844f, 5.4f);
            for (int i = 0; i < TheatreRhythmRoute.Count - 1; i++)
            {
                float x = TheatreRhythmRoute.X(i);
                float far = TheatreRhythmRoute.X(i + 1) + TheatreRhythmRoute.SupportWidth(i + 1) * 0.5f;
                float center = TheatreMobileCameraFraming.ConstrainCenter(x - 1f, x, far, width);
                Assert.LessOrEqual(far, center + width * 0.5f - 0.24f);
                Assert.GreaterOrEqual(x, center - width * 0.5f + 0.64f);
            }
            Assert.AreEqual(16f, TheatreMobileCameraFraming.WorldWidth(2f, 16f));
            float landscapeY = TheatreMobileCameraFraming.TargetY(844f / 390f, 3.31f, 7.78f);
            float landingScreenFraction = 0.5f + (landscapeY - 1.6f) / 7.78f;
            Assert.Less(landingScreenFraction, 0.60f, "Feet must stay above the lower controls");
            Assert.AreEqual(3.9f, TheatreMobileCameraFraming.TargetY(390f / 844f, 3.9f, 10f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CameraSmoothingIsFrameRateIndependent(int hz)
        {
            float remaining = 1f;
            for (int i = 0; i < hz; i++)
            {
                remaining *= 1f - TheatreMobileCameraFraming.SmoothingFactor(1f / hz);
            }
            Assert.AreEqual(System.Math.Exp(-12), remaining, 0.00001);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PilotTraversesWithOnePressPerBeat(int hz)
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var pilot = new TheatreActOneQaPilot();
            float dt = 1f / hz;
            double time = 0;
            int presses = 0;
            for (int tick = 0; tick < hz * 12; tick++)
            {
                var cmd = pilot.Decide(new TheatreActOneQaObservation(machine.State, time, TheatreRhythmRoute.X(machine.JumpCount), TheatreRhythmRoute.Top(0), false, true), dt);
                if (cmd.JumpPressed)
                {
                    presses++;
                    Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(time));
                }
                Assert.IsFalse(machine.AdvanceTraversal(time), "Pilot must never omit a required beat");
                time += dt;
                if (machine.JumpCount >= TheatreRhythmRoute.Count - 1) { break; }
            }
            Assert.AreEqual(TheatreRhythmRoute.Count - 1, presses);
            Assert.AreEqual(TheatreRhythmRoute.Count - 1, machine.JumpCount);
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
        }
    }
}
