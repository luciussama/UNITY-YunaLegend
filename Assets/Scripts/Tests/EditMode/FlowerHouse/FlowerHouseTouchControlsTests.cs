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
    /// Rodada A (2026-12-20): o jogador touch também desperta flores ao
    /// longo do caminho antes de ir à saída (o portão exige 2/3 das
    /// flores no Normal — 14 de 20 com o jardim da Rodada B), com o
    /// relaxamento de 9 s entre acertos.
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
            // Orçamento da Rodada B (21600 ticks = 1080 s): no Normal o
            // chamado que acerta consome 9 s de relaxamento (7,5 s com o
            // bônus rítmico) e o jogador primeiro desperta 14 das 20
            // flores (jardim incluso) para o portão de saída abrir,
            // então o pastoreio leva vários ciclos de coleta antes da
            // rota final pelo jardim.
            bool pastIsland = false;
            bool pastFountain = false;
            for (int i = 0; i < 21600 && !goalFired; i++)
            {
                if (sim.GirlState == GirlHerdingState.FollowingFairy)
                {
                    sawFollowing = true;
                }

                // Jogador touch: enquanto o portão não abre, conduz a
                // Yuna à flor em botão mais próxima acima do piso de
                // progresso (ela admira e pula entre flores sozinha);
                // depois contorna a ilha central pelo corredor leste e
                // a fonte do jardim pelo corredor leste (um jogador de
                // verdade desvia dos móveis; mirar direto na saída
                // prenderia a Yuna na face sul da ilha ou da fonte). A
                // fada voa logo à frente da Yuna no caminho — estacionar
                // num ponto faria o foco expirar. Distraída, a fada
                // espera à frente e chama quando o cooldown zera, sem
                // interromper a admiração de uma flor ainda em botão.
                float legX;
                float legZ;
                if (sim.AwakenedFlowerCount < sim.RequiredAwakenedForExit
                    && TryFindGatherTarget(sim, out legX, out legZ))
                {
                    // Coleta: objetivo é a próxima flor a despertar.
                }
                else
                {
                    float distToLeg = Vector2.Distance(
                        new Vector2(sim.GirlX, sim.GirlZ), new Vector2(7.8f, 16.5f));
                    if (!pastIsland && (distToLeg <= 2.6f || sim.GirlZ >= 17.1f))
                    {
                        pastIsland = true;
                    }

                    float distToFountainLeg = Vector2.Distance(
                        new Vector2(sim.GirlX, sim.GirlZ), new Vector2(5.8f, 52f));
                    if (!pastFountain && (distToFountainLeg <= 2.6f || sim.GirlZ >= 54.5f))
                    {
                        pastFountain = true;
                    }

                    if (!pastIsland)
                    {
                        legX = 7.8f;
                        legZ = 16.5f;
                    }
                    else if (!pastFountain)
                    {
                        legX = 5.8f;
                        legZ = 52f;
                    }
                    else
                    {
                        legX = layout.ExitX;
                        legZ = layout.ExitZ;
                    }
                }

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
                bool admiringUnawakened = sim.IsAdmiringFlower
                    && sim.ActivePoiIndex >= 0
                    && sim.GetFlowerBloomStage(sim.ActivePoiIndex) == 0;
                bool call = sim.GirlState != GirlHerdingState.FollowingFairy
                    && !admiringUnawakened
                    && distToGirl < sim.EffectiveCallRadius * 0.85f
                    && sim.CallCooldownRemaining <= 0f;

                sim.Advance(new FlowerHouseInputFrame(pad.x, pad.y, 0f, call), dt);
            }

            Assert.That(sawFollowing, Is.True,
                "Com chamada touch a Yuna deve entrar em FollowingFairy.");
            Assert.That(goalFired, Is.True,
                $"Input analógico touch deve completar o pastoreio até a porta de saída (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, despertadas={sim.AwakenedFlowerCount}/{sim.TotalFlowerCount}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
            Assert.That(sim.AwakenedFlowerCount, Is.GreaterThanOrEqualTo(sim.RequiredAwakenedForExit),
                "O jogador touch desperta flores suficientes antes de concluir (portão da Rodada A).");
        }

        // Próxima flor a despertar: em botão, acima do piso de progresso,
        // com a mesma preferência lateral da Yuna (menor |ΔZ|, depois
        // distância) e preferência pelo mesmo lado da ilha central. Se a
        // flor-alvo está do outro lado da ilha, o objetivo imediato é o
        // contorno pelo sul (Z 11,2), que não eleva o piso.
        private static bool TryFindGatherTarget(FlowerHouseSimulation sim, out float targetX, out float targetZ)
        {
            int bestIndex = -1;
            float bestAbsDz = float.MaxValue;
            float bestDistSq = float.MaxValue;
            for (int pass = 0; pass < 2 && bestIndex < 0; pass++)
            {
                for (int i = 0; i < sim.Layout.FlowerPois.Count; i++)
                {
                    if (sim.GetFlowerBloomStage(i) > 0)
                    {
                        continue;
                    }

                    FlowerPoiSpec poi = sim.Layout.FlowerPois[i];
                    if (poi.Z < sim.ProgressFloorZ)
                    {
                        continue;
                    }

                    bool centerPoi = Mathf.Abs(poi.X) <= 5.55f;
                    bool sameSide = centerPoi || (sim.GirlX < 0f) == (poi.X < 0f);
                    if (pass == 0 && !sameSide)
                    {
                        continue;
                    }

                    float dx = poi.X - sim.GirlX;
                    float dz = poi.Z - sim.GirlZ;
                    float absDz = Mathf.Abs(dz);
                    float distSq = dx * dx + dz * dz;
                    bool better = absDz < bestAbsDz - 1e-4f
                        || (Mathf.Abs(absDz - bestAbsDz) <= 1e-4f && distSq < bestDistSq - 1e-4f);
                    if (better)
                    {
                        bestAbsDz = absDz;
                        bestDistSq = distSq;
                        bestIndex = i;
                    }
                }
            }

            if (bestIndex < 0)
            {
                targetX = 0f;
                targetZ = 0f;
                return false;
            }

            FlowerPoiSpec target = sim.Layout.FlowerPois[bestIndex];
            bool oppositeSides = (sim.GirlX < 0f) != (target.X < 0f) && Mathf.Abs(target.X) > 4.95f;
            bool inIslandBand = sim.GirlZ > 10.95f && sim.GirlZ < 21.95f
                && target.Z > 10.95f && target.Z < 21.95f;
            if (oppositeSides && inIslandBand && Mathf.Abs(sim.GirlX) > 2.6f)
            {
                targetX = target.X < 0f ? -7.8f : 7.8f;
                targetZ = 11.2f;
                return true;
            }

            // Rodada B: mesmo contorno ao redor da fonte do jardim
            // (centro Z 50.6, meia-largura 3.8) por X ±5.5, ao sul dela.
            bool oppositeFountainSides = (sim.GirlX < 0f) != (target.X < 0f) && Mathf.Abs(target.X) > 3.8f;
            bool inFountainBand = sim.GirlZ > 45.1f && sim.GirlZ < 56.1f
                && target.Z > 45.1f && target.Z < 56.1f;
            if (oppositeFountainSides && inFountainBand && Mathf.Abs(sim.GirlX) > 2.6f)
            {
                targetX = target.X < 0f ? -5.5f : 5.5f;
                targetZ = 45.2f;
                return true;
            }

            targetX = target.X;
            targetZ = target.Z;
            return true;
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
