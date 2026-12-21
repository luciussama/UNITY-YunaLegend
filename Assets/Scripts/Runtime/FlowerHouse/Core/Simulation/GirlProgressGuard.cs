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
    /// Serviços, todos puros e testáveis:
    /// 1. Piso de progresso ANCORADO (correção refK, 2026-12-20): o
    ///    piso NÃO segue mais o maxZ bruto da posição. A primeira
    ///    versão ancorava no maior Z alcançado e criou um soft-lock
    ///    real: ela despertou uma flor do arco sul (stand 43,2), vagou
    ///    admirando até 46,67 e o piso bruto (45,67) ficou ACIMA do
    ///    stand da flor gêmea (43,2), que nunca mais pôde ser
    ///    alcançada. Agora o ratchet é a ÂNCORA: o stand da flor
    ///    DESPERTADA mais ao norte, alimentado explicitamente por
    ///    <see cref="ObserveAwakenedPoi"/>/<see cref="ObserveAwakenedAnchor"/>.
    ///    Vagar, admirar, contornar e fugir NÃO sobem o piso; só
    ///    despertar flor nova ao norte sobe. Antes de qualquer flor,
    ///    a âncora é o Z inicial dela. FloorZ = âncora − tolerância.
    /// 2. LIBERAÇÃO DE EMERGÊNCIA ANTI-SOFT-LOCK: se as flores não
    ///    despertadas alcançáveis acima do piso (standZ >= piso da
    ///    âncora) forem menos que as necessárias para abrir o portão
    ///    de saída (RequiredAwakenedForExit − já despertadas), o piso
    ///    desce para (maior StandZ entre as não despertadas) −
    ///    tolerância. É uma válvula, não uma exceção de movimento
    ///    livre: ela só desce ATÉ a flor restante mais ao norte, nunca
    ///    abaixo dela, e é recalculada a cada despertar — a viagem de
    ///    retorno é dirigida, flor a flor, nunca um passeio ao sul.
    /// 3. Anti-flip-flop em obstáculo largo: quando o segmento
    ///    posição→destino cruza um AABB de obstáculo expandido pelo
    ///    raio sólido e o destino está além da face norte, o destino
    ///    efetivo vira um waypoint lateral determinístico no canto do
    ///    lado em que ela já está (X = centro ± (meia-largura + 1,0),
    ///    Z = face norte + 0,8). O lado fica travado até ela cruzar a
    ///    face norte — sem oscilação de lado.
    /// 4. Resolução de travamento na ordem de Sérgio (2026-12-20
    ///    23:53): "se for possível, andar sempre na horizontal; se não
    ///    for possível, sempre optar por andar para CIMA — é melhor a
    ///    personagem subir do que deixar o player travado na lateral".
    ///    <see cref="ClampStep"/> e <see cref="ResolveEscapeDirection"/>
    ///    tentam (a) lateral puro (X, mantendo Z), depois (b) norte
    ///    (+Z); NUNCA resolvem descendo (−Z). Descer só acontece como
    ///    destino dirigido acima do piso/liberação, nunca como
    ///    resolução de travamento.
    /// 5. Métricas QA: <see cref="MaxRegressionMeters"/> (drawdown
    ///    bruto desde o maior Z de posição) e
    ///    <see cref="MaxAnchorDrawdownMeters"/> (drawdown desde a
    ///    âncora) — leituras separadas e nomeadas, porque com a âncora
    ///    elas contam histórias diferentes.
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

        // Distância da sondagem de liberdade da direção de escape: o
        // passo lateral do destravamento dura 0,45 s a ~2,5 m/s
        // (~1,1 m); sondar 0,9 m à frente decide se o corredor lateral
        // comporta o passo sem encostar no AABB expandido.
        public const float EscapeProbeMeters = 0.9f;

        // Margem de borda do layout na sondagem de escape: a mesma do
        // grampo de posição da simulação (GirlRadius + 0,35).
        private const float LayoutEdgeMarginMeters = FlowerHouseSimulation.GirlRadius + 0.35f;

        private readonly FlowerHouseLayout _layout;
        private readonly bool[] _awakenedPoiFlags;
        private float _maxZ;
        private float _anchorStandZ;
        private int _awakenedCount;
        private int _requiredAwakenedForExit = -1;
        private float _releaseFloorZ = float.PositiveInfinity;
        private float _maxRegressionMeters;
        private float _maxAnchorDrawdownMeters;
        private int _latchedObstacleIndex = -1;
        private float _latchedSideSign;

        public GirlProgressGuard(FlowerHouseLayout layout, float startZ)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _awakenedPoiFlags = new bool[layout.FlowerPois.Count];
            _maxZ = startZ;
            _anchorStandZ = startZ;
        }

        public float MaxZ => _maxZ;

        /// <summary>Stand da flor despertada mais ao norte (ou o Z inicial, antes de qualquer flor).</summary>
        public float AnchorZ => _anchorStandZ;

        /// <summary>Piso derivado só da âncora, sem a liberação de emergência.</summary>
        public float AnchorFloorZ => _anchorStandZ - FlowerHouseSimulation.ProgressFloorToleranceMeters;

        /// <summary>Piso efetivo: âncora, possivelmente rebaixado pela liberação anti-soft-lock.</summary>
        public float FloorZ => Math.Min(AnchorFloorZ, _releaseFloorZ);

        /// <summary>Verdadeiro quando a válvula de liberação está efetivamente rebaixando o piso.</summary>
        public bool IsReleaseActive => _releaseFloorZ < AnchorFloorZ;

        public int AwakenedCount => _awakenedCount;

        public float MaxRegressionMeters => _maxRegressionMeters;

        public float MaxAnchorDrawdownMeters => _maxAnchorDrawdownMeters;

        public bool HasLatchedWaypoint => _latchedObstacleIndex >= 0;

        public void Reset(float startZ)
        {
            _maxZ = startZ;
            _anchorStandZ = startZ;
            _awakenedCount = 0;
            Array.Clear(_awakenedPoiFlags, 0, _awakenedPoiFlags.Length);
            _maxRegressionMeters = 0f;
            _maxAnchorDrawdownMeters = 0f;
            _latchedObstacleIndex = -1;
            _latchedSideSign = 0f;
            RecomputeReleaseFloor();
        }

        /// <summary>
        /// Informa quantas flores o portão de saída exige
        /// (FlowerHouseSimulation.RequiredAwakenedForExit). Sem este
        /// dado a válvula de liberação nunca abre — ela existe para
        /// garantir o portão, não para adivinhar. Recalcula a válvula.
        /// </summary>
        public void SetExitRequirement(int requiredAwakenedForExit)
        {
            _requiredAwakenedForExit = requiredAwakenedForExit;
            RecomputeReleaseFloor();
        }

        /// <summary>
        /// Registra o despertar de uma flor pelo índice do POI: sobe a
        /// âncora até o stand dela (se for o mais ao norte) e recalcula
        /// a liberação. É O ponto em que o piso pode subir — posição,
        /// admiração e contorno não chamam isto.
        /// </summary>
        public void ObserveAwakenedPoi(int poiIndex)
        {
            if (poiIndex < 0 || poiIndex >= _layout.FlowerPois.Count)
            {
                return;
            }

            if (_awakenedPoiFlags[poiIndex])
            {
                return;
            }

            _awakenedPoiFlags[poiIndex] = true;
            _awakenedCount++;
            ObserveAwakenedAnchor(_layout.FlowerPois[poiIndex].Z);
            RecomputeReleaseFloor();
        }

        /// <summary>
        /// Sobe a âncora para um stand despertado conhecido, sem tocar
        /// no conjunto de flores da válvula (quem conhece o índice usa
        /// <see cref="ObserveAwakenedPoi"/>). A âncora nunca desce por
        /// aqui: stand ao sul do atual é ignorado.
        /// </summary>
        public void ObserveAwakenedAnchor(float standZ)
        {
            if (standZ > _anchorStandZ)
            {
                _anchorStandZ = standZ;
            }
        }

        /// <summary>
        /// Alimenta as MÉTRICAS com a posição real dela (chamar todo
        /// frame, mesmo com a guarda inativa). Não move o piso: desde a
        /// correção refK, posição não é progresso — progresso é flor
        /// despertada (ver <see cref="ObserveAwakenedPoi"/>).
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

            float anchorDrawdown = _anchorStandZ - girlZ;
            if (anchorDrawdown > _maxAnchorDrawdownMeters)
            {
                _maxAnchorDrawdownMeters = anchorDrawdown;
            }
        }

        /// <summary>
        /// Destino efetivo de steering: waypoint lateral travado se o
        /// segmento até o destino cruza um obstáculo largo com o
        /// destino além da face norte; senão o destino com Z grampeado
        /// no piso de progresso (âncora/liberação).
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
        /// o piso, resolvendo na ordem de Sérgio: (a) lateral puro —
        /// aplica o X do passo mantendo o Z atual; (b) ponto no piso —
        /// aplica o X com Z no piso; (c) segura a posição. Nenhuma
        /// tentativa desce além do piso nem projeta o ponto para
        /// dentro de um AABB expandido.
        /// </summary>
        public void ClampStep(float currentX, float currentZ, ref float nextX, ref float nextZ)
        {
            float floor = FloorZ;
            if (nextZ >= floor)
            {
                return;
            }

            if (!IsInsideAnyExpandedObstacle(nextX, currentZ))
            {
                nextZ = currentZ;
                return;
            }

            if (!IsInsideAnyExpandedObstacle(nextX, floor))
            {
                nextZ = floor;
                return;
            }

            nextX = currentX;
            nextZ = currentZ;
        }

        /// <summary>
        /// Direção de escape para o passo lateral do destravamento
        /// (GirlStuckRecovery), na ordem de Sérgio: (a) lateral puro
        /// no lado preferido (o sinal do destravamento vira preferência,
        /// não destino); (b) lateral puro no outro lado; (c) norte
        /// puro. Lateral "livre" = ponto sondado a
        /// <see cref="EscapeProbeMeters"/> fora de qualquer AABB
        /// expandido, dentro das bordas do layout e — com
        /// <paramref name="enforceFloor"/> — sem cruzar o piso. O norte
        /// é devolvido mesmo com a sondagem ocupada: melhor empurrar
        /// para cima e deixar o empurrão de AABB deslizar do que
        /// travar ou descer. NUNCA devolve componente −Z.
        /// </summary>
        public void ResolveEscapeDirection(
            float girlX,
            float girlZ,
            float preferredSideSign,
            bool enforceFloor,
            out float dirX,
            out float dirZ)
        {
            float sign = preferredSideSign < 0f ? -1f : 1f;
            if (IsEscapeLandingFree(girlX + sign * EscapeProbeMeters, girlZ, enforceFloor))
            {
                dirX = sign;
                dirZ = 0f;
                return;
            }

            if (IsEscapeLandingFree(girlX - sign * EscapeProbeMeters, girlZ, enforceFloor))
            {
                dirX = -sign;
                dirZ = 0f;
                return;
            }

            dirX = 0f;
            dirZ = 1f;
        }

        private bool IsEscapeLandingFree(float x, float z, bool enforceFloor)
        {
            if (x < _layout.MinX + LayoutEdgeMarginMeters || x > _layout.MaxX - LayoutEdgeMarginMeters)
            {
                return false;
            }

            if (z < _layout.MinZ + LayoutEdgeMarginMeters || z > _layout.MaxZ - LayoutEdgeMarginMeters)
            {
                return false;
            }

            if (enforceFloor && z < FloorZ - 1e-4f)
            {
                return false;
            }

            return !IsInsideAnyExpandedObstacle(x, z);
        }

        private void RecomputeReleaseFloor()
        {
            _releaseFloorZ = float.PositiveInfinity;
            if (_requiredAwakenedForExit < 0)
            {
                return;
            }

            int needed = _requiredAwakenedForExit - _awakenedCount;
            if (needed <= 0)
            {
                return;
            }

            float anchorFloor = AnchorFloorZ;
            int reachable = 0;
            float northernmostUnawakenedZ = 0f;
            bool anyUnawakened = false;
            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (_awakenedPoiFlags[i])
                {
                    continue;
                }

                float standZ = _layout.FlowerPois[i].Z;
                if (!anyUnawakened || standZ > northernmostUnawakenedZ)
                {
                    northernmostUnawakenedZ = standZ;
                }

                anyUnawakened = true;
                if (standZ >= anchorFloor)
                {
                    reachable++;
                }
            }

            if (anyUnawakened && reachable < needed)
            {
                _releaseFloorZ = northernmostUnawakenedZ
                    - FlowerHouseSimulation.ProgressFloorToleranceMeters;
            }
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
