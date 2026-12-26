using System;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Pure deterministic simulation for "A Casa de Flores":
    /// - Player controls Nanda (360-degree flight + magical attention call).
    /// - Yuna runs an autonomous herding FSM (Distracted <-> FollowingFairy -> GoalReached)
    ///   representing joyful ADHD/autistic hyperfocus on flowers with zero stress or game-over.
    /// </summary>
    public sealed class FlowerHouseSimulation : IStageSimulation<FlowerHouseInputFrame>
    {
        public const float FairyFlySpeed = 5.40f;
        public const float FairyVerticalSpeed = 2.40f;
        public const float FairyMinY = 0.95f;
        public const float FairyMaxY = 2.85f;
        public const float FairyRadius = 0.32f;

        public const float GirlSkipSpeed = 2.65f;
        public const float GirlDistractedSpeed = 2.95f;
        public const float GirlRadius = 0.36f;

        // Raio de erosão do bake do NavMesh runtime (FlowerHouseNavMeshBuilder):
        // igual ao raio da Yuna. O acréscimo anterior (+0,06) erodia os
        // corredores mais estreitos do jardim para 0,26 m (pinch Z53–55) e
        // 0,36 m (slot dos bancos) livres — 2–3 voxels do bake — e a
        // navegação runtime prendia a Yuna no vão sul da fonte (playtest
        // 2026-12-20, 12/20 flores). Com a erosão igual ao raio dela, todo
        // corredor de travessia mantém >= 0,38 m livres e o empurrão sólido
        // (GirlRadius + 0,08, em ApplyExternalGirlStep) segue como a
        // autoridade de colisão do centro dela.
        public const float NavMeshAgentRadius = GirlRadius;

        // Presets de balanceamento (auditoria 2026-12-20, item 10): Normal
        // pede chamados mais frequentes (foco 5,6 -> 4,6 s); Easy (toggle
        // global YunaLegend.EasyMode) alonga o foco para 8,0 s. Sem fail
        // state nos dois modos.
        // Raio do chamado (decisão de Sérgio, 2026-12-21 00:13): a fase
        // cresceu de 27 m para 71,3 m de profundidade e o raio antigo
        // (7,2/9,0) obrigava a fada a fazer shuttle até perto da Yuna
        // para chamar — ela precisa GUIAR a partir da flor de destino,
        // não ir e voltar. Normal 7,2 -> 10,5 m; Easy 9,0 -> 13,0 m.
        public const float CallRadius = 10.5f;
        public const float EasyCallRadius = 13.0f;
        public const float CallCooldownSeconds = 0.55f;
        // Rodada 2 (playtest 2026-12-20): no Normal, um chamado que ACERTA
        // impõe um relaxamento longo até o próximo chamado; chamado no vazio
        // consome só o cooldown curto anti-spam (CallCooldownSeconds). No
        // Easy nada muda: acerto e erro consomem apenas os 0,55 s.
        // Rodada A do refinamento (2026-12-20): Sérgio achou 20 s alto
        // demais; o relaxamento do acerto cai para 9 s. A fada "regente"
        // recompensa o ritmo: acertar um chamado até 0,4 s depois de o
        // relaxamento expirar reduz o próximo relaxamento em 1,5 s (7,5 s).
        public const float NormalCallCooldownSeconds = 9.0f;
        public const float RhythmBonusWindowSeconds = 0.4f;
        public const float RhythmBonusSeconds = 1.5f;
        public const float CallPulseDuration = 0.85f;

        // Teimosia leve (Rodada A): no Normal, Yuna segue a fada com menos
        // ímpeto — encantada pelas flores, sem pressa. Easy mantém ×1,0.
        public const float NormalFollowSpeedMultiplier = 0.85f;

        // Piso de progresso (Rodada A): Yuna nunca escolhe flor atrás do
        // maior Z já alcançado menos esta tolerância; ela pula de lado e
        // para frente, sem desfazer o caminho percorrido.
        public const float ProgressFloorToleranceMeters = 1.0f;

        // Insetinhos cômicos (Rodada B, desenho aprovado por Sérgio em
        // 2026-12-20): admirar uma flor com moradores por 2,0 s contínuos
        // faz os insetos saírem zumbindo atrás da Yuna a 3,4 m/s (acima
        // da caminhada dela, abaixo da fuga). Ao chegarem a 1,2 m, ela
        // foge correndo a ×1,6 para outro vaso, sem retroceder do piso
        // de progresso. A perseguição dura no máximo 4 s; depois o
        // inseto volta para a flor dele. Cada flor recarrega em 25 s e
        // só existe uma perseguição ativa por vez. No Easy, insetos
        // nunca saem. Sem dano nem perda de progresso: é comédia.
        public const float InsectAdmireTriggerSeconds = 2.0f;
        public const float InsectSpeed = 3.4f;
        public const float InsectCatchRadius = 1.2f;
        public const float FleeSpeedMultiplier = 1.6f;
        public const float InsectChaseTimeoutSeconds = 4.0f;
        public const float InsectPoiCooldownSeconds = 25.0f;

        public const float BaseFocusDuration = 4.60f;
        public const float EasyFocusDuration = 8.0f;
        public const float FarFairyDistance = 6.20f;
        public const float FarFocusDecayMultiplier = 2.15f;
        public const float FreshCallImmunitySeconds = 0.85f;
        public const float FairyArrivalRadius = 1.15f;
        public const float ExitGateFairyRadius = 5.5f;
        // Deslocamento mínimo (m) desde o início do seguimento para a
        // "chegada na fada" valer: chamado com a fada já em cima dela
        // (<= raio de chegada) não é chegada — é deslocamento zero, e
        // matar o seguimento no mesmo tick com cooldown longo era o
        // que a sonda do playtest do jardim13 provou (2026-12-22).
        public const float MinFollowTravelForArrivalMeters = 1.0f;
        // Quebra do seguimento por distração (regra 36, decisão de Sérgio
        // no playtest do jardim15, 2026-12-22): seguir a fada não é
        // absoluto — passado um tempo seguindo, a distração vence e ela
        // vai admirar a flor mais próxima. O atraso varia por chamado
        // (razão áurea sobre TotalCallsCount: determinístico, sem RNG)
        // entre base e base+spread; no Easy a janela é bem mais longa
        // ("ainda mais quando não está no easy" — palavras dele).
        public const float FollowDistractionBaseSeconds = 3.2f;
        public const float FollowDistractionSpreadSeconds = 3.4f;
        public const float EasyFollowDistractionBaseSeconds = 6.5f;
        public const float EasyFollowDistractionSpreadSeconds = 5.0f;
        public const float FollowStuckGiveUpSeconds = 2.0f;
        public const float FollowStuckMoveEpsilonMeters = 0.10f;

        public const float PoiVisionRadius = 12.50f;
        public const float AdmireDurationSeconds = 3.20f;

        private readonly FlowerHouseLayout _layout;
        private readonly int[] _bloomStages;
        private readonly float[] _insectCooldowns;
        private float _admireTimer;
        private float _admireContinuousSeconds;
        private InsectState _insectState;
        private float _insectX;
        private float _insectZ;
        private int _insectHomePoiIndex;
        private float _chaseElapsedSeconds;
        private bool _isFleeing;
        private int _fleeFromPoiIndex;
        private int _fleeToPoiIndex;
        private float _freshCallTimer;
        private float _followAnchorX;
        private float _followAnchorZ;
        private float _followStillSeconds;
        private float _followTravelMeters;
        private float _followElapsedSeconds;
        private float _followLastX;
        private float _followLastZ;
        private int _activePoiIndex = -1;
        private int _lastVisitedPoiIndex = -1;
        private float _maxGirlZ;
        private float _beatWindowTimer;
        private bool _cooldownWasLongHit;
        private bool _commentPendingOnArrive;
        private int _awakenedCount;

        public FlowerHouseLayout Layout => _layout;

        public bool EasyMode { get; }
        public float FocusDuration => EasyMode ? EasyFocusDuration : BaseFocusDuration;
        public float EffectiveCallRadius => EasyMode ? EasyCallRadius : CallRadius;
        // Cooldown base do acerto (sem o bônus rítmico): 9 s no Normal.
        public float EffectiveCallCooldownSeconds => EasyMode ? CallCooldownSeconds : NormalCallCooldownSeconds;

        // Janela do bônus rítmico: ativa por 0,4 s logo após um relaxamento
        // longo expirar (só Normal). Acertar o chamado dentro dela reduz o
        // próximo relaxamento para 7,5 s.
        public bool CallBeatWindowActive => !EasyMode && _beatWindowTimer > 0f;

        // Piso de progresso: maior Z alcançado pela Yuna menos a tolerância.
        public float ProgressFloorZ => _maxGirlZ - ProgressFloorToleranceMeters;

        // Florescimento: estágios 0 (botão), 1 (aberta), 2 (luminosa).
        public int TotalFlowerCount => _layout.FlowerPois.Count;
        public int AwakenedFlowerCount => _awakenedCount;

        // Referência interna de progresso (2/3 do total no Normal, zero
        // no Easy), usada apenas pela válvula anti-soft-lock do
        // GirlProgressGuard. NÃO é mais exigência da porta: desde a
        // decisão de Sérgio de 2026-12-22 (playtest do jardim11), a
        // porta sempre sai — pisou na entrada, faz a transição, sem
        // número X ou Y de flores. É um cabo de guerra: a curiosidade
        // dela tenta visitar o máximo de flores, e o objetivo da fada
        // é o pastoreio — levá-la para fora a todo custo.
        public int RequiredAwakenedForExit => EasyMode ? 0 : (TotalFlowerCount * 2 + 2) / 3;

        public int GetFlowerBloomStage(int poiIndex)
        {
            if (poiIndex < 0 || poiIndex >= _bloomStages.Length)
            {
                return 0;
            }

            return _bloomStages[poiIndex];
        }

        public float ElapsedSeconds { get; private set; }
        public bool IsComplete => GirlState == GirlHerdingState.GoalReached;

        // Playable Fairy (Nanda) state
        public float FairyX { get; private set; }
        public float FairyY { get; private set; }
        public float FairyZ { get; private set; }
        public float FairyFacingX { get; private set; }
        public float FairyFacingZ { get; private set; }
        public float CallCooldownRemaining { get; private set; }
        public float CallPulseTimer { get; private set; }
        public float CallPulseNormalized => CallPulseTimer > 0f ? 1f - (CallPulseTimer / CallPulseDuration) : 0f;
        public int TotalCallsCount { get; private set; }

        // Autonomous Girl (Yuna) FSM state
        public GirlHerdingState GirlState { get; private set; }
        public float GirlX { get; private set; }
        public float GirlZ { get; private set; }
        public float GirlFacingX { get; private set; }
        public float GirlFacingZ { get; private set; }
        public float GirlSpeed { get; private set; }
        public float GirlSkipCycle { get; private set; }
        public float GirlTargetX { get; private set; }
        public float GirlTargetZ { get; private set; }
        public float FocusRemaining { get; private set; }
        public float FocusNormalized => Math.Max(0f, Math.Min(1f, FocusRemaining / FocusDuration));
        public bool IsAdmiringFlower { get; private set; }
        public int ActivePoiIndex => _activePoiIndex;
        public int LastVisitedPoiIndex => _lastVisitedPoiIndex;
        public GirlSkipPose CurrentSkipPose { get; private set; }

        // Insetinho (Rodada B): no máximo um ativo por vez. O Runtime
        // desenha a abelhinha em (InsectX, InsectZ) enquanto InsectActive;
        // durante a fuga (IsFleeing) a velocidade de solo da Yuna é
        // GirlDistractedSpeed * FleeSpeedMultiplier.
        public bool InsectActive => _insectState != InsectState.Idle;
        public InsectState InsectState => _insectState;
        public float InsectX => _insectX;
        public float InsectZ => _insectZ;
        public int InsectHomePoiIndex => _insectHomePoiIndex;
        public bool IsFleeing => _isFleeing;
        public int FleeTargetPoiIndex => _isFleeing ? _fleeToPoiIndex : -1;

        public event Action<GirlHerdingState> GirlStateChanged;
        public event Action<float, float> FairyCalled;
        public event Action<int> FlowerAdmired;
        public event Action GoalReached;

        // Yuna chegou a uma nova flor após um pulo lateral e começou a
        // admirar: o Runtime exibe um comentário poético dela.
        public event Action<int> GirlCommented;

        // Uma flor saiu do estágio 0 (botão) para 1 (aberta/despertada).
        public event Action<int, int> FlowerAwakened;

        // Os insetinhos da flor saíram zumbindo atrás da Yuna.
        public event Action<int> InsectsReleased;

        // O inseto alcançou a Yuna e ela foge correndo para outro vaso
        // (flor de origem, flor de destino).
        public event Action<int, int> GirlFleeing;

        // A perseguição acabou (chegada ao vaso de fuga, chamado da fada
        // ou timeout de 4 s) e o inseto está voltando para a flor dele.
        public event Action<int> InsectChaseEnded;

        public FlowerHouseSimulation(FlowerHouseLayout layout = null, bool easyMode = false)
        {
            _layout = layout ?? FlowerHouseLayout.CreateDefault();
            _bloomStages = new int[_layout.FlowerPois.Count];
            _insectCooldowns = new float[_layout.FlowerPois.Count];
            EasyMode = easyMode;
            Reset();
        }

        public void Reset()
        {
            ElapsedSeconds = 0f;
            FairyX = _layout.FairyStartX;
            FairyY = _layout.FairyStartY;
            FairyZ = _layout.FairyStartZ;
            FairyFacingX = 0f;
            FairyFacingZ = 1f;
            CallCooldownRemaining = 0f;
            CallPulseTimer = 0f;
            TotalCallsCount = 0;
            _beatWindowTimer = 0f;
            _cooldownWasLongHit = false;

            GirlX = _layout.GirlStartX;
            GirlZ = _layout.GirlStartZ;
            GirlFacingX = 0f;
            GirlFacingZ = 1f;
            GirlSpeed = 0f;
            GirlSkipCycle = 0f;
            FocusRemaining = 0f;
            IsAdmiringFlower = false;
            _admireTimer = 0f;
            _admireContinuousSeconds = 0f;
            _insectState = InsectState.Idle;
            _insectX = 0f;
            _insectZ = 0f;
            _insectHomePoiIndex = -1;
            _chaseElapsedSeconds = 0f;
            _isFleeing = false;
            _fleeFromPoiIndex = -1;
            _fleeToPoiIndex = -1;
            Array.Clear(_insectCooldowns, 0, _insectCooldowns.Length);
            _freshCallTimer = 0f;
            _activePoiIndex = -1;
            _lastVisitedPoiIndex = -1;
            _maxGirlZ = GirlZ;
            _commentPendingOnArrive = false;
            Array.Clear(_bloomStages, 0, _bloomStages.Length);
            _awakenedCount = 0;

            GirlState = GirlHerdingState.Distracted;
            SelectNextFlowerPoi();
            CurrentSkipPose = GirlSkipLocomotion.Evaluate(0f, 0f, GirlState, false, 0f);
        }

        public void Advance(FlowerHouseInputFrame input, float dt)
        {
            Step(input, dt, driveGirlDirectly: true);
        }

        /// <summary>
        /// Advances one simulation tick. When driven by Unity's NavMeshAgent in Runtime,
        /// pass driveGirlDirectly: false and supply the agent's ground position via ApplyExternalGirlStep().
        /// </summary>
        public void Step(FlowerHouseInputFrame input, float dt, bool driveGirlDirectly = true)
        {
            if (dt <= 0f)
            {
                return;
            }

            dt = Math.Min(dt, 0.05f);
            ElapsedSeconds += dt;

            UpdateFairyFlight(input, dt);
            UpdateFairyCall(input, dt);
            TickInsectCooldowns(dt);

            if (GirlState == GirlHerdingState.GoalReached)
            {
                GirlSpeed = 0f;
                CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 0f, GirlState, false, ElapsedSeconds);
                UpdateInsects(dt);
                return;
            }

            UpdateGirlFsm(dt);

            if (driveGirlDirectly)
            {
                StepGirlPureGroundMovement(dt);
            }

            UpdateInsects(dt);
            TrackProgressFloor();
            CheckGoalReached();
        }

        private void TrackProgressFloor()
        {
            if (GirlZ > _maxGirlZ)
            {
                _maxGirlZ = GirlZ;
            }
        }

        /// <summary>
        /// Syncs the ground position computed by Unity's NavMeshAgent back into the pure simulation.
        /// </summary>
        public void ApplyExternalGirlStep(float newX, float newZ, float facingX, float facingZ, float speed, float dt)
        {
            float clampedX = Clamp(newX, _layout.MinX + GirlRadius + 0.35f, _layout.MaxX - GirlRadius - 0.35f);
            float clampedZ = Clamp(newZ, _layout.MinZ + GirlRadius + 0.35f, _layout.MaxZ - GirlRadius - 0.35f);

            // Enforce solid AABB push against EVERY obstacle even when driven by Unity NavMeshAgent
            // matched 1:1 with NavMesh agentRadius so Yuna never clips AND never deadlocks in corridors.
            // A ejeção de dentro da caixa segue a ordem de Sérgio
            // (2026-12-20): lateral primeiro, depois norte, NUNCA sul —
            // resolver travamento descendo era o que a fazia "voltar"
            // presa nas laterais (preferGirlEscapeEjection: true).
            float solidRadius = GirlRadius + 0.08f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _layout.Obstacles.Count; i++)
                {
                    FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                    ResolveAabbPush(ref clampedX, ref clampedZ, obs.CenterX, obs.CenterZ, obs.HalfWidth, obs.HalfDepth, solidRadius, preferGirlEscapeEjection: true);
                }
            }

            GirlX = Clamp(clampedX, _layout.MinX + GirlRadius + 0.35f, _layout.MaxX - GirlRadius - 0.35f);
            GirlZ = Clamp(clampedZ, _layout.MinZ + GirlRadius + 0.35f, _layout.MaxZ - GirlRadius - 0.35f);
            if (facingX * facingX + facingZ * facingZ > 0.001f)
            {
                GirlFacingX = facingX;
                GirlFacingZ = facingZ;
            }

            GirlSpeed = Math.Max(0f, speed);
            float maxSpeed = GirlState == GirlHerdingState.FollowingFairy
                ? GirlSkipSpeed
                : GirlDistractedSpeed * (_isFleeing ? FleeSpeedMultiplier : 1f);
            float normSpeed = Clamp01(GirlSpeed / Math.Max(0.01f, maxSpeed));
            GirlSkipCycle += GirlSpeed * dt * 3.15f;
            CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, normSpeed, GirlState, IsAdmiringFlower, ElapsedSeconds);
            TrackProgressFloor();
            CheckGoalReached();
        }

        /// <summary>
        /// Syncs an externally constrained fairy ground position back into the
        /// pure simulation (Runtime applies the camera framing limit: the
        /// fairy may never leave the visible window). Clamped to the layout
        /// bounds with the same FairyRadius margin UpdateFairyFlight uses;
        /// altitude and facing are untouched.
        /// </summary>
        public void ApplyExternalFairyPosition(float x, float z)
        {
            FairyX = Clamp(x, _layout.MinX + FairyRadius, _layout.MaxX - FairyRadius);
            FairyZ = Clamp(z, _layout.MinZ + FairyRadius, _layout.MaxZ - FairyRadius);
        }

        public float DistanceBetweenFairyAndGirl()
        {
            float dx = FairyX - GirlX;
            float dz = FairyZ - GirlZ;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private void UpdateFairyFlight(FlowerHouseInputFrame input, float dt)
        {
            float mag = (float)Math.Sqrt(input.MoveX * input.MoveX + input.MoveZ * input.MoveZ);
            if (mag > 0.05f)
            {
                float nx = input.MoveX / Math.Max(1f, mag);
                float nz = input.MoveZ / Math.Max(1f, mag);
                float targetX = Clamp(FairyX + nx * FairyFlySpeed * dt, _layout.MinX + FairyRadius, _layout.MaxX - FairyRadius);
                float targetZ = Clamp(FairyZ + nz * FairyFlySpeed * dt, _layout.MinZ + FairyRadius, _layout.MaxZ - FairyRadius);

                // Fairy flies freely OVER low furniture, colliding ONLY with tall walls/pillars (BlocksFairyFlight).
                for (int i = 0; i < _layout.Obstacles.Count; i++)
                {
                    FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                    if (!obs.BlocksFairyFlight)
                    {
                        continue;
                    }

                    ResolveAabbPush(ref targetX, ref targetZ, obs.CenterX, obs.CenterZ, obs.HalfWidth, obs.HalfDepth, FairyRadius, preferGirlEscapeEjection: false);
                }

                FairyX = targetX;
                FairyZ = targetZ;
                FairyFacingX = nx;
                FairyFacingZ = nz;
            }

            if (Math.Abs(input.AltitudeInput) > 0.05f)
            {
                FairyY = Clamp(FairyY + input.AltitudeInput * FairyVerticalSpeed * dt, FairyMinY, FairyMaxY);
            }
        }

        private void UpdateFairyCall(FlowerHouseInputFrame input, float dt)
        {
            if (_beatWindowTimer > 0f)
            {
                _beatWindowTimer = Math.Max(0f, _beatWindowTimer - dt);
            }

            if (CallCooldownRemaining > 0f)
            {
                CallCooldownRemaining = Math.Max(0f, CallCooldownRemaining - dt);
                if (CallCooldownRemaining <= 0f && _cooldownWasLongHit && !EasyMode)
                {
                    // O relaxamento longo acabou de expirar: abre a janela
                    // do bônus rítmico (0,4 s) da fada regente.
                    _beatWindowTimer = RhythmBonusWindowSeconds;
                    _cooldownWasLongHit = false;
                }
            }

            if (CallPulseTimer > 0f)
            {
                CallPulseTimer = Math.Max(0f, CallPulseTimer - dt);
            }

            if (_freshCallTimer > 0f)
            {
                _freshCallTimer = Math.Max(0f, _freshCallTimer - dt);
            }

            if (!input.CallPressed || CallCooldownRemaining > 0f || GirlState == GirlHerdingState.GoalReached)
            {
                return;
            }

            CallPulseTimer = CallPulseDuration;
            TotalCallsCount++;
            FairyCalled?.Invoke(FairyX, FairyZ);

            float dist = DistanceBetweenFairyAndGirl();
            if (dist <= EffectiveCallRadius)
            {
                // Acerto: consome o relaxamento longo (9 s no Normal, ou
                // 7,5 s se o chamado caiu na janela do bônus rítmico;
                // no Easy, EffectiveCallCooldownSeconds == 0,55 s).
                bool rhythmBonus = CallBeatWindowActive;
                CallCooldownRemaining = rhythmBonus
                    ? NormalCallCooldownSeconds - RhythmBonusSeconds
                    : EffectiveCallCooldownSeconds;
                _cooldownWasLongHit = !EasyMode;
                _beatWindowTimer = 0f;
                IsAdmiringFlower = false;
                _admireTimer = 0f;
                _admireContinuousSeconds = 0f;
                _commentPendingOnArrive = false;

                // Chamado bem-sucedido encerra a perseguição na hora: o
                // inseto volta para a flor dele e a fuga é cancelada.
                if (_insectState == InsectState.Chasing)
                {
                    EndInsectChase();
                }

                _isFleeing = false;
                FocusRemaining = FocusDuration;
                _followAnchorX = GirlX;
                _followAnchorZ = GirlZ;
                _followStillSeconds = 0f;
                _followTravelMeters = 0f;
                _followElapsedSeconds = 0f;
                _followLastX = GirlX;
                _followLastZ = GirlZ;
                _freshCallTimer = FreshCallImmunitySeconds;
                GirlTargetX = FairyX;
                GirlTargetZ = FairyZ;
                TransitionGirlState(GirlHerdingState.FollowingFairy);
            }
            else
            {
                // Chamado no vazio: só o cooldown curto anti-spam, para um
                // erro de posicionamento não custar os 9 s do Normal. A
                // expiração do cooldown curto não abre janela de bônus.
                CallCooldownRemaining = CallCooldownSeconds;
                _cooldownWasLongHit = false;
            }
        }

        private void UpdateGirlFsm(float dt)
        {
            if (GirlState == GirlHerdingState.FollowingFairy)
            {
                // Deslocamento real acumulado neste seguimento (base da
                // guarda de chegada: sem viagem, não há chegada).
                float travelDx = GirlX - _followLastX;
                float travelDz = GirlZ - _followLastZ;
                _followTravelMeters += (float)Math.Sqrt(travelDx * travelDx + travelDz * travelDz);
                _followLastX = GirlX;
                _followLastZ = GirlZ;

                // Corrida de saída (correção pós-playtest do jardim10,
                // Sérgio, 2026-12-22): com a Nanda posicionada na zona
                // do portão, o destino do seguimento é a SAÍDA, não a
                // fada — e a chegada na fada não encerra o seguimento.
                // Sem isto, se a fada para um pouco antes do portão
                // (a posição natural de quem guia), a Yuna "chega" nela
                // antes de entrar no raio da saída, vira Distracted e a
                // seleção de flores a manda de volta para o sul: ela
                // nunca sai da sala. Quem decide na porta é o
                // CheckGoalReached: pisou na entrada, sai (qualquer
                // estado, sem exigência de flores — decisão de Sérgio
                // de 2026-12-22).
                // A corrida de saída vale sempre que a fada está na
                // zona do portão e ao alcance do chamado — sem anel de
                // distância da Yuna até a saída. O anel antigo (ela a
                // <= 6,0 m da porta) deixava o trecho final fora da
                // corrida: o destino voltava a ser a fada, a chegada
                // nela encerrava o seguimento e ela voltava às flores
                // a poucos metros da porta, em loop — o "trava na
                // saída" do playtest do jardim13 (Sérgio, 2026-12-22).
                // Pela regra nº 1 dele, a porta é absoluta: com a fada
                // no portão, o destino é a PORTA e ela sai. Abandono
                // segue existindo onde ele mora: fada FORA do alcance
                // do chamado (aí o foco queima normalmente — o teste
                // FollowGiveUp cobre a fada que foge do raio).
                bool exitRun = FairyIsAtExitGate()
                    && DistanceBetweenFairyAndGirl() <= EffectiveCallRadius;
                if (exitRun)
                {
                    GirlTargetX = _layout.ExitX;
                    GirlTargetZ = _layout.ExitZ;
                }
                else
                {
                    // Follow ground projection of Nanda's position
                    GirlTargetX = FairyX;
                    GirlTargetZ = FairyZ;
                }

                float distToFairy = DistanceBetweenFairyAndGirl();

                // Chegou na fada: a perseguição cumpriu o papel — ela
                // passa a admirar a flor próxima do destino, pela seleção
                // que respeita o piso de progresso. Na corrida de saída
                // a chegada na fada NÃO vale (o destino é a porta e o
                // CheckGoalReached decide quando ela pisar na entrada).
                if (distToFairy <= FairyArrivalRadius && !exitRun
                    && _followTravelMeters >= MinFollowTravelForArrivalMeters)
                {
                    FocusRemaining = 0f;
                    TransitionGirlState(GirlHerdingState.Distracted);
                    SelectNextFlowerPoi();
                    return;
                }

                // Seguimento até chegar (decisão de Sérgio, 2026-12-21,
                // playtest do jardim9): enquanto a fada estiver dentro do
                // raio do chamado, o foco NÃO queima. A janela antiga de
                // 4,6 s — com queima de 2,15x quando a fada estava longe,
                // ou seja, ~2,1 s reais justamente quando ela precisava
                // atravessar — não dava tempo de sair do lugar e criava o
                // vai-e-volta. O foco só queima, acelerado, se a fada sair
                // do raio e abandoná-la.
                if (!exitRun && distToFairy > EffectiveCallRadius)
                {
                    FocusRemaining = Math.Max(0f, FocusRemaining - dt * FarFocusDecayMultiplier);
                }

                // MAS seguir para sempre também estava errado (regra 36,
                // decisão de Sérgio no playtest do jardim15, 2026-12-22,
                // que revisita a frase final da decisão de 2026-12-21):
                // com o seguimento confiável, ela passou a seguir a fada
                // o tempo todo e a impressão de TDAH sumiu — "tem que
                // seguir por algum tempo, mas em alguns momentos ela deve
                // parar de seguir e admirar a flor mais próxima; é o
                // equilíbrio finíssimo entre seguir e admirar". A quebra
                // NÃO vale na corrida de saída: na porta manda a regra 33
                // (a fada no portão a tira da fase, sem distração).
                if (!exitRun)
                {
                    _followElapsedSeconds += dt;
                    if (_followElapsedSeconds >= FollowDistractionDelaySeconds())
                    {
                        FocusRemaining = 0f;
                        TransitionGirlState(GirlHerdingState.Distracted);
                        SelectNearestFlowerPoi();
                        return;
                    }
                }

                // Destrave por imobilidade (2026-12-21): se o corpo dela
                // parar de se deslocar por FollowStuckGiveUpSeconds —
                // encostada num canteiro/obstáculo com a fada parada logo
                // além do alcance — ela desiste deste chamado. Sem isto,
                // "seguir até chegar" vira "empurrar para sempre" quando
                // o ponto da fada é inalcançável por pouco (os pilotos
                // paravam em (-2.9, 33.1)). Fada em movimento NÃO dispara
                // o destrave: quem anda não está travado, mesmo sem
                // fechar distância. A resolução segue a prioridade de
                // movimento do Sérgio: 1) lateral, se houver flor da
                // mesma faixa (é o que destrava o encosto); 2) para cima,
                // pela seleção do piso; nunca para baixo.
                float anchorDx = GirlX - _followAnchorX;
                float anchorDz = GirlZ - _followAnchorZ;
                if (distToFairy <= FairyArrivalRadius)
                {
                    // Ela já está onde a fada está (chamado com a fada
                    // em cima dela): imobilidade aqui é presença, não
                    // travamento — o destrave é para a fada logo ALÉM
                    // do alcance, nunca para a fada ao alcance.
                    _followAnchorX = GirlX;
                    _followAnchorZ = GirlZ;
                    _followStillSeconds = 0f;
                }
                else if (anchorDx * anchorDx + anchorDz * anchorDz
                    >= FollowStuckMoveEpsilonMeters * FollowStuckMoveEpsilonMeters)
                {
                    _followAnchorX = GirlX;
                    _followAnchorZ = GirlZ;
                    _followStillSeconds = 0f;
                }
                else
                {
                    _followStillSeconds += dt;
                    if (_followStillSeconds >= FollowStuckGiveUpSeconds)
                    {
                        if (exitRun)
                        {
                            // Na corrida de saída o destrave por
                            // imobilidade não desiste: desistir aqui a
                            // mandaria de volta às flores a um passo do
                            // portão. Zera a âncora e segue tentando —
                            // no runtime quem destrava é o
                            // GirlStuckRecovery (repath/passo lateral).
                            _followAnchorX = GirlX;
                            _followAnchorZ = GirlZ;
                            _followStillSeconds = 0f;
                        }
                        else
                        {
                            FocusRemaining = 0f;
                            TransitionGirlState(GirlHerdingState.Distracted);
                            if (!HopToLateralFlower())
                            {
                                SelectNextFlowerPoi();
                            }

                            return;
                        }
                    }
                }

                if (FocusRemaining <= 0f)
                {
                    // Desistiu (a fada a abandonou fora do raio): resolve
                    // PARA CIMA, pela seleção que respeita o piso de
                    // progresso — nunca o pulo lateral da mesma faixa
                    // (regra de Sérgio: se tiver que voltar, é para cima).
                    TransitionGirlState(GirlHerdingState.Distracted);
                    SelectNextFlowerPoi();
                }

                return;
            }

            // Fuga dos insetinhos (Rodada B): correndo para o vaso de fuga,
            // ela não admira nem se distrai no caminho. Ao chegar, a fuga
            // termina, o inseto desiste e volta para a flor dele, e a
            // admiração normal recomeça no novo vaso.
            if (_isFleeing)
            {
                FlowerPoiSpec fleePoi = _layout.FlowerPois[_fleeToPoiIndex];
                GirlTargetX = fleePoi.X;
                GirlTargetZ = fleePoi.Z;
                IsAdmiringFlower = false;
                _admireContinuousSeconds = 0f;

                float fdx = fleePoi.X - GirlX;
                float fdz = fleePoi.Z - GirlZ;
                if (fdx * fdx + fdz * fdz <= fleePoi.StandRadius * fleePoi.StandRadius)
                {
                    _isFleeing = false;
                    if (_insectState == InsectState.Chasing)
                    {
                        EndInsectChase();
                    }
                }

                return;
            }

            // State: Distracted (default joyful hyperfocus on flowers)
            if (_activePoiIndex < 0 || _activePoiIndex >= _layout.FlowerPois.Count)
            {
                SelectNextFlowerPoi();
            }

            if (_activePoiIndex < 0)
            {
                IsAdmiringFlower = true;
                return;
            }

            FlowerPoiSpec poi = _layout.FlowerPois[_activePoiIndex];
            GirlTargetX = poi.X;
            GirlTargetZ = poi.Z;

            float dx = poi.X - GirlX;
            float dz = poi.Z - GirlZ;
            float distSq = dx * dx + dz * dz;
            if (distSq <= poi.StandRadius * poi.StandRadius)
            {
                if (!IsAdmiringFlower)
                {
                    IsAdmiringFlower = true;
                    _admireTimer = AdmireDurationSeconds;
                    _admireContinuousSeconds = 0f;
                    _lastVisitedPoiIndex = _activePoiIndex;
                    RaiseBloomStage(_activePoiIndex);
                    FlowerAdmired?.Invoke(_activePoiIndex);
                    if (_commentPendingOnArrive)
                    {
                        // Chegou à nova flor após um pulo lateral: comenta.
                        _commentPendingOnArrive = false;
                        GirlCommented?.Invoke(_activePoiIndex);
                    }
                }
                else
                {
                    _admireTimer -= dt;
                    _admireContinuousSeconds += dt;
                    TryReleaseInsects(_activePoiIndex);
                    if (_admireTimer <= 0f)
                    {
                        if (EasyMode)
                        {
                            // Easy: ela vaga de flor em flor sozinha.
                            IsAdmiringFlower = false;
                            _admireContinuousSeconds = 0f;
                            SelectNextFlowerPoi();
                        }
                        else
                        {
                            // Normal: perdida na beleza das flores — pula
                            // para outra flor da mesma faixa, sem retroceder.
                            // Se não há outra flor alcançável, fica nesta.
                            IsAdmiringFlower = false;
                            _admireContinuousSeconds = 0f;
                            if (!HopToLateralFlower())
                            {
                                IsAdmiringFlower = true;
                                _admireTimer = AdmireDurationSeconds;
                            }
                        }
                    }
                }
            }
            else
            {
                IsAdmiringFlower = false;
                _admireContinuousSeconds = 0f;
            }
        }

        private void StepGirlPureGroundMovement(float dt)
        {
            if (IsAdmiringFlower && GirlState == GirlHerdingState.Distracted)
            {
                GirlSpeed = 0f;
                CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 0f, GirlState, true, ElapsedSeconds);
                return;
            }

            float dx = GirlTargetX - GirlX;
            float dz = GirlTargetZ - GirlZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float stopRadius = GirlState == GirlHerdingState.FollowingFairy ? 0.85f : 0.35f;
            if (dist <= stopRadius)
            {
                GirlSpeed = 0f;
                CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 0f, GirlState, IsAdmiringFlower, ElapsedSeconds);
                return;
            }

            float baseSpeed = GirlState == GirlHerdingState.FollowingFairy
                ? GirlSkipSpeed * (EasyMode ? 1f : NormalFollowSpeedMultiplier)
                : GirlDistractedSpeed * (_isFleeing ? FleeSpeedMultiplier : 1f);
            GirlSkipPose previewPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 1f, GirlState, false, ElapsedSeconds);
            float stepSpeed = baseSpeed * previewPose.SpeedMultiplier;
            float nx = dx / dist;
            float nz = dz / dist;

            // Movimento separado por eixos (correção de colisão
            // 2026-12-20): mover X e resolver, depois Z e resolver. O
            // empurrão diagonal antigo oscilava nos bolsos entre AABBs
            // sobrepostos do jardim (fonte + canteiros + postes),
            // prendendo a Yuna num canto; por eixos ela desliza ao
            // longo das faces e contorna os móveis.
            float nextX = Clamp(GirlX + nx * stepSpeed * dt, _layout.MinX + GirlRadius, _layout.MaxX - GirlRadius);
            float nextZ = GirlZ;
            for (int i = 0; i < _layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                ResolveAxisPushX(ref nextX, nextZ, GirlX, obs, GirlRadius);
            }

            nextX = Clamp(nextX, _layout.MinX + GirlRadius, _layout.MaxX - GirlRadius);
            nextZ = Clamp(GirlZ + nz * stepSpeed * dt, _layout.MinZ + GirlRadius, _layout.MaxZ - GirlRadius);
            for (int i = 0; i < _layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                ResolveAxisPushZ(nextX, ref nextZ, GirlZ, obs, GirlRadius);
            }

            nextZ = Clamp(nextZ, _layout.MinZ + GirlRadius, _layout.MaxZ - GirlRadius);

            float actualDx = nextX - GirlX;
            float actualDz = nextZ - GirlZ;
            float actualDist = (float)Math.Sqrt(actualDx * actualDx + actualDz * actualDz);
            GirlX = nextX;
            GirlZ = nextZ;
            GirlSpeed = actualDist / dt;
            if (actualDist > 1e-4f)
            {
                GirlFacingX = actualDx / actualDist;
                GirlFacingZ = actualDz / actualDist;
            }

            GirlSkipCycle += actualDist * 2.35f;
            float normSpeed = Clamp01(GirlSpeed / Math.Max(0.01f, baseSpeed));
            CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, normSpeed, GirlState, false, ElapsedSeconds);
        }

        // A fada está "no portão" quando posicionada dentro da zona
        // final da saída (ExitGateFairyRadius do ponto de saída). É a
        // posição que o jogador naturalmente usa para guiar a Yuna para
        // fora — inclusive um pouco antes do portão, fora do raio de
        // travessia (ExitRadius). Ver a corrida de saída em
        // UpdateGirlFsm.
        private bool FairyIsAtExitGate()
        {
            float dx = FairyX - _layout.ExitX;
            float dz = FairyZ - _layout.ExitZ;
            return dx * dx + dz * dz <= ExitGateFairyRadius * ExitGateFairyRadius;
        }

        private float GirlDistanceToExit()
        {
            float dx = GirlX - _layout.ExitX;
            float dz = GirlZ - _layout.ExitZ;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private void CheckGoalReached()
        {
            // Porta sempre sai (decisão de Sérgio, 2026-12-22, playtest
            // do jardim11): pisou na entrada da porta, faz a transição
            // para fora da casa — em QUALQUER estado (seguindo a fada,
            // distraída com flores, até atravessando em fuga de inseto)
            // e sem exigência de flores. Antes a porta só existia no
            // estado FollowingFairy e, no Normal, trancava abaixo de
            // 2/3 das flores: ela chegava à porta e voltava, num
            // vai-e-volta sem fim — a curiosidade dela vencia o
            // pastoreio porque a saída dependia de condições que o
            // jogador não enxerga. Não existe número X ou Y de flores
            // para visitar: a IA dela tenta visitar o máximo possível
            // e o objetivo da fada é levá-la para fora a todo custo.
            if (GirlState == GirlHerdingState.GoalReached)
            {
                return;
            }

            float dx = GirlX - _layout.ExitX;
            float dz = GirlZ - _layout.ExitZ;
            if (dx * dx + dz * dz <= _layout.ExitRadius * _layout.ExitRadius)
            {
                IsAdmiringFlower = false;
                GirlSpeed = 0f;
                TransitionGirlState(GirlHerdingState.GoalReached);
                GoalReached?.Invoke();
            }
        }

        private bool TryFindNearbyDistraction(out int poiIndex, FlowerRarity minRarity)
        {
            poiIndex = -1;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (i == _lastVisitedPoiIndex)
                {
                    continue;
                }

                FlowerPoiSpec poi = _layout.FlowerPois[i];
                if (poi.Rarity < minRarity)
                {
                    continue;
                }

                // Normal: flores atrás do piso de progresso não distraem —
                // ela não desfaz o caminho já percorrido.
                if (!EasyMode && poi.Z < ProgressFloorZ)
                {
                    continue;
                }

                float dx = poi.X - GirlX;
                float dz = poi.Z - GirlZ;
                float distSq = dx * dx + dz * dz;
                if (distSq <= poi.DistractionRadius * poi.DistractionRadius && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    poiIndex = i;
                }
            }

            return poiIndex >= 0;
        }

        private bool PoiAboveProgressFloor(int poiIndex)
        {
            return EasyMode || _layout.FlowerPois[poiIndex].Z >= ProgressFloorZ;
        }

        private void SelectNextFlowerPoi()
        {
            int bestIndex = -1;
            float bestScore = float.MaxValue;
            float maxVisionSq = PoiVisionRadius * PoiVisionRadius;

            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (i == _lastVisitedPoiIndex && _layout.FlowerPois.Count > 1)
                {
                    continue;
                }

                if (!PoiAboveProgressFloor(i))
                {
                    continue;
                }

                FlowerPoiSpec poi = _layout.FlowerPois[i];
                float dx = poi.X - GirlX;
                float dz = poi.Z - GirlZ;
                float distSq = dx * dx + dz * dz;
                if (distSq > maxVisionSq)
                {
                    continue;
                }

                // Rare/exotic flowers feel slightly more magnetic when choosing what catches her eye.
                float rarityBias = poi.Rarity == FlowerRarity.Rare ? 0.72f : (poi.Rarity == FlowerRarity.Exotic ? 0.88f : 1.0f);
                float score = distSq * rarityBias;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            // Fallback: closest overall excluding last visited, ainda
            // respeitando o piso de progresso no Normal.
            if (bestIndex < 0)
            {
                bestIndex = FindClosestPoi(respectProgressFloor: true);
            }

            // Último recurso: relaxa o piso para nunca travar a seleção.
            if (bestIndex < 0)
            {
                bestIndex = FindClosestPoi(respectProgressFloor: false);
            }

            _activePoiIndex = bestIndex;
            if (_activePoiIndex >= 0)
            {
                GirlTargetX = _layout.FlowerPois[_activePoiIndex].X;
                GirlTargetZ = _layout.FlowerPois[_activePoiIndex].Z;
            }
        }

        private int FindClosestPoi(bool respectProgressFloor)
        {
            int bestIndex = -1;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (i == _lastVisitedPoiIndex && _layout.FlowerPois.Count > 1)
                {
                    continue;
                }

                if (respectProgressFloor && !PoiAboveProgressFloor(i))
                {
                    continue;
                }

                FlowerPoiSpec poi = _layout.FlowerPois[i];
                float dx = poi.X - GirlX;
                float dz = poi.Z - GirlZ;
                float distSq = dx * dx + dz * dz;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        // Pulo lateral (Normal): escolhe outra flor da mesma faixa
        // horizontal — minimiza |ΔZ| primeiro, distância depois, desempate
        // pelo menor índice — sem retroceder do piso de progresso. Retorna
        // true se uma flor diferente foi selecionada (o comentário poético
        // dispara na chegada); false se ela fica na flor atual.
        private bool HopToLateralFlower()
        {
            int excludedIndex = _activePoiIndex >= 0 ? _activePoiIndex : _lastVisitedPoiIndex;
            int bestIndex = FindLateralPoi(excludedIndex, respectProgressFloor: true);
            if (bestIndex < 0)
            {
                bestIndex = FindLateralPoi(excludedIndex, respectProgressFloor: false);
            }

            if (bestIndex < 0 || bestIndex == _activePoiIndex)
            {
                return false;
            }

            _activePoiIndex = bestIndex;
            GirlTargetX = _layout.FlowerPois[_activePoiIndex].X;
            GirlTargetZ = _layout.FlowerPois[_activePoiIndex].Z;
            _commentPendingOnArrive = true;
            return true;
        }

        private int FindLateralPoi(int excludedIndex, bool respectProgressFloor)
        {
            int bestIndex = -1;
            float bestAbsDz = float.MaxValue;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (i == excludedIndex)
                {
                    continue;
                }

                if (respectProgressFloor && !PoiAboveProgressFloor(i))
                {
                    continue;
                }

                FlowerPoiSpec poi = _layout.FlowerPois[i];
                float dx = poi.X - GirlX;
                float dz = poi.Z - GirlZ;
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

        private void RaiseBloomStage(int poiIndex)
        {
            if (poiIndex < 0 || poiIndex >= _bloomStages.Length)
            {
                return;
            }

            int previous = _bloomStages[poiIndex];
            if (previous >= 2)
            {
                return;
            }

            _bloomStages[poiIndex] = previous + 1;
            if (previous == 0)
            {
                _awakenedCount++;
                FlowerAwakened?.Invoke(poiIndex, _awakenedCount);
            }
        }

        private void TickInsectCooldowns(float dt)
        {
            for (int i = 0; i < _insectCooldowns.Length; i++)
            {
                if (_insectCooldowns[i] > 0f)
                {
                    _insectCooldowns[i] = Math.Max(0f, _insectCooldowns[i] - dt);
                }
            }
        }

        // Gatilho dos insetinhos: admiração contínua de 2,0 s numa flor
        // com moradores, sem outra perseguição ativa e com a recarga da
        // flor zerada. No Easy os insetos nunca saem.
        private void TryReleaseInsects(int poiIndex)
        {
            if (EasyMode || _insectState != InsectState.Idle || _isFleeing)
            {
                return;
            }

            if (poiIndex < 0 || poiIndex >= _layout.FlowerPois.Count)
            {
                return;
            }

            FlowerPoiSpec poi = _layout.FlowerPois[poiIndex];
            if (!poi.HasInsects || _insectCooldowns[poiIndex] > 0f)
            {
                return;
            }

            if (_admireContinuousSeconds < InsectAdmireTriggerSeconds)
            {
                return;
            }

            _insectState = InsectState.Chasing;
            _insectHomePoiIndex = poiIndex;
            _insectX = poi.X;
            _insectZ = poi.Z;
            _chaseElapsedSeconds = 0f;
            _insectCooldowns[poiIndex] = InsectPoiCooldownSeconds;
            InsectsReleased?.Invoke(poiIndex);
        }

        // Movimento do inseto: persegue a Yuna (posição atual, venha ela
        // do passo puro ou do NavMesh via ApplyExternalGirlStep) e, ao
        // alcançá-la, dispara a fuga cômica. Timeout de 4 s desde a
        // saída: depois disso ele volta para a flor dele mesmo que a
        // fuga ainda esteja em andamento.
        private void UpdateInsects(float dt)
        {
            if (_insectState == InsectState.Idle)
            {
                return;
            }

            if (_insectState == InsectState.Chasing)
            {
                _chaseElapsedSeconds += dt;
                if (_chaseElapsedSeconds >= InsectChaseTimeoutSeconds)
                {
                    EndInsectChase();
                    return;
                }

                MoveInsectToward(GirlX, GirlZ, dt);

                float dx = GirlX - _insectX;
                float dz = GirlZ - _insectZ;
                if (!_isFleeing && dx * dx + dz * dz <= InsectCatchRadius * InsectCatchRadius)
                {
                    StartFlee();
                }

                return;
            }

            // Returning: volta para a flor de origem e some ao chegar.
            FlowerPoiSpec home = _layout.FlowerPois[_insectHomePoiIndex];
            MoveInsectToward(home.X, home.Z, dt);
            float hdx = home.X - _insectX;
            float hdz = home.Z - _insectZ;
            if (hdx * hdx + hdz * hdz <= 0.04f)
            {
                _insectState = InsectState.Idle;
                _insectHomePoiIndex = -1;
            }
        }

        private void MoveInsectToward(float targetX, float targetZ, float dt)
        {
            float dx = targetX - _insectX;
            float dz = targetZ - _insectZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            if (dist <= 1e-4f)
            {
                return;
            }

            float step = Math.Min(dist, InsectSpeed * dt);
            _insectX += dx / dist * step;
            _insectZ += dz / dist * step;
        }

        // O inseto alcançou a Yuna: ela foge correndo para outro vaso —
        // mesma seleção lateral da Rodada A (menor |ΔZ|, depois
        // distância), nunca a flor atual e nunca abaixo do piso de
        // progresso. Sem vaso de fuga alcançável, o inseto desiste.
        private void StartFlee()
        {
            int fromPoi = _insectHomePoiIndex;
            int toPoi = FindLateralPoi(fromPoi, respectProgressFloor: true);
            if (toPoi < 0)
            {
                toPoi = FindLateralPoi(fromPoi, respectProgressFloor: false);
            }

            if (toPoi < 0 || toPoi == fromPoi)
            {
                EndInsectChase();
                return;
            }

            _isFleeing = true;
            _fleeFromPoiIndex = fromPoi;
            _fleeToPoiIndex = toPoi;
            _activePoiIndex = toPoi;
            _lastVisitedPoiIndex = fromPoi;
            IsAdmiringFlower = false;
            _admireContinuousSeconds = 0f;
            _commentPendingOnArrive = false;
            FlowerPoiSpec target = _layout.FlowerPois[toPoi];
            GirlTargetX = target.X;
            GirlTargetZ = target.Z;
            GirlFleeing?.Invoke(fromPoi, toPoi);
        }

        private void EndInsectChase()
        {
            if (_insectState != InsectState.Chasing)
            {
                return;
            }

            _insectState = InsectState.Returning;
            InsectChaseEnded?.Invoke(_insectHomePoiIndex);
        }

        // Atraso da quebra por distração DESTE seguimento (regra 36):
        // varia por chamado via razão áurea sobre TotalCallsCount —
        // intervalos irregulares com cara orgânica, mas 100%
        // determinísticos (a simulação não usa RNG e os testes dependem
        // disso). Normal: 3,2–6,6 s seguindo; Easy: 6,5–11,5 s.
        private float FollowDistractionDelaySeconds()
        {
            double frac = (TotalCallsCount * 0.61803398875) % 1.0;
            return EasyMode
                ? EasyFollowDistractionBaseSeconds + (float)frac * EasyFollowDistractionSpreadSeconds
                : FollowDistractionBaseSeconds + (float)frac * FollowDistractionSpreadSeconds;
        }

        // Flor mais próxima da posição atual da Yuna (desempate pelo menor
        // índice), respeitando o piso de progresso no Normal. Mantido para
        // compatibilidade; a FSM usa HopToLateralFlower desde a Rodada A.
        private void SelectNearestFlowerPoi()
        {
            int bestIndex = FindClosestPoi(respectProgressFloor: true);
            if (bestIndex < 0)
            {
                bestIndex = FindClosestPoi(respectProgressFloor: false);
            }

            _activePoiIndex = bestIndex;
            if (_activePoiIndex >= 0)
            {
                GirlTargetX = _layout.FlowerPois[_activePoiIndex].X;
                GirlTargetZ = _layout.FlowerPois[_activePoiIndex].Z;
            }
        }

        private void TransitionGirlState(GirlHerdingState nextState)
        {
            if (GirlState == nextState)
            {
                return;
            }

            GirlState = nextState;
            GirlStateChanged?.Invoke(nextState);
        }

        // Empurrão de um eixo só: se o ponto entrou no AABB expandido
        // pelo raio, devolve a coordenada do eixo para a face do lado
        // de onde ela veio (prev). Usado pelo movimento puro separado
        // por eixos; o empurrão diagonal abaixo segue no caminho
        // NavMesh (ApplyExternalGirlStep) e no voo da fada.
        private static void ResolveAxisPushX(
            ref float x,
            float z,
            float prevX,
            FlowerHouseObstacleSpec obs,
            float radius)
        {
            float minX = obs.CenterX - obs.HalfWidth - radius;
            float maxX = obs.CenterX + obs.HalfWidth + radius;
            float minZ = obs.CenterZ - obs.HalfDepth - radius;
            float maxZ = obs.CenterZ + obs.HalfDepth + radius;
            if (x > minX && x < maxX && z > minZ && z < maxZ)
            {
                x = prevX <= obs.CenterX ? minX : maxX;
            }
        }

        private static void ResolveAxisPushZ(
            float x,
            ref float z,
            float prevZ,
            FlowerHouseObstacleSpec obs,
            float radius)
        {
            float minX = obs.CenterX - obs.HalfWidth - radius;
            float maxX = obs.CenterX + obs.HalfWidth + radius;
            float minZ = obs.CenterZ - obs.HalfDepth - radius;
            float maxZ = obs.CenterZ + obs.HalfDepth + radius;
            if (x > minX && x < maxX && z > minZ && z < maxZ)
            {
                z = prevZ <= obs.CenterZ ? minZ : maxZ;
            }
        }

        private static void ResolveAabbPush(
            ref float x,
            ref float z,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float radius,
            bool preferGirlEscapeEjection)
        {
            float minX = centerX - halfWidth;
            float maxX = centerX + halfWidth;
            float minZ = centerZ - halfDepth;
            float maxZ = centerZ + halfDepth;

            float closestX = Clamp(x, minX, maxX);
            float closestZ = Clamp(z, minZ, maxZ);
            float dx = x - closestX;
            float dz = z - closestZ;
            float distSq = dx * dx + dz * dz;

            if (distSq < radius * radius)
            {
                if (distSq > 1e-6f)
                {
                    float dist = (float)Math.Sqrt(distSq);
                    float push = radius - dist;
                    x += (dx / dist) * push;
                    z += (dz / dist) * push;
                }
                else if (preferGirlEscapeEjection)
                {
                    // Ponto DENTRO da caixa (ela foi projetada para o
                    // meio do obstáculo): a ejeção é uma RESOLUÇÃO de
                    // travamento, e a ordem de Sérgio é lateral mais
                    // próxima primeiro, norte depois, sul NUNCA — a
                    // ejeção pela face mais próxima ejetava para o sul
                    // quando ela entrava pelo norte encostada na face
                    // sul, e ela "voltava" sem o jogador entender.
                    float penLeft = Math.Abs(x - minX);
                    float penRight = Math.Abs(maxX - x);
                    float penTop = Math.Abs(maxZ - z);
                    if (penLeft <= penRight && penLeft <= penTop) x = minX - radius;
                    else if (penRight <= penTop) x = maxX + radius;
                    else z = maxZ + radius;
                }
                else
                {
                    float penLeft = Math.Abs(x - minX);
                    float penRight = Math.Abs(maxX - x);
                    float penBottom = Math.Abs(z - minZ);
                    float penTop = Math.Abs(maxZ - z);
                    float minPen = Math.Min(Math.Min(penLeft, penRight), Math.Min(penBottom, penTop));
                    if (minPen == penLeft) x = minX - radius;
                    else if (minPen == penRight) x = maxX + radius;
                    else if (minPen == penBottom) z = minZ - radius;
                    else z = maxZ + radius;
                }
            }
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float Clamp01(float value)
        {
            return Clamp(value, 0f, 1f);
        }
    }
}
