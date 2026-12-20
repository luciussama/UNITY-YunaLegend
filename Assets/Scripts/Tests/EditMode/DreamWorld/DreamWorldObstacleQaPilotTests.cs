using System;
using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldObstacleQaPilotTests
    {
        [TestCase("webs", 2)]
        [TestCase("glide", 3)]
        [TestCase("shelters", 4)]
        [TestCase("thorn-contact", 3)]
        public void ScenariosUseExistingCheckpoints(string scenario, int checkpoint)
        {
            Assert.That(new DreamWorldObstacleQaPilot(scenario).InitialCheckpointIndex, Is.EqualTo(checkpoint));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("teleport")]
        public void UnknownScenariosAreRejected(string scenario)
        {
            Assert.Throws<ArgumentException>(() => new DreamWorldObstacleQaPilot(scenario));
        }

        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(120, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        [TestCase(120, true)]
        public void PositiveRoutesFinishWithoutFallsOrCockroachStrikes(int hz, bool easy)
        {
            foreach (string scenario in new[] { "webs", "glide", "shelters" })
            {
                var pilot = new DreamWorldObstacleQaPilot(scenario);
                var sim = new DreamWorldSimulation(easy, true, pilot.InitialCheckpointIndex);
                Run(pilot, sim, hz);
                Assert.That(pilot.Failed, Is.False, scenario + ": " + pilot.FailureReason + " X=" + sim.X);
                Assert.That(pilot.Complete, Is.True, scenario + " timed out at X=" + sim.X + " phase=" + sim.Phase);
                Assert.That(sim.Falls, Is.Zero);
                Assert.That(sim.CockroachStrikeCount, Is.Zero);
                Assert.That(pilot.Read(sim).JumpPressed, Is.False);
            }
        }

        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(120, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        [TestCase(120, true)]
        public void NegativeRouteHitsTheFirstThornRatherThanTheCorridorEscapeLimit(int hz, bool easy)
        {
            var pilot = new DreamWorldObstacleQaPilot("thorn-contact");
            var sim = new DreamWorldSimulation(easy, true, pilot.InitialCheckpointIndex);
            Run(pilot, sim, hz);
            Assert.That(pilot.Failed, Is.False);
            Assert.That(pilot.Complete, Is.True);
            Assert.That(sim.Falls, Is.EqualTo(1));
            Assert.That(sim.Phase, Is.EqualTo(DreamWorldPhase.GlideFalling));
            Assert.That(Math.Abs(sim.X - sim.Layout.Thorns[0].X), Is.LessThan(50f));
            Assert.That(Math.Abs(sim.GliderCenterY - sim.Layout.CorridorCenterAt(sim.X)),
                Is.LessThan(DreamWorldConfig.CorridorEscapeDistance));
        }

        private static void Run(DreamWorldObstacleQaPilot pilot, DreamWorldSimulation sim, int hz)
        {
            for (int i = 0; i < hz * 180 && !pilot.Complete && !pilot.Failed; i++)
            {
                DreamWorldInput input = pilot.Read(sim);
                if (!pilot.Complete && !pilot.Failed)
                {
                    sim.Step(input, 1f / hz);
                }
            }
        }
    }
}
