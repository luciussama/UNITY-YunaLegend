using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV41Tests
    {
        private static TheatreActOneMachine Waiting()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            machine.TryBeginTraversal();
            return machine;
        }

        [Test]
        public void WaitingIsSafeWithoutMovementForAnArbitrarilyLongTime()
        {
            var machine = Waiting();
            Assert.IsTrue(machine.IsWaiting);
            Assert.IsFalse(machine.AutoWalk);
            Assert.IsTrue(machine.RouteSupportsEnabled);
            for (int second = 0; second < 600; second++)
            {
                Assert.IsFalse(machine.AdvanceTraversal(second));
            }
            Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportLanding(100, true));
            Assert.AreEqual(TheatreActOneState.Traversal, machine.State);
            Assert.AreEqual(0, machine.JumpCount);
        }

        [TestCase(0.25)]
        [TestCase(-0.25)]
        public void OffbeatWhileWaitingFalls(double offset)
        {
            var machine = Waiting();
            double t = new BeatClock(BeatGrid.Official).TimeOfBeat(9) + offset;
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(t));
            Assert.AreEqual(TheatreActOneState.Falling, machine.State);
            Assert.IsFalse(machine.AutoWalk);
            Assert.AreEqual(0, machine.JumpCount);
        }

        [TestCase(2)]
        [TestCase(19)]
        [TestCase(101)]
        public void EveryLandingReturnsToPermanentSafeWaiting(int firstBeat)
        {
            var machine = Waiting();
            var clock = new BeatClock(BeatGrid.Official);
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(firstBeat) + 0.03));
            Assert.IsTrue(machine.TraversalStarted);
            Assert.IsFalse(machine.AutoWalk);
            Assert.IsTrue(machine.JumpInProgress);
            Assert.AreEqual(1, machine.JumpCount);
            Assert.AreEqual(firstBeat, machine.FirstInputBeatIndex);
            Assert.AreEqual(firstBeat + 1, machine.RequiredBeatIndex);
            Assert.IsFalse(machine.AdvanceTraversal(clock.TimeOfBeat(firstBeat + 1) + 0.250)); // v4.4: fora da janela de 200 ms
            Assert.IsFalse(machine.AdvanceTraversal(clock.TimeOfBeat(firstBeat + 100)));
            Assert.AreEqual(TheatreLandingResult.Ignored, machine.ReportJumpInput(clock.TimeOfBeat(firstBeat + 2)));
            machine.ReportJumpLanded();
            Assert.IsTrue(machine.IsWaiting);
            Assert.IsFalse(machine.JumpInProgress);
            Assert.AreEqual(TheatreLandingResult.OnBeat, machine.ReportJumpInput(clock.TimeOfBeat(firstBeat + 101)));
            Assert.AreEqual(2, machine.JumpCount);
        }

        [Test]
        public void OffbeatDuringFlightStillFalls()
        {
            var machine = Waiting();
            var clock = new BeatClock(BeatGrid.Official);
            machine.ReportJumpInput(clock.TimeOfBeat(4));
            Assert.IsTrue(machine.JumpInProgress);
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(4) + 0.25)); // v4.4: fora da janela de 200 ms
            Assert.AreEqual(TheatreActOneState.Falling, machine.State);
        }

        [Test]
        public void RespawnReturnsToSafeWaitingWithoutRepeatingTheOpening()
        {
            var machine = Waiting();
            var clock = new BeatClock(BeatGrid.Official);
            machine.ReportJumpInput(clock.TimeOfBeat(4));
            machine.ReportJumpLanded();
            Assert.AreEqual(TheatreLandingResult.OffBeat, machine.ReportJumpInput(clock.TimeOfBeat(5) - 0.25)); // v4.4: fora da janela de 200 ms
            Assert.IsFalse(machine.RouteSupportsEnabled, "A real fall must pass through the suspended supports");
            Assert.IsTrue(machine.ReportStageFloor());
            Assert.IsTrue(machine.RouteSupportsEnabled);
            Assert.IsTrue(machine.AdvanceDisturbance(TheatreRhythmRules.DisturbanceSeconds));
            Assert.IsTrue(machine.IsWaiting);
            Assert.IsFalse(machine.AutoWalk);
            Assert.AreEqual(0, machine.JumpCount);
            Assert.AreEqual(-1, machine.FirstInputBeatIndex);
            Assert.AreEqual(1, machine.MusicRestartRevision);
            Assert.IsFalse(machine.AdvanceTraversal(999));
        }

        [TestCase(1280f, 720f)]
        [TestCase(390f, 844f)]
        [TestCase(844f, 390f)]
        [TestCase(2560f, 1080f)]
        public void CloseCameraFitsTheNextSupportWithoutExceedingSixPointFiveAhead(float width, float height)
        {
            float aspect = width / height;
            float ahead = TheatreMobileCameraFraming.TraversalAhead(aspect);
            Assert.LessOrEqual(ahead, TheatreMobileCameraFraming.MaximumTraversalAhead);
            float start = TheatreRhythmRoute.FirstJumpX;
            for (int i = 1; i < TheatreRhythmRoute.Count; i++)
            {
                float required = TheatreRhythmRoute.X(i) + TheatreRhythmRoute.SupportWidth(i) * 0.5f - start;
                Assert.GreaterOrEqual(ahead, required + 0.1f);
                start = TheatreRhythmRoute.X(i);
            }
            Assert.AreEqual(1f, TheatreMobileCameraFraming.ApproachProgress(TheatreMobileCameraFraming.ApproachSeconds));
            Assert.AreEqual(0f, TheatreMobileCameraFraming.ApproachProgress(0));
        }

        [Test]
        public void WaitingPositionPreservesOneBeatFlightToTheFirstSuspendedSupport()
        {
            Assert.AreEqual(TheatreRhythmRules.MoveSpeed * TheatreRhythmRules.FlightSeconds,
                TheatreRhythmRoute.X(1) - TheatreRhythmRoute.FirstJumpX, 0.00001);
            Assert.Less(TheatreRhythmRoute.FirstJumpX, TheatreRhythmRoute.X(0) + TheatreRhythmRoute.SupportWidth(0) * 0.5f);
        }
    }
}
