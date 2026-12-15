using NUnit.Framework;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Tests
{
    public sealed class DreamWorldNarrativeCommandQaPilotTests
    {
        [TestCase(30, false)]
        [TestCase(60, false)]
        [TestCase(120, false)]
        [TestCase(30, true)]
        [TestCase(60, true)]
        [TestCase(120, true)]
        public void NaturalStrikeCanBeRetriedByASeparateConfirmAtStrikeOrGameOver(int hz, bool waitForGameOver)
        {
            var audit = new DreamWorldNarrativeCommandQaPilot();
            var simulation = new DreamWorldSimulation(false, true, audit.InitialCheckpointIndex);
            float spawnX = simulation.X;
            bool struck = false;
            bool sentConfirm = false;
            float dt = 1f / hz;
            for (int i = 0; i < hz * 15 && !audit.Complete; i++)
            {
                DreamWorldInput input = audit.Read(simulation);
                Assert.That(input.AdvancePressed || input.ConfirmPressed, Is.False,
                    "Audit pilot never supplies the hardware command under test.");
                struck |= simulation.CockroachStrikeCount > 0;
                bool ready = waitForGameOver
                    ? simulation.Phase == DreamWorldPhase.GameOver && simulation.PhaseTimer > 0.5f
                    : simulation.Phase == DreamWorldPhase.CockroachAttack && simulation.CockroachStrikeCount > 0;
                if (ready && !sentConfirm)
                {
                    input = new DreamWorldInput(0f, 0f, false, advancePressed: false, confirmPressed: true);
                    sentConfirm = true;
                }
                simulation.Step(input, dt);
            }
            Assert.That(struck && sentConfirm && audit.Complete, Is.True);
            Assert.That(simulation.Phase, Is.EqualTo(DreamWorldPhase.Grounded));
            Assert.That(simulation.X, Is.EqualTo(spawnX).Within(0.1f));
            Assert.That(simulation.CockroachStrikeCount, Is.EqualTo(0));
        }
    }
}
