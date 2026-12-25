using NUnit.Framework;
using YunaLegend.Theatre.Core;
namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV3Tests
    {
        [TestCase(-0.200, TheatreLandingResult.OnBeat)]
        [TestCase(0.200, TheatreLandingResult.OnBeat)]
        [TestCase(0.201, TheatreLandingResult.OffBeat)]
        [TestCase(-0.201, TheatreLandingResult.OffBeat)]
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
            machine.ReportJumpLanded();
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(2) + 0.25)); // v4.4: 0,25 fica fora da janela de 200 ms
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
            double beat0 = clock.TimeOfBeat(0);
            Assert.Greater(TheatreRhythmRules.Pulse(clock, beat0, true), TheatreRhythmRules.Pulse(clock, beat0, false));
            Assert.Greater(TheatreRhythmRules.Pulse(clock, beat0, true), TheatreRhythmRules.Pulse(clock, beat0 + TheatreRhythmRules.FlightSeconds / 2, true));
            Assert.Greater(TheatreRhythmRules.RingScale(clock, beat0 + 0.01), TheatreRhythmRules.RingScale(clock, beat0 + TheatreRhythmRules.FlightSeconds - .01));
            Assert.AreEqual(TheatreRhythmRules.FlightSeconds, 2 * TheatreRhythmRules.JumpVelocity / TheatreRhythmRules.Gravity, 0.00001);
        }
        [Test]
        public void DisturbanceCannotBeSkippedByBeginTraversal()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            machine.ReportJumpInput(0);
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
        public void OffbeatAuditPressesAfterStartingOnlyOnceAcrossCheckpointReset()
        {
            var pilot = new TheatreActOneQaPilot(scenario: "offbeat");
            var clock = new BeatClock(BeatGrid.Official);
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(2) + 0.03), 1f / 60f).JumpPressed);
            double early = clock.TimeOfBeat(4) + BeatGrid.OfficialBeatPeriodSeconds * 0.5;
            Assert.IsTrue(pilot.Decide(Observation(early), 1f / 60f).JumpPressed);
            Assert.AreEqual(TheatreLandingResult.OffBeat, TheatreRhythmRules.ClassifyInput(clock, early));
            pilot.Reset();
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(1)), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(2) + 0.03), 1f / 60f).JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(early), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(6) + 0.03), 1f / 60f).JumpPressed);
        }

        [Test]
        public void QaWaitsTwoBeatsThenPressesWithoutChangingFlightOrWindow()
        {
            var pilot = new TheatreActOneQaPilot();
            var clock = new BeatClock(BeatGrid.Official);
            Assert.IsFalse(pilot.Decide(Observation(0), 1f / 60f).JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(1)), 1f / 60f).JumpPressed);
            Assert.IsFalse(pilot.Decide(Observation(clock.TimeOfBeat(2) - 0.05), 1f / 60f).JumpPressed);
            Assert.IsTrue(pilot.Decide(Observation(clock.TimeOfBeat(2) + 0.05), 1f / 60f).JumpPressed);
            Assert.AreEqual(BeatGrid.OfficialBeatPeriodSeconds, TheatreRhythmRules.FlightSeconds);
            Assert.AreEqual(0.200, TheatreRhythmRules.LandingWindowSeconds);
        }

        [Test]
        public void LongWaitDoesNotCauseOmissionFailureAfterAnyLanding()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            var clock = new BeatClock(BeatGrid.Official);
            for (int jump = 0; jump < 3; jump++)
            {
                Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(1000 * (jump + 1))));
                machine.ReportJumpLanded();
                Assert.IsTrue(machine.IsWaiting);
                Assert.IsFalse(machine.AutoWalk);
                Assert.IsFalse(machine.AdvanceTraversal(clock.TimeOfBeat(1000 * (jump + 2))));
                Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            }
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
            // v4.2: o orçamento de tempo escala com a rota longa — o piloto
            // aperta a cada 2 batidas, então 107 pulos ≈ 115 s na grade de
            // 0,5341 s (o teto antigo de 12 s era da rota de 8 apoios).
            int tickBudget = hz * ((int)System.Math.Ceiling(TheatreRhythmRoute.Count * 2 * BeatGrid.OfficialBeatPeriodSeconds * 1.3) + 4);
            for (int tick = 0; tick < tickBudget; tick++)
            {
                var cmd = pilot.Decide(new TheatreActOneQaObservation(machine.State, time, TheatreRhythmRoute.X(machine.JumpCount), TheatreRhythmRoute.Top(0), false, true), dt);
                if (cmd.JumpPressed)
                {
                    presses++;
                    Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(time));
                    machine.ReportJumpLanded();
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
