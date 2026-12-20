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
            // Correção de colisão (2026-12-20): a saída pelo jardim segue
            // a mesma rota do piloto — vão sul Z 43.3, corredor externo
            // leste X 9.3→11.7 e travessia norte Z 66.5 — porque os
            // canteiros em arco fecharam o antigo corredor X ±5.5.
            var exitRoute = new[]
            {
                new Vector2(0f, 43.3f),
                new Vector2(9.3f, 43.3f),
                new Vector2(11.7f, 52f),
                new Vector2(11.7f, 67.3f),
                new Vector2(0f, 67.3f),
                new Vector2(layout.ExitX, layout.ExitZ)
            };
            int exitWaypoint = 0;
            bool reachedNorthCrossing = false;
            float followStuckTimer = 0f;
            int gardenDetourStage = -1;
            bool gardenDetourNorth = false;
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
                    // Coleta: objetivo é a próxima flor a despertar, com
                    // contorno do jardim quando ela está do outro lado
                    // da barreira fonte+canteiros (mesma lógica do
                    // piloto: vão sul Z 43.3 ou travessia norte Z 66.5).
                    bool oppositeGardenSides = (sim.GirlX < 0f) != (legX < 0f)
                        && Mathf.Abs(legX) > 3.2f
                        && sim.GirlZ > 42.6f && sim.GirlZ < 67.3f
                        && legZ > 42.6f && legZ < 67.3f;
                    if (oppositeGardenSides && gardenDetourStage < 0)
                    {
                        gardenDetourStage = 0;
                        gardenDetourNorth = sim.GirlZ > 50.6f;
                    }

                    if (gardenDetourStage >= 0)
                    {
                        float girlSide = sim.GirlX < 0f ? -1f : 1f;
                        float poiSide = legX < 0f ? -1f : 1f;
                        bool crossed = (sim.GirlX < 0f) == (legX < 0f)
                            && Mathf.Abs(sim.GirlX) >= 7f && gardenDetourStage >= 2;
                        if (crossed)
                        {
                            gardenDetourStage = -1;
                        }
                        else if (!gardenDetourNorth)
                        {
                            if (gardenDetourStage == 0 && Mathf.Abs(sim.GirlZ - 42.6f) <= 1.2f)
                            {
                                gardenDetourStage = 1;
                            }
                            else if (gardenDetourStage == 1 && Mathf.Abs(sim.GirlX) <= 1.4f)
                            {
                                gardenDetourStage = 2;
                            }

                            legX = gardenDetourStage == 0 ? girlSide * 9.3f
                                : gardenDetourStage == 1 ? 0f : poiSide * 9.3f;
                            legZ = 42.6f;
                        }
                        else
                        {
                            if (gardenDetourStage == 0 && sim.GirlZ >= 65.3f)
                            {
                                gardenDetourStage = 1;
                            }
                            else if (gardenDetourStage == 1 && Mathf.Abs(sim.GirlX) <= 1.4f)
                            {
                                gardenDetourStage = 2;
                            }
                            else if (gardenDetourStage == 2
                                && Mathf.Abs(sim.GirlX - poiSide * 11.7f) <= 1.6f)
                            {
                                gardenDetourStage = 3;
                            }

                            if (gardenDetourStage == 0)
                            {
                                legX = girlSide * 11.7f;
                                legZ = 67.3f;
                            }
                            else if (gardenDetourStage == 1)
                            {
                                legX = 0f;
                                legZ = 67.3f;
                            }
                            else if (gardenDetourStage == 2)
                            {
                                legX = poiSide * 11.7f;
                                legZ = 67.3f;
                            }
                            else
                            {
                                legX = poiSide * 11.7f;
                            }
                        }
                    }
                }
                else
                {
                    gardenDetourStage = -1;
                    float distToLeg = Vector2.Distance(
                        new Vector2(sim.GirlX, sim.GirlZ), new Vector2(7.8f, 16.5f));
                    if (!pastIsland && (distToLeg <= 2.6f || sim.GirlZ >= 17.1f))
                    {
                        pastIsland = true;
                    }

                    if (!pastIsland)
                    {
                        legX = 7.8f;
                        legZ = 16.5f;
                    }
                    else if (sim.GirlZ > 42.6f)
                    {
                        // Dentro do jardim, a saída vai pelo norte pelo
                        // corredor externo do lado onde ela está (mesma
                        // lógica do piloto: os saltos laterais puxam
                        // para o norte, sair pelo sul oscilava).
                        if (sim.GirlZ >= 66.1f)
                        {
                            reachedNorthCrossing = true;
                        }

                        if (reachedNorthCrossing)
                        {
                            legX = 0f;
                            legZ = 70f;
                        }
                        else
                        {
                            legX = sim.GirlX >= 0f ? 12f : -12f;
                            legZ = Mathf.Abs(sim.GirlX) < 10.5f
                                ? Mathf.Min(67.3f, Mathf.Max(52f, sim.GirlZ + 2f))
                                : 67.3f;
                        }
                    }
                    else
                    {
                        while (exitWaypoint < exitRoute.Length - 1)
                        {
                            Vector2 wp = exitRoute[exitWaypoint];
                            float wpDist = Vector2.Distance(
                                new Vector2(sim.GirlX, sim.GirlZ), wp);
                            if (wpDist <= 2.6f
                                || (sim.GirlZ >= wp.y + 0.6f && Mathf.Abs(wp.x - sim.GirlX) <= 3.6f))
                            {
                                exitWaypoint++;
                            }
                            else
                            {
                                break;
                            }
                        }

                        legX = exitRoute[exitWaypoint].x;
                        legZ = exitRoute[exitWaypoint].y;
                    }
                }

                Vector2 toLeg = new Vector2(legX - sim.GirlX, legZ - sim.GirlZ);
                float leash = sim.GirlState == GirlHerdingState.FollowingFairy ? 3.2f : 2.6f;
                Vector2 ahead = new Vector2(sim.GirlX, sim.GirlZ) + Vector2.ClampMagnitude(toLeg, leash);
                float targetX = ahead.x;
                float targetZ = ahead.y;

                // Passo lateral anti-canto (mesma lógica do piloto):
                // seguindo mas sem sair do lugar diante de uma face, a
                // fada voa para o lado do objetivo para puxá-la para
                // fora da face.
                if (sim.GirlState == GirlHerdingState.FollowingFairy && sim.GirlSpeed < 0.25f && toLeg.magnitude > 1.5f)
                {
                    followStuckTimer += dt;
                }
                else
                {
                    followStuckTimer = 0f;
                }

                if (followStuckTimer > 0.4f)
                {
                    float side = Mathf.Abs(toLeg.x) > 0.3f ? (toLeg.x >= 0f ? 1f : -1f) : (sim.GirlX >= 0f ? 1f : -1f);
                    targetX = sim.GirlX + side * 3.2f;
                    targetZ = sim.GirlZ + (toLeg.y >= 0f ? 1.2f : -1.2f);
                }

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
                bool call = (sim.GirlState != GirlHerdingState.FollowingFairy || sim.FocusRemaining < 0.35f)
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

            // O contorno do jardim (fonte + canteiros em arco) é tratado
            // no laço principal, que mantém o estágio da travessia.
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
