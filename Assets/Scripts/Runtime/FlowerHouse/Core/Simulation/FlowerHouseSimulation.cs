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

        // Presets de balanceamento (auditoria 2026-12-20, item 10): Normal
        // pede chamados mais frequentes (foco 5,6 -> 4,6 s); Easy (toggle
        // global YunaLegend.EasyMode) alonga o foco para 8,0 s e amplia o
        // raio do chamado de 7,2 para 9,0 m. Sem fail state nos dois modos.
        public const float CallRadius = 7.20f;
        public const float EasyCallRadius = 9.0f;
        public const float CallCooldownSeconds = 0.55f;
        // Rodada 2 (playtest 2026-12-20): no Normal, um chamado que ACERTA
        // impõe 20 s de relaxamento até o próximo chamado; chamado no vazio
        // consome só o cooldown curto anti-spam (CallCooldownSeconds). No
        // Easy nada muda: acerto e erro consomem apenas os 0,55 s.
        public const float NormalCallCooldownSeconds = 20.0f;
        public const float CallPulseDuration = 0.85f;

        public const float BaseFocusDuration = 4.60f;
        public const float EasyFocusDuration = 8.0f;
        public const float FarFairyDistance = 6.20f;
        public const float FarFocusDecayMultiplier = 2.15f;
        public const float FreshCallImmunitySeconds = 0.85f;

        public const float PoiVisionRadius = 12.50f;
        public const float AdmireDurationSeconds = 3.20f;

        private readonly FlowerHouseLayout _layout;
        private float _admireTimer;
        private float _freshCallTimer;
        private int _activePoiIndex = -1;
        private int _lastVisitedPoiIndex = -1;

        public FlowerHouseLayout Layout => _layout;

        public bool EasyMode { get; }
        public float FocusDuration => EasyMode ? EasyFocusDuration : BaseFocusDuration;
        public float EffectiveCallRadius => EasyMode ? EasyCallRadius : CallRadius;
        public float EffectiveCallCooldownSeconds => EasyMode ? CallCooldownSeconds : NormalCallCooldownSeconds;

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

        public event Action<GirlHerdingState> GirlStateChanged;
        public event Action<float, float> FairyCalled;
        public event Action<int> FlowerAdmired;
        public event Action GoalReached;

        public FlowerHouseSimulation(FlowerHouseLayout layout = null, bool easyMode = false)
        {
            _layout = layout ?? FlowerHouseLayout.CreateDefault();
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

            GirlX = _layout.GirlStartX;
            GirlZ = _layout.GirlStartZ;
            GirlFacingX = 0f;
            GirlFacingZ = 1f;
            GirlSpeed = 0f;
            GirlSkipCycle = 0f;
            FocusRemaining = 0f;
            IsAdmiringFlower = false;
            _admireTimer = 0f;
            _freshCallTimer = 0f;
            _activePoiIndex = -1;
            _lastVisitedPoiIndex = -1;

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

            if (GirlState == GirlHerdingState.GoalReached)
            {
                GirlSpeed = 0f;
                CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 0f, GirlState, false, ElapsedSeconds);
                return;
            }

            UpdateGirlFsm(dt);

            if (driveGirlDirectly)
            {
                StepGirlPureGroundMovement(dt);
            }

            CheckGoalReached();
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
            float solidRadius = GirlRadius + 0.08f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _layout.Obstacles.Count; i++)
                {
                    FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                    ResolveAabbPush(ref clampedX, ref clampedZ, obs.CenterX, obs.CenterZ, obs.HalfWidth, obs.HalfDepth, solidRadius);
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
            float maxSpeed = GirlState == GirlHerdingState.FollowingFairy ? GirlSkipSpeed : GirlDistractedSpeed;
            float normSpeed = Clamp01(GirlSpeed / Math.Max(0.01f, maxSpeed));
            GirlSkipCycle += GirlSpeed * dt * 3.15f;
            CurrentSkipPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, normSpeed, GirlState, IsAdmiringFlower, ElapsedSeconds);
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

                    ResolveAabbPush(ref targetX, ref targetZ, obs.CenterX, obs.CenterZ, obs.HalfWidth, obs.HalfDepth, FairyRadius);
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
            if (CallCooldownRemaining > 0f)
            {
                CallCooldownRemaining = Math.Max(0f, CallCooldownRemaining - dt);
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
                // Acerto: consome o relaxamento longo (20 s no Normal;
                // no Easy, EffectiveCallCooldownSeconds == 0,55 s).
                CallCooldownRemaining = EffectiveCallCooldownSeconds;
                IsAdmiringFlower = false;
                _admireTimer = 0f;
                FocusRemaining = FocusDuration;
                _freshCallTimer = FreshCallImmunitySeconds;
                GirlTargetX = FairyX;
                GirlTargetZ = FairyZ;
                TransitionGirlState(GirlHerdingState.FollowingFairy);
            }
            else
            {
                // Chamado no vazio: só o cooldown curto anti-spam, para um
                // erro de posicionamento não custar os 20 s do Normal.
                CallCooldownRemaining = CallCooldownSeconds;
            }
        }

        private void UpdateGirlFsm(float dt)
        {
            if (GirlState == GirlHerdingState.FollowingFairy)
            {
                // Follow ground projection of Nanda's position
                GirlTargetX = FairyX;
                GirlTargetZ = FairyZ;

                // Invisible ADHD focus timer decays faster if the fairy flies too far ahead
                float distToFairy = DistanceBetweenFairyAndGirl();
                float decayRate = distToFairy > FarFairyDistance ? FarFocusDecayMultiplier : 1.0f;
                FocusRemaining = Math.Max(0f, FocusRemaining - dt * decayRate);

                // Passar perto de uma flor pode puxar a atenção da Yuna:
                // no Normal, QUALQUER flor distrai (ela se perde na próxima
                // flor do caminho); no Easy, só as raras, como antes.
                FlowerRarity minDistractionRarity = EasyMode ? FlowerRarity.Rare : FlowerRarity.Common;
                if (_freshCallTimer <= 0f && TryFindNearbyDistraction(out int distractionPoiIndex, minDistractionRarity))
                {
                    FocusRemaining = 0f;
                    _activePoiIndex = distractionPoiIndex;
                    FlowerPoiSpec distraction = _layout.FlowerPois[distractionPoiIndex];
                    GirlTargetX = distraction.X;
                    GirlTargetZ = distraction.Z;
                    TransitionGirlState(GirlHerdingState.Distracted);
                    return;
                }

                if (FocusRemaining <= 0f)
                {
                    TransitionGirlState(GirlHerdingState.Distracted);
                    if (EasyMode)
                    {
                        SelectNextFlowerPoi();
                    }
                    else
                    {
                        // Normal: o foco acabou e ela se perde na flor
                        // vizinha (a mais próxima), não numa distante.
                        SelectNearestFlowerPoi();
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
                    _lastVisitedPoiIndex = _activePoiIndex;
                    FlowerAdmired?.Invoke(_activePoiIndex);
                }
                else
                {
                    _admireTimer -= dt;
                    if (_admireTimer <= 0f)
                    {
                        if (EasyMode)
                        {
                            // Easy: ela vaga de flor em flor sozinha.
                            IsAdmiringFlower = false;
                            SelectNextFlowerPoi();
                        }
                        else
                        {
                            // Normal: perdida nesta flor — continua admirando
                            // a mesma; só um novo chamado a tira daqui.
                            _admireTimer = AdmireDurationSeconds;
                        }
                    }
                }
            }
            else
            {
                IsAdmiringFlower = false;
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

            float baseSpeed = GirlState == GirlHerdingState.FollowingFairy ? GirlSkipSpeed : GirlDistractedSpeed;
            GirlSkipPose previewPose = GirlSkipLocomotion.Evaluate(GirlSkipCycle, 1f, GirlState, false, ElapsedSeconds);
            float stepSpeed = baseSpeed * previewPose.SpeedMultiplier;
            float nx = dx / dist;
            float nz = dz / dist;

            float nextX = Clamp(GirlX + nx * stepSpeed * dt, _layout.MinX + GirlRadius, _layout.MaxX - GirlRadius);
            float nextZ = Clamp(GirlZ + nz * stepSpeed * dt, _layout.MinZ + GirlRadius, _layout.MaxZ - GirlRadius);

            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 0; i < _layout.Obstacles.Count; i++)
                {
                    FlowerHouseObstacleSpec obs = _layout.Obstacles[i];
                    ResolveAabbPush(ref nextX, ref nextZ, obs.CenterX, obs.CenterZ, obs.HalfWidth, obs.HalfDepth, GirlRadius);
                }
            }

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

        private void CheckGoalReached()
        {
            // While distracted on flowers, Yuna ignores the exit door; she must be guided across it.
            if (GirlState != GirlHerdingState.FollowingFairy)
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

            // Fallback: if nothing was within vision radius, pick closest overall excluding last visited.
            if (bestIndex < 0)
            {
                for (int i = 0; i < _layout.FlowerPois.Count; i++)
                {
                    if (i == _lastVisitedPoiIndex && _layout.FlowerPois.Count > 1)
                    {
                        continue;
                    }

                    FlowerPoiSpec poi = _layout.FlowerPois[i];
                    float dx = poi.X - GirlX;
                    float dz = poi.Z - GirlZ;
                    float distSq = dx * dx + dz * dz;
                    if (distSq < bestScore)
                    {
                        bestScore = distSq;
                        bestIndex = i;
                    }
                }
            }

            _activePoiIndex = bestIndex;
            if (_activePoiIndex >= 0)
            {
                GirlTargetX = _layout.FlowerPois[_activePoiIndex].X;
                GirlTargetZ = _layout.FlowerPois[_activePoiIndex].Z;
            }
        }

        // Flor mais próxima da posição atual da Yuna (desempate pelo menor
        // índice). A última flor admirada fica de fora quando há outra
        // opção: ela se perde na flor vizinha, não volta para a mesma.
        private void SelectNearestFlowerPoi()
        {
            int bestIndex = -1;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < _layout.FlowerPois.Count; i++)
            {
                if (i == _lastVisitedPoiIndex && _layout.FlowerPois.Count > 1)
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

        private static void ResolveAabbPush(
            ref float x,
            ref float z,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float radius)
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
