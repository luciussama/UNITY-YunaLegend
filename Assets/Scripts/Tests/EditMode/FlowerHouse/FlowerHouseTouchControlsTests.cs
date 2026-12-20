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
            // Orçamento ampliado na rodada 2 (era 3600 ticks = 180 s): no
            // Normal o chamado que acerta consome 20 s de cooldown e a Yuna
            // se distrai em qualquer flor, então o pastoreio leva vários ciclos.
            bool pastIsland = false;
            for (int i = 0; i < 7200 && !goalFired; i++)
            {
                if (sim.GirlState == GirlHerdingState.FollowingFairy)
                {
                    sawFollowing = true;
                }

                // Jogador touch: contorna a ilha central pelo corredor leste
                // (um jogador de verdade desvia dos móveis; mirar direto na
                // saída prenderia a Yuna na face sul da ilha) e mantém a fada
                // voando logo à frente da Yuna no caminho — estacionar num
                // ponto faria o foco expirar e ela voltar à flor vizinha.
                // Distraída, a fada espera à frente e chama quando o
                // cooldown zera.
                float distToLeg = Vector2.Distance(
                    new Vector2(sim.GirlX, sim.GirlZ), new Vector2(7.8f, 16.5f));
                if (!pastIsland && (distToLeg <= 2.6f || sim.GirlZ >= 17.1f))
                {
                    pastIsland = true;
                }

                float legX = pastIsland ? layout.ExitX : 7.8f;
                float legZ = pastIsland ? layout.ExitZ : 16.5f;
                Vector2 toLeg = new Vector2(legX - sim.GirlX, legZ - sim.GirlZ);
                float leash = sim.GirlState == GirlHerdingState.FollowingFairy ? 3.2f : 2.6f;
                Vector2 ahead = new Vector2(sim.GirlX, sim.GirlZ) + Vector2.ClampMagnitude(toLeg, leash);
                float targetX = ahead.x;
                float targetZ = ahead.y;

                Vector2 toTarget = new Vector2(targetX - sim.FairyX, targetZ - sim.FairyZ);
                Vector2 pad = Vector2.ClampMagnitude(toTarget / 2f, 1f);
                if (pad.magnitude < 0.18f)
                {
                    pad = Vector2.zero;
                }

                float distToGirl = Vector2.Distance(
                    new Vector2(sim.FairyX, sim.FairyZ), new Vector2(sim.GirlX, sim.GirlZ));
                bool call = sim.GirlState != GirlHerdingState.FollowingFairy
                    && distToGirl < sim.EffectiveCallRadius * 0.85f
                    && sim.CallCooldownRemaining <= 0f;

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
