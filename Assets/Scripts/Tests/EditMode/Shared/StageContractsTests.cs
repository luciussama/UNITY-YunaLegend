using NUnit.Framework;
using YunaLegend.Arena.Core;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Shared.Core;

namespace YunaLegend.Shared.Tests
{
    [TestFixture]
    public sealed class StageContractsTests
    {
        [Test]
        public void ArenaSimulationAndQaPilot_ImplementSharedStageContracts()
        {
            var arenaSim = new ArenaCombatSimulation(easyMode: false, mobileTouchAssist: false);
            IStageSimulation<ArenaInputState> simulation = arenaSim;
            IStageQaPilot<ArenaCombatSimulation, ArenaInputState> pilot = new ArenaQaPilotAdapter();

            Assert.That(simulation.IsComplete, Is.False);
            Assert.That(simulation.ElapsedSeconds, Is.EqualTo(0f));

            pilot.Reset();
            for (int i = 0; i < 60; i++)
            {
                ArenaInputState input = pilot.Decide(arenaSim, 1f / 60f);
                simulation.Advance(input, 1f / 60f);
            }

            Assert.That(simulation.ElapsedSeconds, Is.GreaterThan(0.9f));

            simulation.Reset();
            Assert.That(simulation.ElapsedSeconds, Is.EqualTo(0f));
            Assert.That(simulation.IsComplete, Is.False);
        }

        [Test]
        public void StageInputSource_CanBeSwappedWithoutChangingSimulationLoop()
        {
            var arenaSim = new ArenaCombatSimulation(easyMode: true, mobileTouchAssist: false);
            IStageSimulation<ArenaInputState> simulation = arenaSim;
            IStageInputSource<ArenaInputState> source = new QaPilotInputSource(arenaSim, new ArenaQaPilotAdapter());

            for (int i = 0; i < 10; i++)
            {
                simulation.Advance(source.Sample(1f / 60f), 1f / 60f);
            }

            Assert.That(simulation.ElapsedSeconds, Is.GreaterThan(0.15f));
        }

        [Test]
        public void DreamWorldSimulationAndQaPilot_ImplementSharedStageContracts()
        {
            var dreamSim = new DreamWorldSimulation(skipOpening: true);
            IStageSimulation<DreamWorldInput> simulation = dreamSim;
            IStageQaPilot<DreamWorldSimulation, DreamWorldInput> pilot = new DreamWorldQaPilotAdapter();

            Assert.That(simulation.IsComplete, Is.False);
            pilot.Reset();
            for (int i = 0; i < 30; i++)
            {
                DreamWorldInput input = pilot.Decide(dreamSim, 1f / 30f);
                simulation.Advance(input, 1f / 30f);
            }

            Assert.That(simulation.ElapsedSeconds, Is.GreaterThan(0.9f));
        }

        [Test]
        public void StageProgressionMap_LinksAllStagesContinuouslyFromStage1ToCity()
        {
            string current = StageProgressionMap.OrderedStages[0];
            int hops = 0;

            while (StageProgressionMap.TryGetNextScene(current, out string next))
            {
                Assert.That(next, Is.Not.Null.And.Not.Empty);
                Assert.That(next, Is.Not.EqualTo(current));
                current = next;
                hops++;
            }

            Assert.That(hops, Is.EqualTo(8), "All 9 stages must form a single continuous 8-hop chain.");
            Assert.That(current, Is.EqualTo("Theatre_Gameplay"));
        }

        private sealed class QaPilotInputSource : IStageInputSource<ArenaInputState>
        {
            private readonly ArenaCombatSimulation simulation;
            private readonly IStageQaPilot<ArenaCombatSimulation, ArenaInputState> pilot;

            public QaPilotInputSource(
                ArenaCombatSimulation simulation,
                IStageQaPilot<ArenaCombatSimulation, ArenaInputState> pilot)
            {
                this.simulation = simulation;
                this.pilot = pilot;
            }

            public ArenaInputState Sample(float dt)
            {
                return pilot.Decide(simulation, dt);
            }
        }
    }
}
