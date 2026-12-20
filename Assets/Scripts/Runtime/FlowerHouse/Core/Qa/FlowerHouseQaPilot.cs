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
        private static readonly (float X, float Z)[] GuideRoute =
        {
            ( 0.0f,  5.8f),
            ( 6.6f, 11.2f),
            ( 7.8f, 16.5f),
            ( 2.2f, 21.6f),
            ( 0.0f, 25.0f),
            ( 0.0f, 31.0f),
            ( 0.0f, 38.0f),
            ( 5.8f, 44.0f),
            ( 5.8f, 52.0f),
            ( 0.0f, 60.0f),
            ( 0.0f, 70.0f)
        };

        // Ilha central octogonal: centro (0, 16.45), meia-largura 4.95,
        // meia-profundidade 3.55. Cruzar de lado na faixa da ilha exige
        // contorno pelo sul (Z 11.2), que não eleva o piso de progresso.
        private const float IslandCenterZ = 16.45f;
        private const float IslandHalfWidth = 4.95f;
        private const float SouthCorridorZ = 11.2f;
        private const float CorridorX = 7.8f;

        // Fonte do jardim: centro (0, 50.6), meia-largura 3.8. Cruzar de
        // lado na faixa da fonte exige contorno por X ±5.5, ao sul dela
        // (Z 45.2), sem elevar o piso de progresso além do necessário.
        private const float FountainCenterZ = 50.6f;
        private const float FountainHalfWidth = 3.8f;
        private const float FountainCorridorX = 5.5f;
        private const float FountainCorridorZ = 45.2f;

        private int _waypointIndex;
        private float _lastGirlX;
        private float _lastGirlZ;
        private float _stuckTimer;
        private bool _detourViaSouth;
        private bool _detourViaFountain;

        public void Reset()
        {
            _waypointIndex = 0;
            _lastGirlX = 0f;
            _lastGirlZ = 0f;
            _stuckTimer = 0f;
            _detourViaSouth = false;
            _detourViaFountain = false;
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
                _detourViaFountain = false;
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

            if (NeedsFountainDetour(run, poi))
            {
                _detourViaFountain = true;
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

            if (_detourViaFountain)
            {
                float corridorX = poi.X < 0f ? -FountainCorridorX : FountainCorridorX;
                bool reachedCorridor = Math.Abs(run.GirlX - corridorX) <= 2.2f && run.GirlZ <= FountainCenterZ;
                bool onTargetSide = (run.GirlX < 0f) == (poi.X < 0f) || Math.Abs(poi.X) <= FountainHalfWidth;
                if (reachedCorridor || onTargetSide)
                {
                    _detourViaFountain = false;
                }
                else
                {
                    return (corridorX, FountainCorridorZ);
                }
            }

            return (poi.X, poi.Z);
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

        private static bool NeedsFountainDetour(FlowerHouseSimulation run, FlowerPoiSpec poi)
        {
            bool oppositeSides = (run.GirlX < 0f) != (poi.X < 0f) && Math.Abs(poi.X) > FountainHalfWidth;
            bool girlInFountainBand = run.GirlZ > FountainCenterZ - 5.5f && run.GirlZ < FountainCenterZ + 5.5f;
            bool poiInFountainBand = poi.Z > FountainCenterZ - 5.5f && poi.Z < FountainCenterZ + 5.5f;
            return oppositeSides && girlInFountainBand && poiInFountainBand;
        }

        // Objetivo da fase de saída: rota fixa pelo corredor leste, com
        // avanço de waypoint quando a Yuna alcança ou passa por ele.
        private (float X, float Z) ExitGoal(FlowerHouseSimulation run)
        {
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
                    if (run.GirlZ > FountainCenterZ - 8f)
                    {
                        _detourViaFountain = true;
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
