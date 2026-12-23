using NUnit.Framework;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreQaPilotTests
    {
        [Test]
        public void Pilot_DrivesActOneToCompletion()
        {
            var pilot = new TheatreQaPilot();

            Assert.That(pilot.DriveActOne(), Is.True, pilot.Failure);
            Assert.That(pilot.IsVerified, Is.True);
            Assert.That(pilot.Failure, Is.Empty);
            Assert.That(pilot.State, Is.EqualTo(TheatreActOneState.ActComplete));
        }

        [Test]
        public void Pilot_VerifiesEveryTraversalBar()
        {
            var pilot = new TheatreQaPilot();

            Assert.That(pilot.DriveActOne(), Is.True, pilot.Failure);
            Assert.That(pilot.VerifiedSteps,
                Is.GreaterThanOrEqualTo(TheatreActOneCheckpoints.TraversalBars));
        }

        [Test]
        public void Pilot_RefusesOutOfOrderTransitions()
        {
            var pilot = new TheatreQaPilot();

            Assert.That(pilot.ProbeOutOfOrderRefused(), Is.True, pilot.Failure);
        }

        [Test]
        public void Pilot_ReportsFailureWhenMachineStartsMidAct()
        {
            var machine = new TheatreActOneMachine();
            machine.TryStartMusic();
            var pilot = new TheatreQaPilot(machine, new BeatClock(BeatGrid.Official));

            Assert.That(pilot.DriveActOne(), Is.False);
            Assert.That(pilot.Failure, Is.Not.Empty);
            Assert.That(pilot.IsVerified, Is.False);
        }

        [Test]
        public void Pilot_TraversalEndsOnCheckpointBar()
        {
            var clock = new BeatClock(BeatGrid.Official);
            double endTime = clock.TimeOfBar(TheatreActOneCheckpoints.TraversalBars);

            Assert.That(clock.BarIndexAt(endTime),
                Is.EqualTo(TheatreActOneCheckpoints.End.BarIndex));
            Assert.That(clock.BeatIndexAt(endTime),
                Is.EqualTo(TheatreActOneCheckpoints.TraversalBars * BeatGrid.OfficialBeatsPerBar));
        }
    }
}
