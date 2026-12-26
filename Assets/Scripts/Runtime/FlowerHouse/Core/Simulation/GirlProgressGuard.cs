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
    /// 6. Destino alcançável (correção refL, diagnóstico #3375): o
    ///    follow mira a posição da fada, que paira sobre a folhagem
    ///    das bordas; um destino bruto dentro de um AABB expandido é
    ///    inalcançável por construção e nenhum elo o tirava de lá.
    ///    <see cref="ResolveTarget"/> projeta esse destino para o
    ///    ponto alcançável mais próximo (face de menor penetração +
    ///    GirlRadius + 0,1 além da face expandida) antes de qualquer
    ///    outro elo consumi-lo. E o <see cref="ClampStep"/> só bloqueia
    ///    DESCIDA abaixo do piso: quem está abaixo dele sempre pode
    ///    SUBIR de volta — o piso bloqueia descida, nunca a
    ///    recuperação.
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
        // (~1,1 m); sondar 0,9 m primeiro e recuar para 0,45 m em
        // corredores estreitos (~1,0–1,3 m úteis) permite sair de
        // gargantas sem cair num empurrão cego contra parede ao norte.
        public const float EscapeProbeMeters = 0.9f;
        public const float ShortEscapeProbeMeters = 0.45f;

        // Margem de borda do layout na sondagem de escape: a mesma do
        // grampo de posição da simulação (GirlRadius + 0,35).
        private const float LayoutEdgeMarginMeters = FlowerHouseSimulation.GirlRadius + 0.35f;
        private const float ReachabilityCellMeters = 0.25f;

        private readonly FlowerHouseLayout _layout;
        private readonly bool[] _awakenedPoiFlags;
        private readonly bool[] _reachablePoiFlags;
        private readonly bool[] _reachableCells;
        private readonly int _gridCols;
        private readonly int _gridRows;
        private readonly bool _hasReachableGrid;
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
            _reachablePoiFlags = new bool[layout.FlowerPois.Count];
            _maxZ = startZ;
            _anchorStandZ = startZ;
            BuildReachabilityMap(startZ, out _reachableCells, out _gridCols, out _gridRows, out _hasReachableGrid);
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
        /// destino além da face norte (desde que o próprio waypoint
        /// caia fora de obstáculos expandidos e no componente
        /// alcançável da malha); senão o destino — antes projetado
        /// para fora de qualquer AABB expandido que o contenha — com
        /// Z grampeado no piso de progresso (âncora/liberação).
        /// </summary>
        public void ResolveTarget(
            float girlX,
            float girlZ,
            float targetX,
            float targetZ,
            out float resolvedX,
            out float resolvedZ,
            Func<float, float, bool> isExternalPointReachable = null)
        {
            if (TryResolveLatchedWaypoint(girlX, girlZ, targetX, targetZ, isExternalPointReachable, out resolvedX, out resolvedZ))
            {
                return;
            }

            // Destino bruto dentro de um AABB expandido é inalcançável
            // por construção (o follow mira a posição da fada, e a fada
            // paira sobre a folhagem das bordas — diagnóstico #3375):
            // projeta para o ponto alcançável mais próximo ANTES de
            // qualquer outro elo consumir o destino.
            float tx = targetX;
            float tz = targetZ;
            ProjectOutOfExpandedObstacles(ref tx, ref tz);

            if (TryFindCrossedObstacle(girlX, girlZ, tx, tz, out int obstacleIndex))
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[obstacleIndex];
                float sideSign = girlX >= obs.CenterX ? 1f : -1f;
                WaypointFor(obs, sideSign, out float wx, out float wz);
                if (IsWaypointReachable(wx, wz, isExternalPointReachable))
                {
                    _latchedObstacleIndex = obstacleIndex;
                    _latchedSideSign = sideSign;
                    resolvedX = wx;
                    resolvedZ = wz;
                    return;
                }

                _latchedObstacleIndex = -1;
                _latchedSideSign = 0f;
            }

            resolvedX = tx;
            resolvedZ = Math.Max(tz, FloorZ);
            if (IsInsideAnyExpandedObstacle(resolvedX, resolvedZ))
            {
                ProjectOutOfExpandedObstacles(ref resolvedX, ref resolvedZ);
                if (resolvedZ < FloorZ)
                {
                    SnapToNearestReachableCell(ref resolvedX, ref resolvedZ, FloorZ);
                }
            }
        }

        public bool IsInsideExpandedObstacle(float x, float z)
        {
            return IsInsideAnyExpandedObstacle(x, z);
        }

        /// <summary>
        /// Empurra um ponto para fora de qualquer AABB expandido que o
        /// contenha: face de menor penetração, com o ponto final a
        /// (GirlRadius + 0,1) além da face expandida — fora do alcance
        /// do empurrão sólido, em chão alcançável. Se caixas
        /// encostadas entrarem em ciclo após o teto de passagens, faz
        /// fallback determinístico para a célula alcançável mais
        /// próxima fora de todos os AABBs expandidos.
        /// </summary>
        private void ProjectOutOfExpandedObstacles(ref float x, ref float z)
        {
            for (int pass = 0; pass < _layout.Obstacles.Count; pass++)
            {
                bool projected = false;
                for (int i = 0; i < _layout.Obstacles.Count; i++)
                {
                    if (TryProjectOutOfExpanded(_layout.Obstacles[i], ref x, ref z))
                    {
                        projected = true;
                    }
                }

                if (!projected)
                {
                    return;
                }
            }

            if (IsInsideAnyExpandedObstacle(x, z))
            {
                SnapToNearestReachableCell(ref x, ref z, float.NegativeInfinity);
            }
        }

        private static bool TryProjectOutOfExpanded(FlowerHouseObstacleSpec obs, ref float x, ref float z)
        {
            float minX = obs.CenterX - obs.HalfWidth - ObstacleExpansionMeters;
            float maxX = obs.CenterX + obs.HalfWidth + ObstacleExpansionMeters;
            float minZ = obs.CenterZ - obs.HalfDepth - ObstacleExpansionMeters;
            float maxZ = obs.CenterZ + obs.HalfDepth + ObstacleExpansionMeters;
            if (x <= minX || x >= maxX || z <= minZ || z >= maxZ)
            {
                return false;
            }

            float push = FlowerHouseSimulation.GirlRadius + 0.1f;
            float penWest = x - minX;
            float penEast = maxX - x;
            float penSouth = z - minZ;
            float penNorth = maxZ - z;

            // Menor penetração vence; em empate, fica a primeira face
            // na ordem oeste, leste, sul, norte (comparações estritas).
            float best = penWest;
            int face = 0;
            if (penEast < best)
            {
                best = penEast;
                face = 1;
            }

            if (penSouth < best)
            {
                best = penSouth;
                face = 2;
            }

            if (penNorth < best)
            {
                face = 3;
            }

            switch (face)
            {
                case 0:
                    x = minX - push;
                    break;
                case 1:
                    x = maxX + push;
                    break;
                case 2:
                    z = minZ - push;
                    break;
                default:
                    z = maxZ + push;
                    break;
            }

            return true;
        }

        /// <summary>
        /// Impede um passo (posição atual → próxima posição) de
        /// DESCER para baixo do piso. O grampo só atua sobre passo que
        /// desce (nextZ &lt; Z atual) E termina abaixo do piso —
        /// incluindo o passo que, estando acima/na altura do piso, o
        /// cruza para baixo. Passo que SOBE (nextZ &gt; Z atual) é
        /// sempre permitido, esteja ela abaixo, no piso ou acima dele:
        /// o piso bloqueia descida, nunca a recuperação (correção da
        /// trava refL, diagnóstico #3375: com a âncora subida por uma
        /// flor do outro lado da ilha, ela ficou 0,18 ABAIXO do piso
        /// e a versão anterior resolvia TODO passo para o norte como
        /// "lateral puro" — o Z congelou e ela nunca mais voltou nem
        /// ao piso). Passo lateral puro (nextZ == Z atual) também não
        /// desce: passa intacto.
        ///
        /// Quando o grampo atua, resolve na ordem de Sérgio: (a)
        /// lateral puro — aplica o X do passo mantendo o Z atual; (b)
        /// ponto no piso — aplica o X com Z no piso (para quem já está
        /// abaixo do piso, isto é uma SUBIDA de volta a ele); (c)
        /// segura a posição. Nenhuma tentativa desce além do piso nem
        /// projeta o ponto para dentro de um AABB expandido.
        /// </summary>
        public void ClampStep(float currentX, float currentZ, ref float nextX, ref float nextZ)
        {
            if (nextZ >= currentZ)
            {
                // Sobe ou anda na horizontal: nunca é descida, o piso
                // não tem o que bloquear — inclusive a subida de
                // recuperação de quem está abaixo do piso.
                return;
            }

            float floor = FloorZ;
            if (nextZ >= floor)
            {
                // Desce, mas termina no piso ou acima dele.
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
        /// longo (0,90 m) no lado preferido e depois no oposto; (b)
        /// lateral puro curto (0,45 m, para corredores estreitos de
        /// ~1,0–1,3 m) no lado preferido e depois no oposto; (c) norte
        /// puro validado com <see cref="IsEscapeLandingFree"/>; (d) se
        /// lateral e norte estiverem ambos bloqueados por parede/AABB,
        /// devolve (0, 0) para NÃO empurrar contra parede sólida.
        /// NUNCA devolve componente −Z.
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

            if (IsEscapeLandingFree(girlX + sign * ShortEscapeProbeMeters, girlZ, enforceFloor))
            {
                dirX = sign;
                dirZ = 0f;
                return;
            }

            if (IsEscapeLandingFree(girlX - sign * ShortEscapeProbeMeters, girlZ, enforceFloor))
            {
                dirX = -sign;
                dirZ = 0f;
                return;
            }

            if (IsEscapeLandingFree(girlX, girlZ + EscapeProbeMeters, enforceFloor)
                || IsEscapeLandingFree(girlX, girlZ + ShortEscapeProbeMeters, enforceFloor))
            {
                dirX = 0f;
                dirZ = 1f;
                return;
            }

            dirX = 0f;
            dirZ = 0f;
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
            int reachableAboveFloor = 0;
            float northernmostAtOrBelowAnchorZ = 0f;
            bool anyAtOrBelowAnchor = false;
            float northernmostBelowFloorZ = 0f;
            bool anyBelowFloor = false;

            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (_awakenedPoiFlags[i] || !_reachablePoiFlags[i])
                {
                    continue;
                }

                float standZ = _layout.FlowerPois[i].Z;
                if (standZ >= anchorFloor)
                {
                    reachableAboveFloor++;
                }

                // Flor alcançável não despertada mais ao norte em ou abaixo
                // da âncora atual (standZ <= AnchorZ): enquanto houver gêmea
                // na própria âncora (ex.: 43,20 ou 58,20), mantém o piso em
                // AnchorFloorZ (sem abrir a válvula à toa); assim que o par da
                // âncora desperta e ainda faltam flores além das disponíveis
                // acima do piso (ex.: 9/20 com âncora 43,20 e só 4 flores no
                // bolso norte para 5 necessárias), ignora o bolso (> AnchorZ)
                // e desce degrau a degrau para 31,90 - 1,0 = 30,90 — nunca
                // mais travando em Math.Min(42,20, 57,20).
                if (standZ <= _anchorStandZ + 1e-4f)
                {
                    if (!anyAtOrBelowAnchor || standZ > northernmostAtOrBelowAnchorZ)
                    {
                        northernmostAtOrBelowAnchorZ = standZ;
                        anyAtOrBelowAnchor = true;
                    }
                }

                if (standZ < anchorFloor)
                {
                    if (!anyBelowFloor || standZ > northernmostBelowFloorZ)
                    {
                        northernmostBelowFloorZ = standZ;
                        anyBelowFloor = true;
                    }
                }
            }

            if (reachableAboveFloor < needed)
            {
                if (anyAtOrBelowAnchor)
                {
                    _releaseFloorZ = northernmostAtOrBelowAnchorZ
                        - FlowerHouseSimulation.ProgressFloorToleranceMeters;
                }
                else if (anyBelowFloor)
                {
                    _releaseFloorZ = northernmostBelowFloorZ
                        - FlowerHouseSimulation.ProgressFloorToleranceMeters;
                }
            }
        }

        private bool TryResolveLatchedWaypoint(
            float girlX,
            float girlZ,
            float targetX,
            float targetZ,
            Func<float, float, bool> isExternalPointReachable,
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

            WaypointFor(obs, _latchedSideSign, out float wx, out float wz);
            if (!IsWaypointReachable(wx, wz, isExternalPointReachable))
            {
                _latchedObstacleIndex = -1;
                _latchedSideSign = 0f;
                return false;
            }

            resolvedX = wx;
            resolvedZ = wz;
            return true;
        }

        private bool IsWaypointReachable(
            float wx,
            float wz,
            Func<float, float, bool> isExternalPointReachable)
        {
            float margin = FlowerHouseSimulation.GirlRadius;
            if (wx < _layout.MinX + margin || wx > _layout.MaxX - margin
                || wz < _layout.MinZ + margin || wz > _layout.MaxZ - margin)
            {
                return false;
            }

            if (IsInsideAnyExpandedObstacle(wx, wz))
            {
                return false;
            }

            if (_hasReachableGrid && !IsCellReachableAt(wx, wz))
            {
                return false;
            }

            return isExternalPointReachable == null || isExternalPointReachable(wx, wz);
        }

        private void BuildReachabilityMap(
            float startZ,
            out bool[] reachableCells,
            out int cols,
            out int rows,
            out bool hasGrid)
        {
            float width = _layout.MaxX - _layout.MinX;
            float depth = _layout.MaxZ - _layout.MinZ;
            cols = Math.Max(1, (int)Math.Ceiling(width / ReachabilityCellMeters));
            rows = Math.Max(1, (int)Math.Ceiling(depth / ReachabilityCellMeters));
            int total = cols * rows;
            var free = new bool[total];
            reachableCells = new bool[total];
            float edgeMargin = FlowerHouseSimulation.GirlRadius;

            for (int r = 0; r < rows; r++)
            {
                float cz = _layout.MinZ + (r + 0.5f) * ReachabilityCellMeters;
                if (cz < _layout.MinZ + edgeMargin || cz > _layout.MaxZ - edgeMargin)
                {
                    continue;
                }

                for (int c = 0; c < cols; c++)
                {
                    float cx = _layout.MinX + (c + 0.5f) * ReachabilityCellMeters;
                    if (cx < _layout.MinX + edgeMargin || cx > _layout.MaxX - edgeMargin)
                    {
                        continue;
                    }

                    free[r * cols + c] = !IsInsideAnyExpandedObstacle(cx, cz);
                }
            }

            int seedIndex = FindNearestFreeCell(_layout.GirlStartX, startZ, free, cols, rows);
            if (seedIndex < 0)
            {
                hasGrid = false;
                for (int i = 0; i < _reachablePoiFlags.Length; i++)
                {
                    _reachablePoiFlags[i] = true;
                }

                return;
            }

            hasGrid = true;
            var queue = new int[total];
            int head = 0;
            int tail = 0;
            reachableCells[seedIndex] = true;
            queue[tail++] = seedIndex;

            while (head < tail)
            {
                int cur = queue[head++];
                int cr = cur / cols;
                int cc = cur - cr * cols;

                if (cc > 0)
                {
                    int nb = cur - 1;
                    if (free[nb] && !reachableCells[nb])
                    {
                        reachableCells[nb] = true;
                        queue[tail++] = nb;
                    }
                }

                if (cc + 1 < cols)
                {
                    int nb = cur + 1;
                    if (free[nb] && !reachableCells[nb])
                    {
                        reachableCells[nb] = true;
                        queue[tail++] = nb;
                    }
                }

                if (cr > 0)
                {
                    int nb = cur - cols;
                    if (free[nb] && !reachableCells[nb])
                    {
                        reachableCells[nb] = true;
                        queue[tail++] = nb;
                    }
                }

                if (cr + 1 < rows)
                {
                    int nb = cur + cols;
                    if (free[nb] && !reachableCells[nb])
                    {
                        reachableCells[nb] = true;
                        queue[tail++] = nb;
                    }
                }
            }

            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                FlowerPoiSpec poi = _layout.FlowerPois[i];
                float reachRadius = poi.StandRadius + ReachabilityCellMeters;
                float reachRadiusSq = reachRadius * reachRadius;
                int c0 = Math.Max(0, (int)Math.Floor((poi.X - reachRadius - _layout.MinX) / ReachabilityCellMeters));
                int c1 = Math.Min(cols - 1, (int)Math.Floor((poi.X + reachRadius - _layout.MinX) / ReachabilityCellMeters));
                int r0 = Math.Max(0, (int)Math.Floor((poi.Z - reachRadius - _layout.MinZ) / ReachabilityCellMeters));
                int r1 = Math.Min(rows - 1, (int)Math.Floor((poi.Z + reachRadius - _layout.MinZ) / ReachabilityCellMeters));

                bool poiReachable = false;
                for (int r = r0; r <= r1 && !poiReachable; r++)
                {
                    float cz = _layout.MinZ + (r + 0.5f) * ReachabilityCellMeters;
                    float dz = cz - poi.Z;
                    for (int c = c0; c <= c1; c++)
                    {
                        if (!reachableCells[r * cols + c])
                        {
                            continue;
                        }

                        float cx = _layout.MinX + (c + 0.5f) * ReachabilityCellMeters;
                        float dx = cx - poi.X;
                        if (dx * dx + dz * dz <= reachRadiusSq)
                        {
                            poiReachable = true;
                            break;
                        }
                    }
                }

                _reachablePoiFlags[i] = poiReachable;
            }
        }

        private int FindNearestFreeCell(float x, float z, bool[] mask, int cols, int rows)
        {
            int best = -1;
            float bestDistSq = float.MaxValue;
            for (int r = 0; r < rows; r++)
            {
                float cz = _layout.MinZ + (r + 0.5f) * ReachabilityCellMeters;
                float dz = cz - z;
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (!mask[idx])
                    {
                        continue;
                    }

                    float cx = _layout.MinX + (c + 0.5f) * ReachabilityCellMeters;
                    float dx = cx - x;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = idx;
                    }
                }
            }

            return best;
        }

        private bool IsCellReachableAt(float x, float z)
        {
            int c = (int)Math.Floor((x - _layout.MinX) / ReachabilityCellMeters);
            int r = (int)Math.Floor((z - _layout.MinZ) / ReachabilityCellMeters);
            if (c < 0 || c >= _gridCols || r < 0 || r >= _gridRows)
            {
                return false;
            }

            return _reachableCells[r * _gridCols + c];
        }

        private void SnapToNearestReachableCell(ref float x, ref float z, float minZ)
        {
            if (!_hasReachableGrid)
            {
                return;
            }

            int best = -1;
            float bestDistSq = float.MaxValue;
            for (int r = 0; r < _gridRows; r++)
            {
                float cz = _layout.MinZ + (r + 0.5f) * ReachabilityCellMeters;
                if (cz < minZ - 1e-4f)
                {
                    continue;
                }

                float dz = cz - z;
                for (int c = 0; c < _gridCols; c++)
                {
                    if (!_reachableCells[r * _gridCols + c])
                    {
                        continue;
                    }

                    float cx = _layout.MinX + (c + 0.5f) * ReachabilityCellMeters;
                    float dx = cx - x;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = r * _gridCols + c;
                    }
                }
            }

            if (best < 0 && !float.IsNegativeInfinity(minZ))
            {
                SnapToNearestReachableCell(ref x, ref z, float.NegativeInfinity);
                return;
            }

            if (best >= 0)
            {
                int br = best / _gridCols;
                int bc = best - br * _gridCols;
                x = _layout.MinX + (bc + 0.5f) * ReachabilityCellMeters;
                z = _layout.MinZ + (br + 0.5f) * ReachabilityCellMeters;
            }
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
