using NUnit.Framework;
using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Regressão do soft-lock touch da FlowerHouse (2026-12-18): no Android a fada só
    /// recebia movimento de teclado/gamepad e a fase nunca completava. Estes testes
    /// provam que input no formato do analógico virtual (vetor analógico + chamadas)
    /// completa o pastoreio até GoalReached, e que sem movimento nada avança.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseTouchControlsTests
    {
        [Test]
        public void AnalogPadStyleInput_CompletesHerding_ToGoalReached()
        {
            var layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);
            bool goalFired = false;
            bool sawFollowing = false;
            sim.GoalReached += () => goalFired = true;

            const float dt = 0.05f;
            float callTimer = 0f;
            for (int i = 0; i < 3600 && !goalFired; i++)
            {
                if (sim.GirlState == GirlHerdingState.FollowingFairy)
                {
                    sawFollowing = true;
                }

                // Jogador touch: analógico aponta para a Yuna até ela seguir;
                // depois aponta para a porta de saída, chamando quando ela se distrai.
                float targetX = sim.GirlState == GirlHerdingState.FollowingFairy ? layout.ExitX : sim.GirlX;
                float targetZ = sim.GirlState == GirlHerdingState.FollowingFairy ? layout.ExitZ : sim.GirlZ;
                Vector2 toTarget = new Vector2(targetX - sim.FairyX, targetZ - sim.FairyZ);
                Vector2 pad = Vector2.ClampMagnitude(toTarget / 2f, 1f);
                if (pad.magnitude < 0.18f)
                {
                    pad = Vector2.zero;
                }

                callTimer -= dt;
                float distToGirl = Vector2.Distance(
                    new Vector2(sim.FairyX, sim.FairyZ), new Vector2(sim.GirlX, sim.GirlZ));
                bool call = sim.GirlState != GirlHerdingState.FollowingFairy
                    && distToGirl < FlowerHouseSimulation.CallRadius * 0.85f
                    && callTimer <= 0f;
                if (call)
                {
                    callTimer = 1.5f;
                }

                sim.Advance(new FlowerHouseInputFrame(pad.x, pad.y, 0f, call), dt);
            }

            Assert.That(sawFollowing, Is.True,
                "Com chamada touch a Yuna deve entrar em FollowingFairy.");
            Assert.That(goalFired, Is.True,
                "Input analógico touch deve completar o pastoreio até a porta de saída.");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
        }

        [Test]
        public void ZeroMovementInput_NeverReachesGoal()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            bool goalFired = false;
            sim.GoalReached += () => goalFired = true;

            const float dt = 0.05f;
            for (int i = 0; i < 2400; i++)
            {
                sim.Advance(new FlowerHouseInputFrame(0f, 0f, 0f, callPressed: i % 40 == 0), dt);
            }

            Assert.That(goalFired, Is.False,
                "Sem movimento da fada a saída nunca é alcançada (o defeito era a ausência do caminho touch).");
            Assert.That(sim.TotalCallsCount, Is.GreaterThan(0),
                "As chamadas registram; o que faltava era o movimento.");
        }
    }
}
