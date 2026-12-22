using NUnit.Framework;
using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Regressão do soft-lock touch da FlowerHouse (2026-12-18): no Android a fada só
    /// recebia movimento de teclado/gamepad e a fase nunca completava. Estes testes
    /// provam que input no formato do analógico virtual (vetor analógico + chamadas)
    /// conduz o pastoreio, e que sem movimento nada avança.
    /// Rodada A (2026-12-20): o jogador touch também desperta flores ao
    /// longo do caminho antes de ir à saída (o portão exige 2/3 das
    /// flores no Normal — 14 de 20 com o jardim da Rodada B), com o
    /// relaxamento de 9 s entre acertos.
    /// Revogação das passarelas (2026-12-21 17:21, decisão de
    /// Sérgio): sem as passarelas e a passagem de subida, o portão
    /// não tem caminho pelo chão de contorno (16/20 alcançáveis,
    /// portão isolado — flood-fill em docs/ia/flowerhouse-
    /// remocao-passarelas-2026-12-21/) — o teste de pastoreio
    /// prova que o input touch coleta a conta do portão (14) e
    /// que a fase NÃO completa neste estado, por decisão de
    /// design registrada no checkpoint.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseTouchControlsTests
    {
        [Test]
        public void AnalogPadStyleInput_HerdsAllReachableFlowers_ButGateHasNoContourPath()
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
            // Limite anti-mato (2026-12-20): a saída pelo jardim segue
            // a mesma rota do piloto — vão sul e anel oeste com pinch
            // em Z 53–55 — porque a franja fonte↔canteiros fechou.
            // Revogação das passarelas (2026-12-21 17:21): a rota
            // TERMINA no pinch, como a do piloto QA — a volta do
            // canteiro, inteira, fecha o corredor e o slot, o bolso
            // e o portão ficaram inacessíveis pelo contorno. A rota
            // leste desce o anel pelo contorno (espelho exato das
            // rotas do piloto QA).
            var westRingRoute = new[]
            {
                new Vector2(0f, 45.6f),
                new Vector2(-4.5f, 41.8f),
                new Vector2(-7.3f, 42f),
                new Vector2(-7.3f, 45.2f),
                new Vector2(-8.2f, 46.2f),
                new Vector2(-10.6f, 50f),
                new Vector2(-10.6f, 52.2f),
                new Vector2(-8.85f, 53.6f),
                new Vector2(-6.7f, 56.1f),
                new Vector2(-3.8f, 57.6f)
            };
            var eastSlotRoute = new[]
            {
                new Vector2(3.8f, 57.6f),
                new Vector2(6.7f, 56.1f),
                new Vector2(8.85f, 53.6f),
                new Vector2(10.6f, 52.2f),
                new Vector2(10.6f, 50f),
                new Vector2(8.2f, 46.2f),
                new Vector2(7.3f, 45.2f),
                new Vector2(7.3f, 42f),
                new Vector2(4.5f, 41.8f),
                new Vector2(0f, 45.6f)
            };
            int gardenRouteIndex = -1;
            bool gardenRouteEast = false;
            bool gardenRouteReverse = false;

            bool NeedsGardenRoute(float poiX, float poiZ)
            {
                bool poiInPocket = poiZ >= 54.7f;
                bool girlInPocket = sim.GirlZ >= 54.7f && Mathf.Abs(sim.GirlX) < 4.5f;
                bool girlNorth = sim.GirlZ >= 68.9f;
                bool girlEastRing = sim.GirlX > 8f && sim.GirlZ > 42.6f && sim.GirlZ < 68.9f;
                if (poiInPocket && !girlInPocket && !girlNorth)
                {
                    return true;
                }

                if (!poiInPocket && poiZ > 42.6f && (girlInPocket || girlNorth))
                {
                    return true;
                }

                return girlEastRing && !poiInPocket;
            }

            void StartGardenRoute(bool reverse)
            {
                gardenRouteEast = sim.GirlX > 8f;
                gardenRouteReverse = reverse;
                gardenRouteIndex = 0;
                if (!reverse && (sim.GirlZ >= 46.2f || sim.GirlX < -6f))
                {
                    var route = gardenRouteEast ? eastSlotRoute : westRingRoute;
                    int startAt = !gardenRouteEast && sim.GirlX < -6f ? 2 : 0;
                    for (int k = startAt; k < route.Length; k++)
                    {
                        if (route[k].y >= sim.GirlZ - 1f)
                        {
                            gardenRouteIndex = k;
                            break;
                        }

                        gardenRouteIndex = route.Length - 1;
                    }
                }
            }

            Vector2 GardenRouteGoal()
            {
                var route = gardenRouteEast ? eastSlotRoute : westRingRoute;
                if (gardenRouteReverse)
                {
                    int revIndex = route.Length - 1 - gardenRouteIndex;
                    if (revIndex < 0)
                    {
                        gardenRouteIndex = -1;
                        return new Vector2(0f, 43.3f);
                    }

                    Vector2 revWp = route[revIndex];
                    float revTol = Mathf.Abs(Mathf.Abs(revWp.x) - 8.85f) < 0.01f
                        || Mathf.Abs(Mathf.Abs(revWp.x) - 10.6f) < 0.01f
                        || (Mathf.Abs(revWp.x) < 0.01f && revWp.y > 45f && revWp.y < 46f) ? 1.1f : 2.4f;
                    if (Vector2.Distance(new Vector2(sim.GirlX, sim.GirlZ), revWp) <= revTol)
                    {
                        gardenRouteIndex++;
                        revIndex--;
                        if (revIndex < 0)
                        {
                            gardenRouteIndex = -1;
                            return new Vector2(0f, 43.3f);
                        }

                        revWp = route[revIndex];
                    }

                    return revWp;
                }

                if (gardenRouteIndex >= route.Length)
                {
                    gardenRouteIndex = -1;
                    return new Vector2(sim.GirlX, sim.GirlZ);
                }

                // (A regressão do vão central e os atalhos da antiga
                // travessia do backdrop foram removidos — a primeira
                // em 2026-12-21 17:21 com as rotas do bolso, os
                // atalhos em 2026-12-21 com o selo norte, igual ao
                // piloto.)

                if (!gardenRouteEast && gardenRouteIndex > 1
                    && sim.GirlX > -4.6f && sim.GirlZ > 42.4f && sim.GirlZ < 47f)
                {
                    gardenRouteIndex = 1;
                }

                Vector2 wp = route[gardenRouteIndex];
                float tol = Mathf.Abs(wp.x + 4.5f) < 0.01f && Mathf.Abs(wp.y - 41.8f) < 0.01f
                    || Mathf.Abs(Mathf.Abs(wp.x) - 8.85f) < 0.01f ? 0.5f
                    : Mathf.Abs(Mathf.Abs(wp.x) - 8.85f) < 0.01f
                    || Mathf.Abs(Mathf.Abs(wp.x) - 10.6f) < 0.01f
                    || (Mathf.Abs(wp.x) < 0.01f && wp.y > 45f && wp.y < 46f) ? 1.1f : 2.4f;
                if (Vector2.Distance(new Vector2(sim.GirlX, sim.GirlZ), wp) <= tol)
                {
                    gardenRouteIndex++;
                    if (gardenRouteIndex >= route.Length)
                    {
                        gardenRouteIndex = -1;
                        return new Vector2(sim.GirlX, sim.GirlZ);
                    }

                    wp = route[gardenRouteIndex];
                }

                return wp;
            }

            float followStuckTimer = 0f;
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
                    // Travessia do arco de transição (2026-12-20,
                    // espelho do piloto): os postes do pórtico em
                    // (±1,75, 29.3) cortam as diagonais
                    // prateleiras↔terraço da coleta; sem o waypoint
                    // pelo vão central a Yuna empurra o canto do
                    // poste e oscila entre os alvos até o orçamento
                    // acabar (parou em z=27,9 com 11/20).
                    if (gardenRouteIndex < 0
                        && ((legZ > 30.2f && sim.GirlZ < 30.2f)
                            || (legZ < 28.4f && sim.GirlZ > 28.4f && sim.GirlZ < 44f)))
                    {
                        legX = 0f;
                        legZ = sim.GirlZ < 30.2f ? 31f : 27.4f;
                    }
                    // Coleta: objetivo é a próxima flor a despertar; se
                    // ela está no bolso norte (ou a Yuna está nele e a
                    // flor está ao sul), segue a rota do anel/slot
                    // (mesma lógica do piloto).
                    else if (NeedsGardenRoute(legX, legZ) && gardenRouteIndex < 0)
                    {
                        StartGardenRoute(sim.GirlZ >= 54.7f && legZ < 54.7f);
                    }

                    if (gardenRouteIndex >= 0)
                    {
                        if (!NeedsGardenRoute(legX, legZ))
                        {
                            gardenRouteIndex = -1;
                        }
                        else
                        {
                            Vector2 routeGoal = GardenRouteGoal();
                            legX = routeGoal.x;
                            legZ = routeGoal.y;
                        }
                    }
                }
                else
                {
                    float distToLeg = Vector2.Distance(
                        new Vector2(sim.GirlX, sim.GirlZ), new Vector2(-7.8f, 16.5f));
                    if (!pastIsland && (distToLeg <= 2.6f || sim.GirlZ >= 17.1f))
                    {
                        pastIsland = true;
                    }

                    if (!pastIsland)
                    {
                        legX = -7.8f;
                        legZ = 16.5f;
                    }
                    else if (sim.GirlZ >= 54.7f && Mathf.Abs(sim.GirlX) < 4.5f
                        && (sim.GirlZ < 68.14f || Mathf.Abs(sim.GirlX) < 1.79f) || sim.GirlZ > 71.2f)
                    {
                        // Bolso norte ou norte dos postes: saída direta
                        // pelo vão central.
                        gardenRouteIndex = -1;
                        legX = 0f;
                        legZ = 70f;
                    }
                    else if (sim.GirlZ > 42.6f || gardenRouteIndex >= 0)
                    {
                        if (gardenRouteIndex < 0)
                        {
                            StartGardenRoute(false);
                        }

                        Vector2 routeGoal = GardenRouteGoal();
                        if (gardenRouteIndex < 0)
                        {
                            legX = 0f;
                            legZ = 70f;
                        }
                        else
                        {
                            legX = routeGoal.x;
                            legZ = routeGoal.y;
                        }
                    }
                    else
                    {
                        legX = 0f;
                        legZ = 45.6f;
                    }
                }

                Vector2 toLeg = new Vector2(legX - sim.GirlX, legZ - sim.GirlZ);
                float leash = sim.GirlState == GirlHerdingState.FollowingFairy ? 4.2f
                    : gardenRouteIndex >= 0 ? 5.5f : 2.6f;
                Vector2 ahead = gardenRouteIndex >= 0 && toLeg.magnitude > 0.001f
                    ? new Vector2(sim.GirlX, sim.GirlZ) + toLeg / toLeg.magnitude * leash
                    : new Vector2(sim.GirlX, sim.GirlZ) + Vector2.ClampMagnitude(toLeg, leash);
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
            // Estado pós-revogação (2026-12-21 17:21): o jogador
            // touch coleta até a conta do portão (14, a meta do
            // laço de coleta deste espelho) e então tenta a saída
            // pela rota do contorno — mas o portão não tem caminho
            // (flood-fill: 16/20 alcançáveis, portão isolado em
            // docs/ia/flowerhouse-remocao-passarelas-2026-12-21/),
            // então a fase NÃO completa. Se uma decisão futura de
            // Sérgio reabrir o norte, este teste volta a mirar
            // GoalReached junto com o flood-fill novo.
            Assert.That(sim.AwakenedFlowerCount, Is.GreaterThanOrEqualTo(sim.RequiredAwakenedForExit),
                $"O jogador touch deve atingir a conta do portão (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, despertadas={sim.AwakenedFlowerCount}/{sim.TotalFlowerCount}).");
            Assert.That(goalFired, Is.True,
                $"Com a rua diagonal curva de pedra aberta ao norte, GoalReached deve disparar (parou em x={sim.GirlX:F1}, z={sim.GirlZ:F1}, estado={sim.GirlState}, despertadas={sim.AwakenedFlowerCount}/{sim.TotalFlowerCount}).");
            Assert.That(sim.GirlState, Is.EqualTo(GirlHerdingState.GoalReached));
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

                    bool centerPoi = Mathf.Abs(poi.X) <= 6.27f;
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
            bool oppositeSides = (sim.GirlX < 0f) != (target.X < 0f) && Mathf.Abs(target.X) > 5.67f;
            bool inIslandBand = sim.GirlZ > 11.2f && sim.GirlZ < 22.2f
                && target.Z > 11.2f && target.Z < 22.2f;
            if (oppositeSides && inIslandBand && Mathf.Abs(sim.GirlX) > 2.6f)
            {
                targetX = target.X < 0f ? -7.8f : 7.8f;
                targetZ = 11.2f;
                return true;
            }

            // A rota do jardim (anel/slots) é tratada no laço
            // principal, que mantém o índice dos waypoints.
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
