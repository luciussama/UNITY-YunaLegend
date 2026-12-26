using UnityEngine;
using UnityEngine.AI;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Autonomous 2D illustrated Girl (Yuna) controller in "A Casa de Flores".
    /// Uses NavMeshAgent (updatePosition = false) for smooth obstacle avoidance while rendering
    /// cohesive hand-drawn frame-by-frame 2D sprite sheets (4 directions + dedicated joyful
    /// flower-admiring animation) — Legend of Mana style with zero cutout seams.
    /// </summary>
    public sealed class GirlAIController : MonoBehaviour
    {
        // Proporção visual da Yuna em relação aos móveis do conservatório:
        // os vasos e mesas liam grandes demais e ela parecia pequena demais
        // para uma criança de 5 anos (Sérgio, 2026-12-20). Escala apenas
        // visual (sprite, sombra e halo) — nenhum raio de gameplay muda.
        private const float GirlVisualScale = 1.25f;

        private FlowerHouseSpriteLibrary _sprites;
        private NavMeshAgent _agent;
        private Transform _spriteRoot;
        private SpriteRenderer _yunaRenderer;
        private SpriteRenderer _shadowRenderer;
        private SpriteRenderer _attentionHaloRenderer;

        private FlowerHouseFacingDirection _facing = FlowerHouseFacingDirection.Down;
        private Vector3 _smoothedVelocity;
        private float _repathCooldown;

        // Recuperação de travamento do steering runtime (vão sul da
        // fonte, playtest 2026-12-20): o detector puro do Core mede o
        // deslocamento real; Repath força caminho novo e Sidestep
        // impõe um passo lateral curto perpendicular à direção de
        // steering. O destino amostrado tem histerese (só repatha se
        // o ponto amostrado se moveu > 0,35 m) para o caminho não
        // oscilar entre rotas quando a fada está do outro lado da
        // bacia/canteiros e a amostragem pula de um lado para outro.
        private readonly GirlStuckRecovery _stuckRecovery = new GirlStuckRecovery();

        // Locomoção dirigida pelo DESLOCAMENTO REAL (Sérgio,
        // 2026-12-21: "se ela parou de se movimentar fisicamente,
        // ela tem que parar de movimentar os pés"). Até esta correção
        // o valor reportado ao sim era a magnitude da velocidade
        // DESEJADA do steering (_smoothedVelocity) — intenção, não
        // movimento: contra um obstáculo ou borda, o passo era
        // grampeado a ~zero mas GirlSpeed seguia cheia, o ciclo de
        // passos avançava e ela "trocava o passo parada no lugar"
        // (visto por ele no celular e no vídeo do checkpoint,
        // andando para cima contra o fim do corredor). Agora o
        // controlador mede a distância que o corpo REALMENTE
        // percorreu em cada passo externo (posição do sim antes x
        // depois, já resolvidos NavMesh, piso de progresso e o
        // empurrão de AABBs do sim) e reporta só a velocidade medida
        // pelo medidor puro GirlLocomotionActivity (suavização +
        // histerese). O valor lido no passo é o acumulado até o frame
        // anterior — um frame de atraso, imperceptível, em troca de
        // nunca reportar intenção como movimento.
        private readonly GirlLocomotionActivity _locomotion = new GirlLocomotionActivity();
        private float _lastGirlX;
        private float _lastGirlZ;
        private bool _hasLastGirlPosition;

        // Piso de progresso no runtime (regra de Sérgio: "ela para de
        // voltar para trás"; playtest 2026-12-20, Yuna presa na face
        // sul da ilha central): a guarda pura do Core resolve o
        // destino (waypoint lateral determinístico ao redor de
        // obstáculo largo + destino grampeado no piso) e grampeia o
        // passo final, porque o NavMesh sozinho roteava a Yuna de
        // volta ao redor da ilha e a amostragem através do AABB
        // flip-flopava a rota. Ativa só no Normal — mesma semântica
        // do piso na simulação pura (no Easy ela vagueia livre) — e
        // NUNCA em fuga de insetos (o Core já escolhe o vaso de fuga
        // respeitando o piso), admiração (ela está parada) ou
        // coreografia de saída (StepExitWalk dirige, sem passar por
        // este método). Sem exceção nova para follow/chamado.
        private GirlProgressGuard _progressGuard;

        // Protótipo QA do efeito "ela entrou na grama" (decisão de
        // Sérgio, 2026-12-21; atrás da flag QA, sem mudar o
        // comportamento padrão): com o modo QA ligado, a classe do
        // solo sob os pés dela (máscara por pixel da auditoria,
        // asset flowerhouse_ground_mask.bytes) dirige a intensidade
        // pura do GirlGrassEffect; o Runtime traduz em fade de alfa
        // na parte inferior do sprite (shader GirlGrassFade) +
        // afundamento do sprite. O HerdingPhaseManager lê
        // GrassEffectIntensity para o spike de distorção do painel.
        // Sem QA (jogador), nada disto existe: material padrão,
        // nenhum afundamento, nenhuma leitura de máscara.
        private GirlGrassEffect _grassEffect;
        private FlowerHouseGroundMask _groundMask;
        private Material _grassMaterial;
        private bool _grassPrototypeActive;
        private float _grassLogTimer;
        private float _frameDt;

        /// <summary>Intensidade 0..1 do efeito de grama (0 sem o protótipo).</summary>
        public float GrassEffectIntensity => _grassEffect?.Intensity ?? 0f;

        /// <summary>Classe do solo sob os pés dela (Unknown sem o protótipo).</summary>
        public FlowerHouseGroundClass GroundClassUnderFeet { get; private set; } = FlowerHouseGroundClass.Unknown;

        private float _sidestepSeconds;
        private Vector3 _sidestepDirection;
        private Vector3 _lastSampledDestination;
        private bool _hasSampledDestination;
        private NavMeshPath _probePath;
        private System.Func<float, float, bool> _navMeshReachablePredicate;
        private const float SidestepDurationSeconds = 0.45f;
        private const float DestinationHysteresisMeters = 0.35f;
        private const float PrimarySampleRadiusMeters = 1.0f;
        private const float FallbackSampleRadiusMeters = 4.0f;

        // Instrumentação QA temporária (diagnóstico da trava do
        // corredor leste da ilha, captura refL, 2026-12-21): retrato
        // do último frame da cadeia destino bruto -> resolvido ->
        // amostrado -> steering, emitido 1x/s como [QA_EVENT]
        // girl_trace via WebQaRuntime (no-op sem o modo QA). Não
        // altera NENHUMA decisão de movimento: só lê e registra.
        // Remover junto com EmitQaGirlTrace quando o diagnóstico
        // fechar.
        private float _traceRawX;
        private float _traceRawZ;
        private float _traceResolvedX;
        private float _traceResolvedZ;
        private float _traceSampledX;
        private float _traceSampledZ;
        private bool _traceSampledOk;
        private float _traceSteerX;
        private float _traceSteerZ;
        private bool _traceSteerHasPath;
        private GirlStuckAction _traceStuckAction = GirlStuckAction.None;
        private float _traceTargetDistance;
        private float _traceTimer;
        private const float QaGirlTraceIntervalSeconds = 1.0f;

        // Correria cômica da fuga dos insetinhos (Rodada B): o ciclo de
        // pulinhos visual acelera x1.4 sobre o ciclo da simulação, sem
        // tocar no ciclo lógico (o Core continua dono dele). Durante a
        // fuga o sprite usa as tiras yuna_flee_* (pose de medo com os
        // braços erguidos; fallback walk enquanto os PNGs não chegam),
        // reforçadas pelo pulinho extra e pelo balanço lateral.
        private const float FleeSkipCycleMultiplier = 1.4f;
        private float _visualSkipCycle;
        private float _lastSimSkipCycle;
        private bool _hasVisualSkipCycle;
        private AudioSource _footstepSource;
        private AudioClip _woodStepClipA;
        private AudioClip _woodStepClipB;
        private int _lastStepHalfCycle = -1;
        private int _lastExitStepIndex = -1;

        public NavMeshAgent Agent => _agent;
        public FlowerHouseFacingDirection CurrentFacing => _facing;

        // Instrumentação QA do piso de progresso (HerdingPhaseManager
        // emite [QA_EVENT] flowerhouse_regression com estes valores).
        // max = regressão bruta de posição; draw = drawdown desde a
        // âncora (stand despertado mais ao norte); rel = liberação
        // anti-soft-lock ativa.
        public float ProgressFloorZ => _progressGuard?.FloorZ ?? 0f;
        public float ProgressMaxZ => _progressGuard?.MaxZ ?? 0f;
        public float ProgressAnchorZ => _progressGuard?.AnchorZ ?? 0f;
        public float MaxRegressionMeters => _progressGuard?.MaxRegressionMeters ?? 0f;
        public float MaxAnchorDrawdownMeters => _progressGuard?.MaxAnchorDrawdownMeters ?? 0f;
        public bool ProgressReleaseActive => _progressGuard?.IsReleaseActive ?? false;

        public void Initialize(FlowerHouseSimulation sim, FlowerHouseSpriteLibrary sprites)
        {
            _sprites = sprites;
            _probePath = new NavMeshPath();
            _progressGuard = new GirlProgressGuard(sim.Layout, sim.GirlZ);
            _navMeshReachablePredicate = IsPointReachableOnCurrentNavMesh;

            // Âncora do piso (correção refK): a guarda só sobe o piso
            // quando o sim registra DESPERTAR de flor — este é o ponto
            // de observação. Vagar/admirar/contornar passam por
            // Observe(posição), que alimenta só as métricas. A exigência
            // do portão alimenta a válvula de liberação anti-soft-lock.
            _progressGuard.SetExitRequirement(sim.RequiredAwakenedForExit);
            sim.FlowerAwakened += OnFlowerAwakened;
            transform.position = new Vector3(sim.GirlX, 0f, sim.GirlZ);

            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.48f;
            _agent.height = 1.4f;
            _agent.speed = FlowerHouseSimulation.GirlSkipSpeed;
            _agent.acceleration = 14f;
            _agent.angularSpeed = 360f;
            _agent.stoppingDistance = 0.25f;
            _agent.autoBraking = true;
            _agent.updatePosition = false;
            _agent.updateRotation = false;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }

            Build2DSpriteView();
            BuildFootstepAudio();
            InitializeGrassPrototype();
        }

        // Liga o protótipo de grama SOMENTE no modo QA opt-in
        // (AGENTS.md §9/§14). Qualquer peça faltando (asset da
        // máscara, shader) desliga o protótipo com aviso — nunca
        // quebra a fase nem muda o caminho padrão.
        private void InitializeGrassPrototype()
        {
            if (!WebQaRuntime.Current.Enabled)
            {
                return;
            }

            var maskAsset = Resources.Load<TextAsset>("FlowerHouse/flowerhouse_ground_mask");
            _groundMask = maskAsset != null
                ? FlowerHouseGroundMask.TryCreateEmbedded(maskAsset.bytes)
                : null;
            Shader grassShader = Shader.Find("YunaLegend/FlowerHouse/GirlGrassFade");
            if (_groundMask == null || grassShader == null || _yunaRenderer == null)
            {
                Debug.LogWarning(
                    "[FlowerHouse] Protótipo de grama desligado: " +
                    $"mask={(_groundMask != null)} shader={(grassShader != null)} renderer={(_yunaRenderer != null)}");
                _groundMask = null;
                return;
            }

            _grassEffect = new GirlGrassEffect();
            _grassMaterial = new Material(grassShader);
            _grassMaterial.SetFloat("_GrassIntensity", 0f);
            _yunaRenderer.material = _grassMaterial;
            _grassPrototypeActive = true;
            WebQaRuntime.LogEvent("grass_fx_ready", "mask=auditoria-0.10m shader=GirlGrassFade");
        }

        // Um tick do efeito: fração do disco sólido sobre vegetação
        // -> alvo puro -> intensidade amortecida -> uniforme do
        // shader. O afundamento é aplicado no SyncVisuals (posição
        // local do sprite). Log [QA_EVENT] grass_fx a 2 Hz para a
        // captura do Mac conferir classe/intensidade frame a frame.
        private void TickGrassEffect(FlowerHouseSimulation sim)
        {
            if (!_grassPrototypeActive)
            {
                return;
            }

            GroundClassUnderFeet = _groundMask.ClassAt(sim.GirlX, sim.GirlZ);
            float fraction = _groundMask.VegetationFractionAround(
                sim.GirlX, sim.GirlZ, FlowerHouseSimulation.GirlRadius + 0.08f);
            float target = GirlGrassEffect.TargetIntensityForVegetationFraction(fraction);
            _grassEffect.Tick(target, _frameDt);
            if (_grassMaterial != null)
            {
                _grassMaterial.SetFloat("_GrassIntensity", _grassEffect.Intensity);
            }

            _grassLogTimer += _frameDt;
            if (_grassLogTimer >= 0.5f)
            {
                _grassLogTimer = 0f;
                WebQaRuntime.LogEvent(
                    "grass_fx",
                    $"pos=({sim.GirlX:F2},{sim.GirlZ:F2}) cls={GroundClassUnderFeet} " +
                    $"vegfrac={fraction:F2} target={target:F2} inten={_grassEffect.Intensity:F2}");
            }
        }

        // Ponto de observação da âncora: o sim desperta a flor
        // (RaiseBloomStage, transição 0 -> 1) e a guarda registra o
        // stand dela como progresso — é o único evento que sobe o piso.
        private void OnFlowerAwakened(int poiIndex, int awakenedCount)
        {
            _progressGuard?.ObserveAwakenedPoi(poiIndex);
        }

        public void StepWithNavMesh(FlowerHouseSimulation sim, float dt)
        {
            _frameDt = dt;
            if (sim.GirlState == GirlHerdingState.GoalReached)
            {
                SyncVisuals(sim, Vector3.zero);
                return;
            }

            bool shouldStop = sim.IsAdmiringFlower && sim.GirlState == GirlHerdingState.Distracted;
            if (shouldStop)
            {
                _stuckRecovery.Reset();
                _sidestepSeconds = 0f;
                _smoothedVelocity = Vector3.Lerp(_smoothedVelocity, Vector3.zero, Mathf.Clamp01(dt * 10f));
                sim.ApplyExternalGirlStep(sim.GirlX, sim.GirlZ, sim.GirlFacingX, sim.GirlFacingZ, 0f, dt);
                TickMeasuredLocomotion(sim, dt);
                SyncVisuals(sim, Vector3.zero);
                _traceRawX = sim.GirlTargetX;
                _traceRawZ = sim.GirlTargetZ;
                _traceResolvedX = _traceRawX;
                _traceResolvedZ = _traceRawZ;
                _traceSampledX = sim.GirlX;
                _traceSampledZ = sim.GirlZ;
                _traceSampledOk = false;
                _traceSteerX = sim.GirlX;
                _traceSteerZ = sim.GirlZ;
                _traceSteerHasPath = false;
                _traceStuckAction = GirlStuckAction.None;
                _traceTargetDistance = 0f;
                TickQaGirlTrace(sim, dt);
                return;
            }

            // A guarda observa a posição real todo frame (só as
            // MÉTRICAS de regressão/drawdown — o piso sobe apenas no
            // despertar de flor, via OnFlowerAwakened), mesmo nos
            // frames em que a imposição está desligada.
            _progressGuard.Observe(sim.GirlZ);

            Vector3 currentPos = new Vector3(sim.GirlX, 0f, sim.GirlZ);

            // Imposição do piso: Normal, fora de fuga/admiração/saída.
            // A admiração já retornou acima (shouldStop); GoalReached
            // idem. O destino resolvido (waypoint anti-flip-flop ou
            // destino grampeado no piso) alimenta amostragem, steering
            // E o detector de travamento — medir a distância até o
            // destino CRU faria o detector escalar para sempre quando
            // ela espera no piso com o alvo real ao sul.
            bool enforceProgressFloor = !sim.EasyMode && !sim.IsFleeing;
            Vector3 targetPos = new Vector3(sim.GirlTargetX, 0f, sim.GirlTargetZ);
            _traceRawX = targetPos.x;
            _traceRawZ = targetPos.z;
            if (enforceProgressFloor)
            {
                _progressGuard.ResolveTarget(
                    sim.GirlX, sim.GirlZ, targetPos.x, targetPos.z,
                    out float resolvedX, out float resolvedZ,
                    _navMeshReachablePredicate);
                targetPos = new Vector3(resolvedX, 0f, resolvedZ);
            }

            _traceResolvedX = targetPos.x;
            _traceResolvedZ = targetPos.z;

            // Detector de travamento (Core puro): destino longe e
            // deslocamento real ~zero por 0,8 s -> Repath; persistindo
            // -> passo lateral. Roda antes do repath para o Repath
            // forçar destino novo neste mesmo frame. Se o Sidestep
            // encontrar laterais e norte bloqueados por parede sólida,
            // converte em Repath sem empurrar (0, +1) contra a parede.
            float targetDistance = Vector3.Distance(currentPos, targetPos);
            GirlStuckAction stuckAction = _stuckRecovery.Tick(
                hasMoveTarget: true,
                targetDistance: targetDistance,
                girlX: sim.GirlX,
                girlZ: sim.GirlZ,
                dt: dt,
                sidestepSign: out float sidestepSign);
            Vector3 resolvedEscapeDir = Vector3.zero;
            bool hasResolvedEscape = false;
            if (stuckAction == GirlStuckAction.Sidestep && _progressGuard != null)
            {
                _progressGuard.ResolveEscapeDirection(
                    sim.GirlX, sim.GirlZ, sidestepSign, enforceProgressFloor,
                    out float escapeX, out float escapeZ);
                if (escapeX * escapeX + escapeZ * escapeZ > 0.01f)
                {
                    resolvedEscapeDir = new Vector3(escapeX, 0f, escapeZ);
                    hasResolvedEscape = true;
                }
                else
                {
                    stuckAction = _stuckRecovery.FallbackWhenEscapeBlocked();
                    _sidestepSeconds = 0f;
                    _sidestepDirection = Vector3.zero;
                }
            }

            _traceStuckAction = stuckAction;
            _traceTargetDistance = targetDistance;
            if (stuckAction == GirlStuckAction.Repath)
            {
                if (_agent != null && _agent.isOnNavMesh)
                {
                    _agent.ResetPath();
                }

                _hasSampledDestination = false;
                _repathCooldown = 0f;
            }

            _repathCooldown -= dt;
            if (_agent != null && _agent.isOnNavMesh && _repathCooldown <= 0f)
            {
                // Amostragem primária curta (1,0 m); só aumenta o raio
                // quando a busca de 1,0 m falha fora de obstáculo
                // expandido, garante destino no mesmo componente
                // alcançável do NavMesh e NUNCA chama SetDestination
                // com amostra falha / dentro de obstáculo.
                Vector3 destination = targetPos;
                bool targetInsideExpanded = _progressGuard != null
                    && _progressGuard.IsInsideExpandedObstacle(targetPos.x, targetPos.z);
                bool sampledOk = NavMesh.SamplePosition(targetPos, out NavMeshHit destHit, PrimarySampleRadiusMeters, NavMesh.AllAreas);
                if (!sampledOk && !targetInsideExpanded)
                {
                    sampledOk = NavMesh.SamplePosition(targetPos, out destHit, FallbackSampleRadiusMeters, NavMesh.AllAreas);
                }

                if (sampledOk && TryResolveSameComponentDestination(currentPos, destHit.position, out Vector3 connectedDestination))
                {
                    destination = connectedDestination;
                    _traceSampledOk = true;
                }
                else
                {
                    _traceSampledOk = false;
                }

                _traceSampledX = destination.x;
                _traceSampledZ = destination.z;

                if (_traceSampledOk)
                {
                    if (!_hasSampledDestination
                        || (destination - _lastSampledDestination).sqrMagnitude
                            > DestinationHysteresisMeters * DestinationHysteresisMeters)
                    {
                        _agent.SetDestination(destination);
                        _lastSampledDestination = destination;
                        _hasSampledDestination = true;
                    }
                }

                _repathCooldown = 0.14f;
            }

            Vector3 steerDir;
            if (_agent != null && _agent.isOnNavMesh && _agent.hasPath)
            {
                Vector3 nextCorner = _agent.steeringTarget;
                _traceSteerX = nextCorner.x;
                _traceSteerZ = nextCorner.z;
                _traceSteerHasPath = true;
                steerDir = new Vector3(nextCorner.x - currentPos.x, 0f, nextCorner.z - currentPos.z);
            }
            else
            {
                _traceSteerX = targetPos.x;
                _traceSteerZ = targetPos.z;
                _traceSteerHasPath = false;
                steerDir = new Vector3(targetPos.x - currentPos.x, 0f, targetPos.z - currentPos.z);
            }

            float distToCorner = steerDir.magnitude;
            if (distToCorner > 0.05f)
            {
                steerDir /= distToCorner;
            }
            else
            {
                steerDir = Vector3.zero;
            }

            if (stuckAction == GirlStuckAction.Sidestep)
            {
                if (_progressGuard != null)
                {
                    if (hasResolvedEscape)
                    {
                        _sidestepDirection = resolvedEscapeDir;
                        _sidestepSeconds = SidestepDurationSeconds;
                    }
                }
                else
                {
                    Vector3 baseDir = steerDir != Vector3.zero
                        ? steerDir
                        : new Vector3(sim.GirlFacingX, 0f, sim.GirlFacingZ);
                    if (baseDir == Vector3.zero)
                    {
                        baseDir = Vector3.forward;
                    }

                    baseDir.Normalize();
                    _sidestepDirection = new Vector3(-baseDir.z, 0f, baseDir.x) * sidestepSign;
                    _sidestepSeconds = SidestepDurationSeconds;
                }
            }

            if (_sidestepSeconds > 0f)
            {
                _sidestepSeconds -= dt;
                steerDir = _sidestepDirection;
            }

            float baseSpeed = sim.GirlState == GirlHerdingState.FollowingFairy
                ? FlowerHouseSimulation.GirlSkipSpeed
                : FlowerHouseSimulation.GirlDistractedSpeed;

            // Fuga dos insetinhos: a velocidade de distração ganha o
            // multiplicador de fuga do Core (x1.6) no NavMesh e na
            // velocidade manual; ao fim da perseguição volta ao normal.
            if (sim.IsFleeing)
            {
                baseSpeed *= FlowerHouseSimulation.FleeSpeedMultiplier;
            }

            if (_agent != null)
            {
                _agent.speed = baseSpeed;
            }

            float modulatedSpeed = baseSpeed * sim.CurrentSkipPose.SpeedMultiplier;
            Vector3 desiredVel = steerDir * modulatedSpeed;
            _smoothedVelocity = Vector3.Lerp(_smoothedVelocity, desiredVel, Mathf.Clamp01(dt * 7.5f));

            Vector3 nextPos = currentPos + _smoothedVelocity * dt;
            if (NavMesh.SamplePosition(nextPos, out NavMeshHit clampedHit, 1.2f, NavMesh.AllAreas))
            {
                nextPos = new Vector3(clampedHit.position.x, 0f, clampedHit.position.z);
            }

            // Última palavra do piso de progresso: nenhum passo cruza
            // o piso — nem o deslize da amostragem acima, nem o passo
            // lateral do destravamento (perpendicular ao steering,
            // pode apontar para o sul ao contornar um obstáculo).
            if (enforceProgressFloor)
            {
                float stepX = nextPos.x;
                float stepZ = nextPos.z;
                _progressGuard.ClampStep(sim.GirlX, sim.GirlZ, ref stepX, ref stepZ);
                nextPos = new Vector3(stepX, 0f, stepZ);
            }

            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.nextPosition = nextPos;
            }

            // O facing continua vindo da velocidade de steering (ela
            // olha para onde quer ir, mesmo encostada num obstáculo);
            // a VELOCIDADE reportada ao sim, não: é a medida do
            // deslocamento real acumulado pelo GirlLocomotionActivity
            // — é ela que alimenta GirlSpeed, o avanço do ciclo de
            // passos, a pose do rig e o som dos passinhos.
            float steerSpeed = _smoothedVelocity.magnitude;
            float faceX = steerSpeed > 0.1f ? _smoothedVelocity.x / steerSpeed : sim.GirlFacingX;
            float faceZ = steerSpeed > 0.1f ? _smoothedVelocity.z / steerSpeed : sim.GirlFacingZ;

            sim.ApplyExternalGirlStep(nextPos.x, nextPos.z, faceX, faceZ, _locomotion.EffectiveSpeedMetersPerSecond, dt);
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.nextPosition = new Vector3(sim.GirlX, 0f, sim.GirlZ);
            }

            TickMeasuredLocomotion(sim, dt);
            SyncVisuals(sim, _smoothedVelocity);
            TickQaGirlTrace(sim, dt);
        }

        private bool IsPointReachableOnCurrentNavMesh(float x, float z)
        {
            if (_agent == null || !_agent.isOnNavMesh)
            {
                return true;
            }

            Vector3 candidate = new Vector3(x, 0f, z);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit destHit, PrimarySampleRadiusMeters, NavMesh.AllAreas))
            {
                return false;
            }

            Vector3 origin = _agent.nextPosition;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit selfHit, 1.5f, NavMesh.AllAreas))
            {
                origin = selfHit.position;
            }

            if (_probePath == null)
            {
                _probePath = new NavMeshPath();
            }

            bool ok = NavMesh.CalculatePath(origin, destHit.position, NavMesh.AllAreas, _probePath);
            return ok && _probePath.status == NavMeshPathStatus.PathComplete;
        }

        private bool TryResolveSameComponentDestination(Vector3 currentPos, Vector3 sampledDest, out Vector3 connectedDest)
        {
            connectedDest = sampledDest;
            Vector3 origin = currentPos;
            if (NavMesh.SamplePosition(currentPos, out NavMeshHit selfHit, 1.5f, NavMesh.AllAreas))
            {
                origin = selfHit.position;
            }
            else if (_agent != null && _agent.isOnNavMesh)
            {
                origin = _agent.nextPosition;
            }

            if (_probePath == null)
            {
                _probePath = new NavMeshPath();
            }

            if (!NavMesh.CalculatePath(origin, sampledDest, NavMesh.AllAreas, _probePath))
            {
                return false;
            }

            if (_probePath.status == NavMeshPathStatus.PathComplete)
            {
                connectedDest = sampledDest;
                return true;
            }

            if (_probePath.status == NavMeshPathStatus.PathPartial)
            {
                Vector3[] corners = _probePath.corners;
                if (corners != null && corners.Length > 0)
                {
                    Vector3 last = corners[corners.Length - 1];
                    connectedDest = new Vector3(last.x, 0f, last.z);
                    return true;
                }
            }

            return false;
        }

        // Mede o deslocamento REAL que o passo externo realizou
        // (posição do sim agora x posição registrada no tick
        // anterior) e alimenta o medidor de locomoção. Roda DEPOIS
        // do ApplyExternalGirlStep para a medida já incluir todos os
        // grampos (amostragem do NavMesh, ClampStep do piso de
        // progresso e o empurrão de AABBs dentro do sim). No primeiro
        // tick só registra a referência, sem medir salto de teleporte.
        private void TickMeasuredLocomotion(FlowerHouseSimulation sim, float dt)
        {
            if (!_hasLastGirlPosition)
            {
                _lastGirlX = sim.GirlX;
                _lastGirlZ = sim.GirlZ;
                _hasLastGirlPosition = true;
                _locomotion.Tick(0f, dt);
                return;
            }

            float movedX = sim.GirlX - _lastGirlX;
            float movedZ = sim.GirlZ - _lastGirlZ;
            _lastGirlX = sim.GirlX;
            _lastGirlZ = sim.GirlZ;
            _locomotion.Tick(Mathf.Sqrt(movedX * movedX + movedZ * movedZ), dt);
        }

        // Emissão do girl_trace (1x/s de jogo). WebQaRuntime.LogEvent
        // é no-op sem o modo QA, então fora de captura o custo é um
        // acumulador de tempo. state: estado do sim + flags admire/
        // flee; stuck: última ação do GirlStuckRecovery + nível de
        // escalada + relógio da janela + segundos de sidestep ativos.
        private void TickQaGirlTrace(FlowerHouseSimulation sim, float dt)
        {
            _traceTimer += dt;
            if (_traceTimer < QaGirlTraceIntervalSeconds)
            {
                return;
            }

            _traceTimer = 0f;
            string state = sim.GirlState.ToString();
            if (sim.IsAdmiringFlower)
            {
                state += "+admire";
            }

            if (sim.IsFleeing)
            {
                state += "+flee";
            }

            WebQaRuntime.LogEvent(
                "girl_trace",
                $"t={sim.ElapsedSeconds:F1} " +
                $"pos=({sim.GirlX:F2},{sim.GirlZ:F2}) " +
                $"state={state} poi={sim.ActivePoiIndex} " +
                $"fairy=({sim.FairyX:F2},{sim.FairyZ:F2}) fdist={sim.DistanceBetweenFairyAndGirl():F2} " +
                $"callr={sim.EffectiveCallRadius:F2} calls={sim.TotalCallsCount} " +
                $"raw=({_traceRawX:F2},{_traceRawZ:F2}) " +
                $"res=({_traceResolvedX:F2},{_traceResolvedZ:F2}) " +
                $"smp=({_traceSampledX:F2},{_traceSampledZ:F2}) smpok={(_traceSampledOk ? 1 : 0)} " +
                $"steer=({_traceSteerX:F2},{_traceSteerZ:F2}) path={(_traceSteerHasPath ? 1 : 0)} " +
                $"floor={ProgressFloorZ:F2} anchor={ProgressAnchorZ:F2} rel={(ProgressReleaseActive ? 1 : 0)} " +
                $"stuck={_traceStuckAction} esc={_stuckRecovery.EscalationLevel} " +
                $"win={_stuckRecovery.StuckWindowElapsedSeconds:F2} side={_sidestepSeconds:F2} " +
                $"tdist={_traceTargetDistance:F2}");
        }



        /// <summary>
        /// Drives Yuna walking smoothly north through the open arched exit door into the moonlight.
        /// </summary>
        public void StepExitWalk(Vector3 worldPos, float elapsedSeconds, float alpha)
        {
            transform.position = worldPos;
            Sprite[] upFrames = _sprites.YunaWalkUpFrames;
            if (_yunaRenderer != null && upFrames != null && upFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(elapsedSeconds * 10f) % upFrames.Length;
                _yunaRenderer.sprite = upFrames[idx];
                _yunaRenderer.flipX = false;
                _yunaRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                // Camada superior também na saída (decisão de Sérgio,
                // 2026-12-21): ela cruza o portão VISÍVEL, na frente
                // da ilustração da treliça — só o fade a some no fim.
                _yunaRenderer.sortingOrder = FlowerHouseSpriteLibrary.GirlSortingOrderForZ(worldPos.z);
            }

            if (_shadowRenderer != null)
            {
                Color sc = _shadowRenderer.color;
                sc.a = 0.46f * Mathf.Clamp01(alpha);
                _shadowRenderer.color = sc;
            }

            if (_attentionHaloRenderer != null)
            {
                _attentionHaloRenderer.gameObject.SetActive(false);
            }

            int exitStep = Mathf.FloorToInt(elapsedSeconds * 3.4f);
            if (exitStep > _lastExitStepIndex && alpha > 0.15f && _footstepSource != null)
            {
                _lastExitStepIndex = exitStep;
                AudioClip clip = (exitStep & 1) == 0 ? _woodStepClipA : _woodStepClipB;
                if (clip != null)
                {
                    _footstepSource.pitch = ((exitStep & 1) == 0 ? 0.96f : 1.04f);
                    _footstepSource.PlayOneShot(clip, 0.34f * alpha);
                }
            }
        }

        private void Build2DSpriteView()
        {
            var shadowGo = new GameObject("YunaShadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.025f, -0.04f);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localScale = new Vector3(1.12f * GirlVisualScale, 0.70f * GirlVisualScale, 1f);
            _shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            _shadowRenderer.sprite = _sprites.CartoonShadow;
            _shadowRenderer.color = new Color(0.14f, 0.08f, 0.12f, 0.46f);
            _shadowRenderer.sortingOrder = -70;

            var spriteGo = new GameObject("Yuna2DSprite");
            spriteGo.transform.SetParent(transform, false);
            spriteGo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            spriteGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
            spriteGo.transform.localScale = Vector3.one * (0.96f * GirlVisualScale);
            _spriteRoot = spriteGo.transform;
            _yunaRenderer = spriteGo.AddComponent<SpriteRenderer>();

            // O halo é filho do sprite: posição e escala locais acompanham
            // GirlVisualScale automaticamente (proporcional, sem ajuste extra).
            var haloGo = new GameObject("AttentionHalo");
            haloGo.transform.SetParent(_spriteRoot, false);
            haloGo.transform.localPosition = new Vector3(0f, 2.38f, 0f);
            haloGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            _attentionHaloRenderer = haloGo.AddComponent<SpriteRenderer>();
            _attentionHaloRenderer.sprite = _sprites.SoftCircle;
            _attentionHaloRenderer.color = new Color(0.55f, 0.90f, 1.0f, 0.72f);
            haloGo.SetActive(false);
        }

        private void SyncVisuals(FlowerHouseSimulation sim, Vector3 velocity)
        {
            transform.position = new Vector3(sim.GirlX, 0f, sim.GirlZ);

            bool faceTargetLeft = false;
            if (velocity.sqrMagnitude > 0.04f)
            {
                _facing = FlowerHouseYunaRigState.ResolveFacing(velocity.x, velocity.z, _facing);
            }
            else if (sim.IsAdmiringFlower && sim.ActivePoiIndex >= 0 && sim.ActivePoiIndex < sim.Layout.FlowerPois.Count)
            {
                FlowerPoiSpec poi = sim.Layout.FlowerPois[sim.ActivePoiIndex];
                float dx = poi.X - sim.GirlX;
                faceTargetLeft = dx < -0.15f;
                _facing = FlowerHouseYunaRigState.ResolveFacing(dx, poi.Z - sim.GirlZ, _facing);
            }

            float maxSpeed = sim.GirlState == GirlHerdingState.FollowingFairy
                ? FlowerHouseSimulation.GirlSkipSpeed
                : FlowerHouseSimulation.GirlDistractedSpeed;
            if (sim.IsFleeing)
            {
                maxSpeed *= FlowerHouseSimulation.FleeSpeedMultiplier;
            }

            float normSpeed = Mathf.Clamp01(sim.GirlSpeed / Mathf.Max(0.01f, maxSpeed));

            // Ciclo visual: acompanha o ciclo da simulação, acelerando x1.4
            // durante a fuga (correria cômica) sem salto nas transições.
            if (!_hasVisualSkipCycle)
            {
                _visualSkipCycle = sim.GirlSkipCycle;
                _hasVisualSkipCycle = true;
            }
            else
            {
                float cycleDelta = sim.GirlSkipCycle - _lastSimSkipCycle;
                _visualSkipCycle += cycleDelta * (sim.IsFleeing ? FleeSkipCycleMultiplier : 1f);
            }

            _lastSimSkipCycle = sim.GirlSkipCycle;

            FlowerHouseYunaAnimFrame anim = FlowerHouseYunaRigState.EvaluateFrame(
                _facing,
                _visualSkipCycle,
                normSpeed,
                sim.GirlState,
                sim.IsAdmiringFlower,
                sim.ElapsedSeconds,
                faceTargetLeftWhenAdmiring: faceTargetLeft);

            Sprite[] strip = ResolveStrip(anim.Clip, anim.Facing, sim.IsFleeing);
            if (strip != null && strip.Length > 0)
            {
                int idx = Mathf.Clamp(anim.FrameIndex, 0, strip.Length - 1);
                _yunaRenderer.sprite = strip[idx];
            }

            _yunaRenderer.flipX = anim.FlipHorizontal;
            // Camada superior (decisão de Sérgio, 2026-12-21): o
            // corpo dela nunca desenha atrás do painel do jardim nem
            // de objeto algum da fase — ver FlowerHouseSortingPolicy.
            int order = FlowerHouseSpriteLibrary.GirlSortingOrderForZ(sim.GirlZ);
            _yunaRenderer.sortingOrder = order;

            // Na fuga, pulinho extra + balanço lateral de pânico reforçam
            // a pose de medo das tiras yuna_flee_*.
            float fleeHop = sim.IsFleeing ? Mathf.Abs(Mathf.Sin(_visualSkipCycle)) * 0.07f : 0f;

            // Protótipo de grama (só QA): tick do efeito ANTES de
            // posicionar o sprite, para o afundamento deste frame já
            // valer. Fora do QA, TickGrassEffect é no-op e o sink é 0.
            TickGrassEffect(sim);
            float grassSink = _grassPrototypeActive ? _grassEffect.SinkMeters : 0f;
            _spriteRoot.localPosition = new Vector3(0f, 0.03f + anim.SubtleHopY + fleeHop - grassSink, 0f);
            float fleeLean = sim.IsFleeing ? Mathf.Sin(_visualSkipCycle * 2f) * 3.5f : 0f;
            _spriteRoot.localRotation = FlowerHouseSpriteLibrary.CameraTilt * Quaternion.Euler(0f, 0f, fleeLean);

            if (_shadowRenderer != null)
            {
                _shadowRenderer.transform.localScale = new Vector3(
                    1.12f * GirlVisualScale * anim.ShadowScale,
                    0.70f * GirlVisualScale * anim.ShadowScale,
                    1f);
            }

            TickFootsteps(sim);

            if (_attentionHaloRenderer != null)
            {
                bool following = sim.GirlState == GirlHerdingState.FollowingFairy;
                _attentionHaloRenderer.gameObject.SetActive(following);
                if (following)
                {
                    float pulse = 0.40f + Mathf.Sin(sim.ElapsedSeconds * 5.2f) * 0.08f;
                    _attentionHaloRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
                    _attentionHaloRenderer.sortingOrder = order + 4;
                }
            }
        }

        private Sprite[] ResolveStrip(FlowerHouseYunaAnimClip clip, FlowerHouseFacingDirection facing, bool isFleeing)
        {
            // A fuga manda na tira: pose de medo na direção atual. O índice
            // continua vindo do mesmo ciclo visual (anim.FrameIndex), então
            // entrar e sair da fuga não salta a fase da animação.
            if (isFleeing)
            {
                return facing switch
                {
                    FlowerHouseFacingDirection.Up => _sprites.YunaFleeUpFrames,
                    FlowerHouseFacingDirection.Right or FlowerHouseFacingDirection.Left => _sprites.YunaFleeSideFrames,
                    _ => _sprites.YunaFleeDownFrames
                };
            }

            if (clip == FlowerHouseYunaAnimClip.Admire)
            {
                return _sprites.YunaAdmireFrames;
            }

            return facing switch
            {
                FlowerHouseFacingDirection.Up => _sprites.YunaWalkUpFrames,
                FlowerHouseFacingDirection.Right or FlowerHouseFacingDirection.Left => _sprites.YunaWalkSideFrames,
                _ => _sprites.YunaWalkDownFrames
            };
        }

        private void BuildFootstepAudio()
        {
            _footstepSource = gameObject.AddComponent<AudioSource>();
            _footstepSource.playOnAwake = false;
            _footstepSource.spatialBlend = 0f;
            _footstepSource.volume = 0.38f;
            _woodStepClipA = CreateWoodFootstepClip("YunaConservatoryStepA", 255f, 101);
            _woodStepClipB = CreateWoodFootstepClip("YunaConservatoryStepB", 278f, 202);
        }

        private void TickFootsteps(FlowerHouseSimulation sim)
        {
            if (_footstepSource == null || sim.IsAdmiringFlower || sim.GirlSpeed < 0.35f)
            {
                return;
            }

            int halfCycle = Mathf.FloorToInt(sim.GirlSkipCycle / Mathf.PI);
            if (halfCycle <= _lastStepHalfCycle)
            {
                return;
            }

            bool playSound = _lastStepHalfCycle >= 0;
            _lastStepHalfCycle = halfCycle;
            if (!playSound)
            {
                return;
            }

            bool left = (halfCycle & 1) == 0;
            AudioClip clip = left ? _woodStepClipA : _woodStepClipB;
            if (clip != null)
            {
                // Passinhos mais rápidos e presentes durante a fuga cômica.
                float fleePitch = sim.IsFleeing ? 1.18f : 1f;
                _footstepSource.pitch = ((left ? 0.96f : 1.04f) + Random.Range(-0.02f, 0.02f)) * fleePitch;
                float volume = sim.IsFleeing
                    ? 0.46f
                    : (sim.GirlState == GirlHerdingState.FollowingFairy ? 0.42f : 0.30f);
                _footstepSource.PlayOneShot(clip, volume);
            }
        }

        private static AudioClip CreateWoodFootstepClip(string name, float baseFreq, int seed)
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * 0.075f);
            float[] data = new float[samples];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 3.4f) * Mathf.Clamp01(norm * 50f);
                float woodBody = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                               + Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.86f) * t) * 0.26f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.52f + noise * 0.48f;
                float tap = lp * Mathf.Pow(1f - norm, 5.2f) * 0.45f;
                data[i] = Mathf.Clamp((woodBody + tap) * env * 0.80f, -0.9f, 0.9f);
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
