using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Guarda puro do piso de progresso para o steering runtime
    /// (NavMesh) da Yuna — a regra de Sérgio "ela para de voltar para
    /// trás" (Rodada A), que a simulação pura já aplicava na ESCOLHA de
    /// alvos mas o caminho runtime não impunha no MOVIMENTO: no
    /// playtest de 2026-12-20 ela regrediu para o sul da ilha central e
    /// ficou empurrando a face sul, com a fada ao norte da ilha — o
    /// NavMesh a roteava de volta ao redor da ilha e a amostragem de
    /// destino através do AABB gerava o mesmo flip-flop de rota já
    /// visto no vão sul da fonte.
    ///
    /// Três serviços, todos puros e testáveis:
    /// 1. Piso de progresso (ratchet): maior Z observado menos
    ///    <see cref="FlowerHouseSimulation.ProgressFloorToleranceMeters"/>.
    ///    <see cref="ResolveTarget"/> substitui destinos abaixo do piso
    ///    pelo ponto no piso (mesmo X, Z = piso) e
    ///    <see cref="ClampStep"/> impede qualquer passo de cruzar o
    ///    piso — inclusive o passo lateral do GirlStuckRecovery, cuja
    ///    componente perpendicular pode apontar para o sul.
    /// 2. Anti-flip-flop em obstáculo largo: quando o segmento
    ///    posição→destino cruza um AABB de obstáculo expandido pelo
    ///    raio sólido e o destino está além da face norte, o destino
    ///    efetivo vira um waypoint lateral determinístico no canto do
    ///    lado em que ela já está (X = centro ± (meia-largura + 1,0),
    ///    Z = face norte + 0,8). O lado fica travado até ela cruzar a
    ///    face norte — sem oscilação de lado.
    /// 3. Métrica de regressão: maior (maxZ − Z atual) observado,
    ///    para a instrumentação QA provar o piso em captura runtime.
    ///
    /// Quem chama decide QUANDO a guarda está ativa (só no Normal, e
    /// nunca em fuga de insetos, admiração ou coreografia de saída —
    /// exceções documentadas no GirlAIController). A fuga já respeita
    /// o piso na escolha do vaso de fuga dentro do Core, então a
    /// coerência se mantém sem a guarda precisar conhecer estados.
    /// </summary>
    public sealed class GirlProgressGuard
    {
        // Waypoint lateral: distância além da face lateral do AABB
        // expandido e além da face norte, em metros. 1,0 m de folga
        // lateral coloca o canto fora do raio sólido + erosão do bake
        // com margem para o steering não raspar o canto.
        public const float WaypointSideClearanceMeters = 1.0f;
        public const float WaypointNorthClearanceMeters = 0.8f;

        // Expansão dos AABBs na detecção de cruzamento: o mesmo raio
        // sólido que ApplyExternalGirlStep impõe (GirlRadius + 0,08).
        public const float ObstacleExpansionMeters = FlowerHouseSimulation.GirlRadius + 0.08f;

        private readonly FlowerHouseLayout _layout;
        private float _maxZ;
        private float _maxRegressionMeters;
        private int _latchedObstacleIndex = -1;
        private float _latchedSideSign;

        public GirlProgressGuard(FlowerHouseLayout layout, float startZ)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _maxZ = startZ;
        }

        public float MaxZ => _maxZ;

        public float FloorZ => _maxZ - FlowerHouseSimulation.ProgressFloorToleranceMeters;

        public float MaxRegressionMeters => _maxRegressionMeters;

        public bool HasLatchedWaypoint => _latchedObstacleIndex >= 0;

        public void Reset(float startZ)
        {
            _maxZ = startZ;
            _maxRegressionMeters = 0f;
            _latchedObstacleIndex = -1;
            _latchedSideSign = 0f;
        }

        /// <summary>
        /// Alimenta o ratchet com a posição real dela (chamar todo
        /// frame, mesmo com a guarda inativa: a métrica de regressão e
        /// o piso acompanham a partida inteira).
        /// </summary>
        public void Observe(float girlZ)
        {
            if (girlZ > _maxZ)
            {
                _maxZ = girlZ;
            }

            float regression = _maxZ - girlZ;
            if (regression > _maxRegressionMeters)
            {
                _maxRegressionMeters = regression;
            }
        }

        /// <summary>
        /// Destino efetivo de steering: waypoint lateral travado se o
        /// segmento até o destino cruza um obstáculo largo com o
        /// destino além da face norte; senão o destino com Z grampeado
        /// no piso de progresso.
        /// </summary>
        public void ResolveTarget(
            float girlX,
            float girlZ,
            float targetX,
            float targetZ,
            out float resolvedX,
            out float resolvedZ)
        {
            if (TryResolveLatchedWaypoint(girlX, girlZ, targetX, targetZ, out resolvedX, out resolvedZ))
            {
                return;
            }

            if (TryFindCrossedObstacle(girlX, girlZ, targetX, targetZ, out int obstacleIndex))
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[obstacleIndex];
                _latchedObstacleIndex = obstacleIndex;
                _latchedSideSign = girlX >= obs.CenterX ? 1f : -1f;
                WaypointFor(obs, _latchedSideSign, out resolvedX, out resolvedZ);
                return;
            }

            resolvedX = targetX;
            resolvedZ = Math.Max(targetZ, FloorZ);
        }

        /// <summary>
        /// Impede um passo (posição atual → próxima posição) de cruzar
        /// o piso. Se o ponto grampeado no piso cair dentro de um AABB
        /// expandido, o passo desliza lateralmente na altura atual em
        /// vez de ser projetado para dentro do obstáculo.
        /// </summary>
        public void ClampStep(float currentX, float currentZ, ref float nextX, ref float nextZ)
        {
            float floor = FloorZ;
            if (nextZ >= floor)
            {
                return;
            }

            float heldZ = currentZ >= floor ? floor : currentZ;
            if (IsInsideAnyExpandedObstacle(nextX, heldZ))
            {
                heldZ = currentZ;
            }

            nextZ = heldZ;
        }

        private bool TryResolveLatchedWaypoint(
            float girlX,
            float girlZ,
            float targetX,
            float targetZ,
            out float resolvedX,
            out float resolvedZ)
        {
            resolvedX = targetX;
            resolvedZ = targetZ;
            if (_latchedObstacleIndex < 0 || _latchedObstacleIndex >= _layout.Obstacles.Count)
            {
                _latchedObstacleIndex = -1;
                return false;
            }

            FlowerHouseObstacleSpec obs = _layout.Obstacles[_latchedObstacleIndex];
            float northFace = obs.CenterZ + obs.HalfDepth;
            bool targetBeyond = targetZ > northFace;
            bool stillSouth = girlZ < northFace + WaypointNorthClearanceMeters;
            bool stillCrossing = targetBeyond
                && SegmentCrossesExpandedAabb(girlX, girlZ, targetX, targetZ, obs, out _);
            if (!targetBeyond || !stillSouth || !stillCrossing)
            {
                _latchedObstacleIndex = -1;
                return false;
            }

            WaypointFor(obs, _latchedSideSign, out resolvedX, out resolvedZ);
            return true;
        }

        private bool TryFindCrossedObstacle(
            float girlX,
            float girlZ,
            float targetX,
            float targetZ,
            out int obstacleIndex)
        {
            obstacleIndex = -1;
            float bestT = float.MaxValue;
            for (int i = 0; i < _layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                float northFace = obs.CenterZ + obs.HalfDepth;
                if (targetZ <= northFace)
                {
                    continue;
                }

                if (girlZ >= northFace)
                {
                    continue;
                }

                if (!SegmentCrossesExpandedAabb(girlX, girlZ, targetX, targetZ, obs, out float tEnter))
                {
                    continue;
                }

                if (tEnter < bestT)
                {
                    bestT = tEnter;
                    obstacleIndex = i;
                }
            }

            return obstacleIndex >= 0;
        }

        private static void WaypointFor(FlowerHouseObstacleSpec obs, float sideSign, out float x, out float z)
        {
            x = obs.CenterX + sideSign * (obs.HalfWidth + WaypointSideClearanceMeters);
            z = obs.CenterZ + obs.HalfDepth + WaypointNorthClearanceMeters;
        }

        private bool IsInsideAnyExpandedObstacle(float x, float z)
        {
            for (int i = 0; i < _layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                bool inside = Math.Abs(x - obs.CenterX) < obs.HalfWidth + ObstacleExpansionMeters
                    && Math.Abs(z - obs.CenterZ) < obs.HalfDepth + ObstacleExpansionMeters;
                if (inside)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SegmentCrossesExpandedAabb(
            float x0,
            float z0,
            float x1,
            float z1,
            FlowerHouseObstacleSpec obs,
            out float tEnter)
        {
            float minX = obs.CenterX - obs.HalfWidth - ObstacleExpansionMeters;
            float maxX = obs.CenterX + obs.HalfWidth + ObstacleExpansionMeters;
            float minZ = obs.CenterZ - obs.HalfDepth - ObstacleExpansionMeters;
            float maxZ = obs.CenterZ + obs.HalfDepth + ObstacleExpansionMeters;

            float dx = x1 - x0;
            float dz = z1 - z0;
            float tMin = 0f;
            float tMax = 1f;

            if (Math.Abs(dx) < 1e-6f)
            {
                if (x0 < minX || x0 > maxX)
                {
                    tEnter = 0f;
                    return false;
                }
            }
            else
            {
                float inv = 1f / dx;
                float t1 = (minX - x0) * inv;
                float t2 = (maxX - x0) * inv;
                if (t1 > t2)
                {
                    (t1, t2) = (t2, t1);
                }

                tMin = Math.Max(tMin, t1);
                tMax = Math.Min(tMax, t2);
                if (tMin > tMax)
                {
                    tEnter = 0f;
                    return false;
                }
            }

            if (Math.Abs(dz) < 1e-6f)
            {
                if (z0 < minZ || z0 > maxZ)
                {
                    tEnter = 0f;
                    return false;
                }
            }
            else
            {
                float inv = 1f / dz;
                float t1 = (minZ - z0) * inv;
                float t2 = (maxZ - z0) * inv;
                if (t1 > t2)
                {
                    (t1, t2) = (t2, t1);
                }

                tMin = Math.Max(tMin, t1);
                tMax = Math.Min(tMax, t2);
                if (tMin > tMax)
                {
                    tEnter = 0f;
                    return false;
                }
            }

            tEnter = tMin;
            return true;
        }
    }
}
