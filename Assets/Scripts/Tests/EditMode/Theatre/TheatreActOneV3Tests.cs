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
            Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportLanding(0, true));
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportLanding(0, false));
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportLanding(0.2, false));
            Assert.AreEqual(TheatreActOneState.Disturbance, machine.State);
            Assert.IsFalse(machine.TryComplete());
            Assert.IsFalse(machine.AdvanceDisturbance(1.3f));
            Assert.IsTrue(machine.AdvanceDisturbance(0.1f));
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            Assert.AreEqual(1, machine.MusicRestartRevision);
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
            Assert.IsFalse(machine.TryBeginTraversal());
            Assert.IsFalse(machine.AdvanceDisturbance(1.39f));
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
        public void OffbeatAuditLaunchesLateOnlyOnceAcrossCheckpointReset()
        {
            var pilot = new TheatreActOneQaPilot(scenario: "offbeat");
            double beat = TheatreRhythmRules.FlightSeconds;
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(beat * .38), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(beat * .4), 1f / 60f).JumpPressed);
            Assert.AreEqual(TheatreLandingResult.OffBeat, TheatreRhythmRules.ClassifyLanding(new BeatClock(BeatGrid.Official), beat * 1.4, false));
            pilot.Reset();
            Assert.IsTrue(pilot.Decide(Observation(TheatreRhythmRules.FlightSeconds - 0.05), 1f / 60f).JumpPressed);
        }

        [Test]
        public void QaPlansLaunchAheadWithoutChangingPhysicalFlightOrLandingWindow()
        {
            var pilot = new TheatreActOneQaPilot();
            double period = TheatreRhythmRules.FlightSeconds;
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(period - 0.05), 1f / 60f).JumpPressed);
            Assert.AreEqual(BeatGrid.OfficialBeatPeriodSeconds, period);
            Assert.AreEqual(0.150, TheatreRhythmRules.LandingWindowSeconds);
        }

        [Test]
        public void FloorAuditWalksOffWithoutJumpThenRetriesNormally()
        {
            var pilot = new TheatreActOneQaPilot(scenario: "floor");
            TheatreActOneQaCommand command = pilot.Decide(Observation(0), 1f / 60f);
            Assert.AreEqual(1f, command.MoveAxis);
            Assert.IsFalse(command.JumpPressed);
            pilot.Decide(new TheatreActOneQaObservation(TheatreActOneState.Disturbance, 0, 0, 0, true, false), 1f / 60f);
            pilot.Reset();
            Assert.IsTrue(pilot.Decide(Observation(TheatreRhythmRules.FlightSeconds - 0.05), 1f / 60f).JumpPressed);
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
        public void PilotTraversesAtOneBeatPerJump(int hz)
        {
            var pilot = new TheatreActOneQaPilot();
            float dt = 1f / hz;
            float x = TheatreRhythmRoute.X(0);
            double time = 0;
            float air = 0;
            int jumps = 0;
            for (int tick = 0; tick < hz * 12; tick++)
            {
                bool grounded = air <= 0;
                var cmd = pilot.Decide(new TheatreActOneQaObservation(TheatreActOneState.Traversal, time, x, 1.6f, false, grounded), dt);
                if (cmd.JumpPressed)
                {
                    Assert.IsTrue(grounded);
                    jumps++;
                    air = (float)TheatreRhythmRules.FlightSeconds;
                }
                x += cmd.MoveAxis * TheatreRhythmRules.MoveSpeed * dt;
                air -= dt;
                time += dt;
                if (jumps == TheatreRhythmRoute.Count - 1 && air <= 0) { break; }
            }
            Assert.AreEqual(TheatreRhythmRoute.Count - 1, jumps);
            Assert.AreEqual(TheatreRhythmRoute.X(TheatreRhythmRoute.Count - 1), x, 0.2);
        }
    }
}
