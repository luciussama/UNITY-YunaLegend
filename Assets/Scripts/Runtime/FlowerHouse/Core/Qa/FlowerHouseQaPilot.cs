using System;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Opt-in deterministic QA Auto-Play pilot for "A Casa de Flores".
    /// Rodada A do refinamento: no Normal a saída exige flores
    /// despertadas (2/3 do total), então o piloto trabalha em duas fases:
    /// (1) coleta — conduz a Yuna às flores ainda em botão acima do piso
    /// de progresso (mesma preferência lateral dela: menor |ΔZ|, depois
    /// distância), deixando-a admirar e pular entre elas até despertar o
    /// mínimo; (2) saída — rota pelo corredor leste ao redor da ilha
    /// central, pela porta antiga e pelo jardim (contornando a fonte
    /// pelo leste) até o portão de treliça. Chamados só com acerto
    /// garantido e cooldown zerado; como o piloto chama no tick em que o
    /// relaxamento expira, ele acerta a janela do bônus rítmico (7,5 s)
    /// naturalmente. No Easy o portão não exige flores e vale só a fase
    /// de saída.
    /// </summary>
    public sealed class FlowerHouseQaPilot : IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame>
    {
        // Correção de colisão (2026-12-20): os canteiros em arco fecham
        // o antigo corredor X ±5.5 ao lado da fonte. A saída sobe pelo
        // caminho central até o vão sul (Z 43.3), segue pelo corredor
        // externo leste (X 9.3 → 11.7 entre móveis e muro) e cruza
        // para o portão ao norte dos canteiros do portão (Z 66.5).
        private static readonly (float X, float Z)[] GuideRoute =
        {
            ( 0.0f,  5.8f),
            ( 6.6f, 11.2f),
            ( 7.8f, 16.5f),
            ( 2.2f, 21.6f),
            ( 0.0f, 25.0f),
            ( 0.0f, 31.0f),
            ( 0.0f, 38.0f),
            ( 0.0f, 43.3f),
            ( 9.3f, 43.3f),
            (11.7f, 52.0f),
            (11.7f, 67.3f),
            ( 0.0f, 67.3f),
            ( 0.0f, 70.0f)
        };

        // Ilha central octogonal: centro (0, 16.45), meia-largura 4.95,
        // meia-profundidade 3.55. Cruzar de lado na faixa da ilha exige
        // contorno pelo sul (Z 11.2), que não eleva o piso de progresso.
        private const float IslandCenterZ = 16.45f;
        private const float IslandHalfWidth = 4.95f;
        private const float SouthCorridorZ = 11.2f;
        private const float CorridorX = 7.8f;

        // Jardim (correção de colisão 2026-12-20): fonte (0, 50.6, meia
        // 4.1) + canteiros em arco (X 5.4–8.8, Z 44.0–58.2) formam uma
        // barreira contínua; o antigo corredor X ±5.5 fechou. Cruzar de
        // lado no jardim exige contorno: pelo vão sul entre os canteiros
        // do terraço e o arco (Z 42.6 — abaixo da face sul expandida
        // dos canteiros, senão a fada para na mesma altura dela e ela
        // não desce para cruzar) quando ela está ao sul da fonte, ou
        // pelo norte — corredor externo X ±11.7 até Z 67.3 (acima da
        // face norte expandida dos canteiros do portão), cruza no
        // centro e desce pelo outro corredor externo — quando está ao
        // norte dela.
        private const float FountainCenterZ = 50.6f;
        private const float GardenBandMinZ = 42.6f;
        private const float GardenSouthGapZ = 42.6f;
        private const float GardenOuterCorridorX = 9.3f;
        private const float GardenWallCorridorX = 12.0f;
        private const float GardenNorthCrossingZ = 67.3f;

        private int _waypointIndex;
        private float _lastGirlX;
        private float _lastGirlZ;
        private float _stuckTimer;
        private float _followStuckTimer;
        private bool _reachedNorthCrossing;
        private bool _detourViaSouth;
        private bool _detourViaGarden;
        private bool _gardenDetourNorth;
        private int _gardenDetourStage;

        public void Reset()
        {
            _waypointIndex = 0;
            _lastGirlX = 0f;
            _lastGirlZ = 0f;
            _stuckTimer = 0f;
            _followStuckTimer = 0f;
            _reachedNorthCrossing = false;
            _detourViaSouth = false;
            _detourViaGarden = false;
            _gardenDetourNorth = false;
            _gardenDetourStage = 0;
        }

        public FlowerHouseInputFrame Decide(FlowerHouseSimulation run, float dt)
        {
            if (run == null || run.IsComplete)
            {
                return default;
            }

            TrackStuck(run, dt);

            bool gathering = run.AwakenedFlowerCount < run.RequiredAwakenedForExit;
            float goalX;
            float goalZ;
            if (gathering)
            {
                (goalX, goalZ) = GatherGoal(run);
            }
            else
            {
                _detourViaSouth = false;
                _detourViaGarden = false;
                _gardenDetourStage = 0;
                (goalX, goalZ) = ExitGoal(run);
            }

            // Direção do caminho a partir da Yuna até o objetivo atual.
            float tx = goalX - run.GirlX;
            float tz = goalZ - run.GirlZ;
            float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
            float dirX = tLen > 0.001f ? tx / tLen : 0f;
            float dirZ = tLen > 0.001f ? tz / tLen : 1f;

            float leash = Math.Min(run.GirlState == GirlHerdingState.FollowingFairy ? 3.2f : 2.6f, tLen);
            float desiredX = run.GirlX + dirX * leash;
            float desiredZ = run.GirlZ + dirZ * leash;

            // Passo lateral anti-canto: seguindo a fada mas sem sair do
            // lugar (face de móvel bem à frente, fada alinhada ao norte
            // ou ao sul dela), a fada voa para o lado do objetivo e um
            // pouco adiante, puxando a Yuna para fora da face; sem isso
            // o componente lateral é quase zero e ela fica empurrando
            // a face até o foco expirar.
            if (run.GirlState == GirlHerdingState.FollowingFairy && run.GirlSpeed < 0.25f && tLen > 1.5f)
            {
                _followStuckTimer += dt;
            }
            else
            {
                _followStuckTimer = 0f;
            }

            if (_followStuckTimer > 0.4f)
            {
                float side = Math.Abs(tx) > 0.3f ? Math.Sign(tx) : (run.GirlX >= 0f ? 1f : -1f);
                desiredX = run.GirlX + side * 3.2f;
                desiredZ = run.GirlZ + Math.Sign(tz) * 1.2f;
            }

            float dx = desiredX - run.FairyX;
            float dz = desiredZ - run.FairyZ;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            float moveX = len > 0.22f ? dx / len : 0f;
            float moveZ = len > 0.22f ? dz / len : 0f;

            // Chama só com acerto garantido (dentro do raio com margem) e
            // cooldown zerado: quando a Yuna está distraída ou quando o
            // foco está a ponto de expirar (renovação no último instante
            // maximiza a distância por ciclo de relaxamento). Não chama
            // enquanto ela admira uma flor ainda em botão: o despertar
            // acontece no início da admiração, mas esperar o estágio
            // subir evita desperdiçar o ciclo se ela acabou de chegar.
            bool admiringUnawakened = run.IsAdmiringFlower
                && run.ActivePoiIndex >= 0
                && run.GetFlowerBloomStage(run.ActivePoiIndex) == 0;
            bool needsCall = !admiringUnawakened
                && (run.GirlState == GirlHerdingState.Distracted
                    || run.FocusRemaining < 0.35f)
                && run.DistanceBetweenFairyAndGirl() <= run.EffectiveCallRadius * 0.85f
                && run.CallCooldownRemaining <= 0f;

            return new FlowerHouseInputFrame(moveX, moveZ, altitudeInput: 0f, callPressed: needsCall);
        }

        // Objetivo da fase de coleta: a flor em botão acima do piso que a
        // própria Yuna preferiria (menor |ΔZ|, depois distância), com
        // preferência por flores do mesmo lado da ilha ou centrais. Se a
        // flor-alvo está do outro lado da ilha, contorna pelo sul.
        private (float X, float Z) GatherGoal(FlowerHouseSimulation run)
        {
            int poiIndex = SelectGatherTarget(run);
            if (poiIndex < 0)
            {
                // Nenhuma flor em botão acima do piso (o piso relaxa no
                // Core quando não há alternativa): segue para a saída e
                // deixa os pulos dela resolverem o restante.
                return ExitGoal(run);
            }

            FlowerPoiSpec poi = run.Layout.FlowerPois[poiIndex];
            if (NeedsIslandDetour(run, poi))
            {
                _detourViaSouth = true;
            }

            if (NeedsGardenDetour(run, poi) && !_detourViaGarden)
            {
                _detourViaGarden = true;
                _gardenDetourNorth = run.GirlZ > FountainCenterZ;
                _gardenDetourStage = 0;
            }

            if (_detourViaSouth)
            {
                float corridorX = poi.X < 0f ? -CorridorX : CorridorX;
                bool reachedCorridor = Math.Abs(run.GirlX - corridorX) <= 2.6f && run.GirlZ <= IslandCenterZ;
                bool onTargetSide = (run.GirlX < 0f) == (poi.X < 0f) || Math.Abs(poi.X) <= IslandHalfWidth;
                if (reachedCorridor || onTargetSide)
                {
                    _detourViaSouth = false;
                }
                else
                {
                    return (corridorX, SouthCorridorZ);
                }
            }

            if (_detourViaGarden)
            {
                bool onTargetSide = (run.GirlX < 0f) == (poi.X < 0f)
                    && Math.Abs(run.GirlX) >= 7.0f;
                if (onTargetSide && _gardenDetourStage >= 2)
                {
                    _detourViaGarden = false;
                    _gardenDetourStage = 0;
                }
                else
                {
                    return GardenDetourGoal(run, poi);
                }
            }

            return (poi.X, poi.Z);
        }

        // Contorno do jardim em estágios. Sul (ela ao sul da fonte):
        // desce ao vão Z 43.3 no corredor externo do lado atual, cruza
        // pelo centro e sobe ao corredor do lado-alvo. Norte (ela ao
        // norte da fonte): sobe pelo corredor externo junto ao muro
        // (X ±11.7) até Z 66.5, cruza pelo centro, desce pelo outro
        // corredor e só então mira a flor.
        private (float X, float Z) GardenDetourGoal(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            float girlSide = run.GirlX < 0f ? -1f : 1f;
            float poiSide = poi.X < 0f ? -1f : 1f;

            if (!_gardenDetourNorth)
            {
                if (_gardenDetourStage == 0)
                {
                    if (Math.Abs(run.GirlZ - GardenSouthGapZ) <= 1.2f)
                    {
                        _gardenDetourStage = 1;
                    }
                    else
                    {
                        return (girlSide * GardenOuterCorridorX, GardenSouthGapZ);
                    }
                }

                if (_gardenDetourStage == 1)
                {
                    if (Math.Abs(run.GirlX) <= 1.4f)
                    {
                        _gardenDetourStage = 2;
                    }
                    else
                    {
                        return (0f, GardenSouthGapZ);
                    }
                }

                return (poiSide * GardenOuterCorridorX, GardenSouthGapZ);
            }

            if (_gardenDetourStage == 0)
            {
                if (run.GirlZ >= GardenNorthCrossingZ - 1.2f)
                {
                    _gardenDetourStage = 1;
                }
                else
                {
                    return (girlSide * GardenWallCorridorX, GardenNorthCrossingZ);
                }
            }

            if (_gardenDetourStage == 1)
            {
                if (Math.Abs(run.GirlX) <= 1.4f)
                {
                    _gardenDetourStage = 2;
                }
                else
                {
                    return (0f, GardenNorthCrossingZ);
                }
            }

            if (_gardenDetourStage == 2)
            {
                if (Math.Abs(run.GirlX - poiSide * GardenWallCorridorX) <= 1.6f)
                {
                    _gardenDetourStage = 3;
                }
                else
                {
                    return (poiSide * GardenWallCorridorX, GardenNorthCrossingZ);
                }
            }

            return (poiSide * GardenWallCorridorX, poi.Z);
        }

        private static int SelectGatherTarget(FlowerHouseSimulation run)
        {
            int bestIndex = FindGatherTarget(run, sameSideOnly: true);
            if (bestIndex < 0)
            {
                bestIndex = FindGatherTarget(run, sameSideOnly: false);
            }

            return bestIndex;
        }

        private static int FindGatherTarget(FlowerHouseSimulation run, bool sameSideOnly)
        {
            int bestIndex = -1;
            float bestAbsDz = float.MaxValue;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < run.Layout.FlowerPois.Count; i++)
            {
                if (run.GetFlowerBloomStage(i) > 0)
                {
                    continue;
                }

                FlowerPoiSpec poi = run.Layout.FlowerPois[i];
                if (poi.Z < run.ProgressFloorZ)
                {
                    continue;
                }

                bool centerPoi = Math.Abs(poi.X) <= IslandHalfWidth + 0.6f;
                bool sameSide = centerPoi || (run.GirlX < 0f) == (poi.X < 0f);
                if (sameSideOnly && !sameSide)
                {
                    continue;
                }

                float dx = poi.X - run.GirlX;
                float dz = poi.Z - run.GirlZ;
                float absDz = Math.Abs(dz);
                float distSq = dx * dx + dz * dz;
                bool better = absDz < bestAbsDz - 1e-4f
                    || (Math.Abs(absDz - bestAbsDz) <= 1e-4f && distSq < bestDistSq - 1e-4f);
                if (better)
                {
                    bestAbsDz = absDz;
                    bestDistSq = distSq;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static bool NeedsIslandDetour(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            bool oppositeSides = (run.GirlX < 0f) != (poi.X < 0f) && Math.Abs(poi.X) > IslandHalfWidth;
            bool girlInIslandBand = run.GirlZ > IslandCenterZ - 5.5f && run.GirlZ < IslandCenterZ + 5.5f;
            bool poiInIslandBand = poi.Z > IslandCenterZ - 5.5f && poi.Z < IslandCenterZ + 5.5f;
            return oppositeSides && girlInIslandBand && poiInIslandBand;
        }

        private static bool NeedsGardenDetour(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            bool oppositeSides = (run.GirlX < 0f) != (poi.X < 0f) && Math.Abs(poi.X) > 3.2f;
            bool girlInGardenBand = run.GirlZ > GardenBandMinZ && run.GirlZ < GardenNorthCrossingZ;
            bool poiInGardenBand = poi.Z > GardenBandMinZ && poi.Z < GardenNorthCrossingZ;
            return oppositeSides && girlInGardenBand && poiInGardenBand;
        }

        // Objetivo da fase de saída: rota fixa pelo corredor leste, com
        // avanço de waypoint quando a Yuna alcança ou passa por ele.
        // Dentro do jardim (Z > 42.6), a saída vai pelo NORTE, pelo
        // corredor externo do lado onde ela está: o piso de progresso
        // dela já está alto, então os saltos laterais entre chamados
        // puxam para as flores do norte — sair pelo vão sul lutava
        // contra os saltos e oscilava sem progresso líquido. Pelo
        // norte, salto e condução apontam para o mesmo lado.
        private (float X, float Z) ExitGoal(FlowerHouseSimulation run)
        {
            if (run.GirlZ >= GardenNorthCrossingZ - 1.2f)
            {
                _reachedNorthCrossing = true;
            }

            if (_reachedNorthCrossing)
            {
                return GuideRoute[GuideRoute.Length - 1];
            }

            if (run.GirlZ > GardenBandMinZ)
            {
                float corridorX = run.GirlX >= 0f ? GardenWallCorridorX : -GardenWallCorridorX;
                if (Math.Abs(run.GirlX) < GardenWallCorridorX - 1.2f)
                {
                    float aheadZ = Math.Min(
                        GardenNorthCrossingZ,
                        Math.Max(FountainCenterZ + 1.4f, run.GirlZ + 2f));
                    return (corridorX, aheadZ);
                }

                return (corridorX, GardenNorthCrossingZ);
            }

            while (_waypointIndex < GuideRoute.Length - 1)
            {
                var wp = GuideRoute[_waypointIndex];
                float gdx = wp.X - run.GirlX;
                float gdz = wp.Z - run.GirlZ;
                float distSq = gdx * gdx + gdz * gdz;
                if (distSq <= 2.6f * 2.6f || (run.GirlZ >= wp.Z + 0.6f && Math.Abs(gdx) <= 3.6f))
                {
                    _waypointIndex++;
                }
                else
                {
                    break;
                }
            }

            return GuideRoute[_waypointIndex];
        }

        // Se a Yuna fica sem se deslocar distraída (ex.: empurrando a face
        // da ilha ou da fonte a caminho de uma flor do outro lado), força
        // o contorno da zona onde ela está na próxima decisão de coleta.
        private void TrackStuck(FlowerHouseSimulation run, float dt)
        {
            float dx = run.GirlX - _lastGirlX;
            float dz = run.GirlZ - _lastGirlZ;
            float movedSq = dx * dx + dz * dz;
            _lastGirlX = run.GirlX;
            _lastGirlZ = run.GirlZ;

            bool tryingToMove = run.GirlState == GirlHerdingState.Distracted && !run.IsAdmiringFlower;
            if (tryingToMove && movedSq < 0.0025f)
            {
                _stuckTimer += dt;
                if (_stuckTimer >= 1.2f)
                {
                    if (run.GirlZ > GardenBandMinZ)
                    {
                        _detourViaGarden = true;
                        _gardenDetourNorth = run.GirlZ > FountainCenterZ;
                        _gardenDetourStage = 0;
                    }
                    else
                    {
                        _detourViaSouth = true;
                    }

                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = 0f;
            }
        }
    }
}
