using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure deterministic simulation for Phase 08 (City_Gameplay).
    /// Models 5-year-old Yuna navigating a nocturnal 3D isometric maze with her "Fome de ouvido"
    /// (timed silence pulse with recharge) to calm noisy crowds and illuminate the path to PREFEITURA.
    /// Balanceamento 2026-12-20 (auditoria, item 8): janela ativa Normal de 1,8 s,
    /// recarga de 1,5 s apos travessia bem-sucedida (fim do reset gratuito) e
    /// preset Easy ligado ao toggle global YunaLegend.EasyMode.
    /// </summary>
    public sealed class CityRun
    {
        public const float PlayerRadius = 0.28f;
        public const float PedestrianRadius = 0.36f;
        public const float BaseMoveSpeed = 4.6f;

        // Valores do Normal (constantes publicas historicas).
        public const float EarmuffActiveDuration = 1.8f;
        public const float EarmuffRechargeDuration = 3.0f;
        public const float OverwhelmedPauseDuration = 1.6f;
        public const float OverloadFillRatePerSecond = 0.85f;

        // Recarga apos travessia bem-sucedida (substitui o reset gratuito).
        public const float EarmuffPostSuccessRechargeDuration = 1.5f;

        // Preset Easy (toggle global YunaLegend.EasyMode).
        public const float EasyEarmuffActiveDuration = 3.2f;
        public const float EasyEarmuffRechargeDuration = 1.5f;
        public const float EasyOverwhelmedPauseDuration = 0.8f;
        public const float EasyOverloadFillRatePerSecond = 0.60f;
        public const float EasyBlockerPassageOpenThreshold = 0.60f;

        public const float MaxSilenceWaveRadius = 26.0f;
        public const float DynamicBlockerArrivalDuration = 1.1f;
        public const float DynamicBlockerSafeMargin = 2.5f;
        public const float BlockerPassageOpenThreshold = 0.85f;

        private readonly CityMazeCatalog _catalog;
        private readonly CityBarrierProgression _barrierProgression;
        private readonly CityRouteGuidance _routeGuidance;
        private readonly CityPedestrianState[] _pedestrians;
        private readonly float[] _blockerArrivalFactors;
        private readonly bool[] _blockerTriggered;
        private readonly bool[] _blockerClosingDeferred;
        private readonly CitySpatialIndex _buildingIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _lanternIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _checkpointIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _bannerIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _propIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _cordonIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _enclosureIndex = new CitySpatialIndex();
        private readonly CitySpatialIndex _peerIndex = new CitySpatialIndex();
        private float _pauseTimer;
        private bool _barrierPassageInProgress;
        private float _currentRechargeDuration = EarmuffRechargeDuration;

        public CityMazeCatalog Catalog => _catalog;
        public CityOpening Opening { get; }
        public CityCatRoomMiniStage CatRoom { get; }
        public CityFlowerHouseCinematic FlowerHouse { get; }
        public CityEndingCinematic Ending { get; }

        public CityPhase Phase { get; private set; }
        public CityStoryStage StoryStage { get; private set; }
        public CityDistrict CurrentDistrict { get; private set; }
        public CityEarmuffState EarmuffState { get; private set; }

        public bool EasyMode { get; }
        public float ActiveDurationSeconds => EasyMode ? EasyEarmuffActiveDuration : EarmuffActiveDuration;
        public float ExpiryRechargeSeconds => EasyMode ? EasyEarmuffRechargeDuration : EarmuffRechargeDuration;
        // No Easy o reset gratuito apos a travessia volta (recarga pos-sucesso 0 s).
        public float PostSuccessRechargeSeconds => EasyMode ? 0f : EarmuffPostSuccessRechargeDuration;
        public float PassageOpenThreshold => EasyMode ? EasyBlockerPassageOpenThreshold : BlockerPassageOpenThreshold;
        public float OverloadFillRate => EasyMode ? EasyOverloadFillRatePerSecond : OverloadFillRatePerSecond;
        public float OverwhelmedPauseSeconds => EasyMode ? EasyOverwhelmedPauseDuration : OverwhelmedPauseDuration;

        public float PlayerX { get; private set; }
        public float PlayerZ { get; private set; }
        public float FacingX { get; private set; }
        public float FacingZ { get; private set; }
        public float Speed { get; private set; }
        public float WalkCycle { get; private set; }
        public float ElapsedSeconds { get; private set; }

        /// <summary>0 = completely calm, 1 = sensory overload threshold.</summary>
        public float Overload { get; private set; }
        public float AmbientNoiseIntensity { get; private set; }

        /// <summary>Remaining seconds in Active or Recharging state.</summary>
        public float EarmuffTimer { get; private set; }
        public float EarmuffNormalizedCharge { get; private set; }
        public float SilenceWaveRadius { get; private set; }
        public float AudioMuffleFactor { get; private set; }
        public float PathVisibility { get; private set; }
        /// <summary>0 = noise walls solidly closed, 1 = noise walls fully open/dissolved under earmuffs.</summary>
        public float BarrierOpenFactor { get; private set; }
        public int EarmuffActivationsCount { get; private set; }
        public int OverwhelmedCount { get; private set; }

        public IReadOnlyList<CityPedestrianState> Pedestrians => _pedestrians;

        public bool IsEarmuffActive => EarmuffState == CityEarmuffState.Active;
        public bool CanOpenDoor { get; private set; }
        public float StreetRevealFade { get; private set; }
        public int LabyrinthProgress { get; private set; }
        public int PassedBarrierCount => _barrierProgression.PassedCount;
        public int TotalBarrierCount => _barrierProgression.TotalCount;
        public string NextBarrierId => _barrierProgression.NextBarrierId;
        public int GuidanceWaypointIndex => _routeGuidance.WaypointIndex;
        public string LastMovementBlockerId { get; private set; } = string.Empty;

        public bool CanOpenBlocker(int index)
        {
            if (index < 0 || index >= _catalog.StreetBlockers.Count)
            {
                return false;
            }

            CityStreetBlocker blocker = _catalog.StreetBlockers[index];
            return blocker.IsPresentInStage(StoryStage)
                && blocker.CanOpenInStage(StoryStage)
                && _barrierProgression.IsNext(index, StoryStage);
        }

        public float GetBlockerOpenFactor(int index)
        {
            if (!CanOpenBlocker(index))
            {
                return 0f;
            }

            return _blockerClosingDeferred[index] ? 1f : (IsEarmuffActive ? BarrierOpenFactor : 0f);
        }

        public float GetBlockerArrivalFactor(int index)
        {
            if (index < 0 || index >= _blockerArrivalFactors.Length)
            {
                return 1f;
            }

            return _blockerArrivalFactors[index];
        }

        public bool IsBlockerPhysicallyBlocking(int index)
        {
            if (index < 0 || index >= _catalog.StreetBlockers.Count)
            {
                return false;
            }

            CityStreetBlocker sb = _catalog.StreetBlockers[index];
            if (!sb.IsPresentInStage(StoryStage))
            {
                return false;
            }

            if (CanOpenBlocker(index) && ((IsEarmuffActive && BarrierOpenFactor >= PassageOpenThreshold) || _blockerClosingDeferred[index]))
            {
                return false;
            }

            return !sb.IsDynamic || _blockerArrivalFactors[index] >= 0.45f;
        }

        private bool IsBlockerBodyPresent(int index)
        {
            CityStreetBlocker spec = _catalog.StreetBlockers[index];
            return spec.IsPresentInStage(StoryStage)
                && (!spec.IsDynamic || _blockerArrivalFactors[index] > 0.01f);
        }

        public CityRun(CityMazeCatalog catalog = null, bool easyMode = false)
        {
            EasyMode = easyMode;
            _catalog = catalog ?? CityMazeCatalog.CreateDefault();
            BuildSpatialIndexes();
            _barrierProgression = new CityBarrierProgression(_catalog);
            _routeGuidance = new CityRouteGuidance(_catalog);
            Opening = new CityOpening();
            CatRoom = new CityCatRoomMiniStage();
            FlowerHouse = new CityFlowerHouseCinematic();
            Ending = new CityEndingCinematic();

            _pedestrians = new CityPedestrianState[_catalog.Pedestrians.Count];
            for (int i = 0; i < _catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = _catalog.Pedestrians[i];
                _pedestrians[i] = new CityPedestrianState(spec.Id, spec.StartX, spec.StartZ, spec.NoiseRadius);
            }

            _blockerArrivalFactors = new float[_catalog.StreetBlockers.Count];
            _blockerTriggered = new bool[_catalog.StreetBlockers.Count];
            _blockerClosingDeferred = new bool[_catalog.StreetBlockers.Count];

            Reset();
        }

        private void BuildSpatialIndexes()
        {
            for (int i = 0; i < _catalog.Buildings.Count; i++)
            {
                CityBuildingPlacement b = _catalog.Buildings[i];
                _buildingIndex.AddBounds(i, b.CenterX - b.HalfWidth, b.CenterZ - b.HalfDepth,
                    b.CenterX + b.HalfWidth, b.CenterZ + b.HalfDepth);
            }

            AddPostBounds(_lanternIndex, _catalog.StreetLanterns);
            AddPostBounds(_checkpointIndex, _catalog.CheckpointLamps);
            AddPostBounds(_bannerIndex, _catalog.PlazaBanners);
            for (int i = 0; i < _catalog.StreetProps.Count; i++)
            {
                CityStreetPropPlacement p = _catalog.StreetProps[i];
                GetPropColliderHalfExtents(p.Kind, p.YawDegrees, out float hw, out float hd);
                _propIndex.AddBounds(i, p.X - hw, p.Z - hd, p.X + hw, p.Z + hd);
            }

            for (int i = 0; i < _catalog.PlazaCordons.Count; i++)
            {
                CityCordonSegment rope = _catalog.PlazaCordons[i];
                float r = CityCordonSegment.Radius;
                _cordonIndex.AddBounds(i, Math.Min(rope.AX, rope.BX) - r, Math.Min(rope.AZ, rope.BZ) - r,
                    Math.Max(rope.AX, rope.BX) + r, Math.Max(rope.AZ, rope.BZ) + r);
            }

            for (int i = 0; i < _catalog.PlazaEnclosure.Count; i++)
            {
                CityCrowdVisitorSpec p = _catalog.PlazaEnclosure[i];
                float r = CityCrowdVisitorSpec.BodyRadius;
                _enclosureIndex.AddBounds(i, p.X - r, p.Z - r, p.X + r, p.Z + r);
            }
        }

        private static void AddPostBounds(CitySpatialIndex index, IReadOnlyList<CityWaypoint> posts)
        {
            for (int i = 0; i < posts.Count; i++)
            {
                CityWaypoint p = posts[i];
                index.AddBounds(i, p.X - 0.18f, p.Z - 0.18f, p.X + 0.18f, p.Z + 0.18f);
            }
        }

        public void Reset()
        {
            _barrierProgression.Reset();
            _routeGuidance.Reset();
            _barrierPassageInProgress = false;
            _pedestrianEscapeCursor = 0;
            Opening.Reset();
            CatRoom.Reset();
            Phase = CityPhase.Opening;
            StoryStage = CityStoryStage.GoingToCasa1;
            PlayerX = _catalog.StartX;
            PlayerZ = _catalog.StartZ;
            FacingX = 0f;
            FacingZ = 1f;
            Speed = 0f;
            WalkCycle = 0f;
            ElapsedSeconds = 0f;
            Overload = 0.12f;
            AmbientNoiseIntensity = 0.2f;
            EarmuffState = CityEarmuffState.Ready;
            EarmuffTimer = 0f;
            _currentRechargeDuration = ExpiryRechargeSeconds;
            EarmuffNormalizedCharge = 1f;
            SilenceWaveRadius = 0f;
            AudioMuffleFactor = 0f;
            PathVisibility = 0f;
            BarrierOpenFactor = 0f;
            EarmuffActivationsCount = 0;
            OverwhelmedCount = 0;
            CanOpenDoor = false;
            StreetRevealFade = 0f;
            LabyrinthProgress = 0;
            _pauseTimer = 0f;
            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                bool isDynamic = _catalog.StreetBlockers[i].IsDynamic;
                _blockerTriggered[i] = !isDynamic;
                _blockerClosingDeferred[i] = false;
                _blockerArrivalFactors[i] = isDynamic ? 0f : 1f;
            }
            CurrentDistrict = _catalog.ResolveDistrict(PlayerZ);
            InitializePedestrians();
            UpdatePedestrians(0f);
        }

        /// <summary>
        /// Resumes City exploration right outside Casa 2 after completing the playable "A Casa de Flores" stage.
        /// </summary>
        public void ResumeAfterFlowerHouse()
        {
            _barrierProgression.AdvanceToStage(CityStoryStage.GoingToTheater);
            StoryStage = CityStoryStage.GoingToTheater;
            PlayerX = _catalog.Casa2X;
            PlayerZ = _catalog.Casa2Z - 0.7f;
            FacingX = 0f;
            FacingZ = 1f;
            Speed = 0f;
            Overload = 0.08f;
            CanOpenDoor = false;
            StreetRevealFade = 1f;
            Phase = CityPhase.Exploring;
            CurrentDistrict = _catalog.ResolveDistrict(PlayerZ);
            _routeGuidance.Reset();
            _routeGuidance.Update(PlayerX, PlayerZ, StoryStage, _barrierProgression.NextTargetWaypointIndex);
            UpdatePedestrians(0f);
        }

        public void Step(CityInputFrame input, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            // Resolve the exact deadline before simulating any time beyond the active pulse.
            // A crossing at the deadline wins; a crossing after it keeps the failed-attempt recharge.
            if (IsEarmuffActive && EarmuffTimer > 0.000001f && EarmuffTimer < dt
                && (Phase == CityPhase.Exploring || Phase == CityPhase.OverwhelmedPause))
            {
                float activeTime = EarmuffTimer;
                Step(input, activeTime);
                Step(new CityInputFrame(input.MoveX, input.MoveZ, false, false), dt - activeTime);
                return;
            }

            StepSimulation(input, dt);
            _routeGuidance.Update(PlayerX, PlayerZ, StoryStage, _barrierProgression.NextTargetWaypointIndex);
        }

        private void StepSimulation(CityInputFrame input, float dt)
        {
            ElapsedSeconds += dt;
            UpdateLabyrinthProgress();
            UpdateDynamicBlockers(dt);
            UpdatePedestrians(dt);
            LastMovementBlockerId = string.Empty;

            switch (Phase)
            {
                case CityPhase.Opening:
                    Speed = 0f;
                    Opening.Step(dt, input.AdvanceDialogue);
                    if (Opening.IsComplete)
                    {
                        Phase = CityPhase.Exploring;
                        StreetRevealFade = 0f;
                    }
                    return;

                case CityPhase.OverwhelmedPause:
                    StepOverwhelmedPause(input, dt);
                    return;

                case CityPhase.CatRoomMiniStage:
                    Speed = 0f;
                    Overload = Math.Max(0f, Overload - dt * 0.5f);
                    CatRoom.Step(input.MoveX, input.MoveZ, input.TriggerEarmuffs, input.AdvanceDialogue, dt);
                    if (CatRoom.IsComplete)
                    {
                        StoryStage = CityStoryStage.GoingToCasa2;
                        PlayerX = _catalog.Casa1X;
                        PlayerZ = _catalog.Casa1Z - 0.7f;
                        Phase = CityPhase.Exploring;
                    }
                    return;

                case CityPhase.FlowerHouseCinematic:
                    Speed = 0f;
                    Overload = Math.Max(0f, Overload - dt * 0.5f);
                    FlowerHouse.Step(dt, input.AdvanceDialogue);
                    if (FlowerHouse.IsComplete)
                    {
                        StoryStage = CityStoryStage.GoingToTheater;
                        PlayerX = _catalog.Casa2X;
                        PlayerZ = _catalog.Casa2Z - 0.7f;
                        Phase = CityPhase.Exploring;
                    }
                    return;

                case CityPhase.Ending:
                    StepEnding(input, dt);
                    return;

                case CityPhase.Complete:
                    Speed = 0f;
                    return;

                case CityPhase.Exploring:
                default:
                    StepExploring(input, dt);
                    return;
            }
        }

        private void StepExploring(CityInputFrame input, float dt)
        {
            bool wasReady = EarmuffState == CityEarmuffState.Ready;
            int previousPassedCount = PassedBarrierCount;
            if (StreetRevealFade > 0f)
            {
                StreetRevealFade = Math.Max(0f, StreetRevealFade - dt * 1.55f);
            }

            UpdateEarmuffLifecycle(dt);
            UpdateBlockerClosingSafety();
            UpdateMovementAndCollisions(input.MoveX, input.MoveZ, dt);
            ExpireEarmuffsIfNeeded();
            UpdateSensoryOverload(dt);

            CurrentDistrict = _catalog.ResolveDistrict(PlayerZ);

            // Check proximity right at the active house's front doorstep (radius 1.15m — never in the middle of the street!)
            bool nearCasa1 = false;
            bool nearCasa2 = false;
            if (StoryStage == CityStoryStage.GoingToCasa1)
            {
                float dx1 = PlayerX - _catalog.Casa1X;
                float dz1 = PlayerZ - _catalog.Casa1Z;
                nearCasa1 = (dx1 * dx1 + dz1 * dz1) <= 1.15f * 1.15f;
            }
            else if (StoryStage == CityStoryStage.GoingToCasa2)
            {
                float dx2 = PlayerX - _catalog.Casa2X;
                float dz2 = PlayerZ - _catalog.Casa2Z;
                nearCasa2 = (dx2 * dx2 + dz2 * dz2) <= 1.15f * 1.15f;
            }

            CanOpenDoor = (nearCasa1 || nearCasa2) && _barrierProgression.IsStageComplete(StoryStage);

            if (CanOpenDoor && input.OpenDoor)
            {
                CanOpenDoor = false;
                Speed = 0f;
                if (nearCasa1)
                {
                    CatRoom.Reset();
                    Phase = CityPhase.CatRoomMiniStage;
                }
                else
                {
                    FlowerHouse.Begin();
                    Phase = CityPhase.FlowerHouseCinematic;
                }
                return;
            }

            if (!CanOpenDoor && wasReady && PassedBarrierCount == previousPassedCount
                && input.TriggerEarmuffs && EarmuffState == CityEarmuffState.Ready)
            {
                ActivateEarmuffs();
            }

            if (StoryStage == CityStoryStage.GoingToTheater)
            {
                float dxGoal = PlayerX - _catalog.GoalX;
                float dzGoal = PlayerZ - _catalog.GoalZ;
                if (_barrierProgression.IsStageComplete(StoryStage)
                    && PlayerZ >= CityMazeCatalog.TheaterGateZ + 0.54f + PlayerRadius
                    && (dxGoal * dxGoal + dzGoal * dzGoal) <= (_catalog.GoalRadius * _catalog.GoalRadius))
                {
                    Phase = CityPhase.Ending;
                    Speed = 0f;
                    Overload = 0f;
                    CanOpenDoor = false;
                    Ending.Begin();
                }
            }
        }

        private void StepOverwhelmedPause(CityInputFrame input, float dt)
        {
            Speed = 0f;
            UpdateEarmuffLifecycle(dt);
            ExpireEarmuffsIfNeeded();

            // Allow Yuna to rescue herself immediately if earmuffs are ready!
            if (input.TriggerEarmuffs && EarmuffState == CityEarmuffState.Ready)
            {
                ActivateEarmuffs();
                Overload = 0.35f;
                _pauseTimer = 0f;
                Phase = CityPhase.Exploring;
                return;
            }

            _pauseTimer -= dt;
            Overload = Math.Max(0.42f, Overload - dt * 0.36f);
            if (_pauseTimer <= 0f)
            {
                Phase = CityPhase.Exploring;
            }
        }

        private void StepEnding(CityInputFrame input, float dt)
        {
            Speed = 0f;
            Overload = Math.Max(0f, Overload - dt * 0.8f);
            AudioMuffleFactor = MoveTowards(AudioMuffleFactor, 0.25f, dt * 0.6f);
            PathVisibility = MoveTowards(PathVisibility, 0.55f, dt * 0.5f);

            // Gently turn Yuna to face Nanda at the plaza
            float dxNanda = _catalog.NandaPlazaX - PlayerX;
            float dzNanda = _catalog.NandaPlazaZ - PlayerZ;
            float len = (float)Math.Sqrt(dxNanda * dxNanda + dzNanda * dzNanda);
            if (len > 0.01f)
            {
                FacingX = dxNanda / len;
                FacingZ = dzNanda / len;
            }

            Ending.Step(dt, input.AdvanceDialogue);
            if (Ending.IsComplete)
            {
                Phase = CityPhase.Complete;
            }
        }

        private void ActivateEarmuffs()
        {
            EarmuffState = CityEarmuffState.Active;
            EarmuffTimer = ActiveDurationSeconds;
            EarmuffNormalizedCharge = 1f;
            SilenceWaveRadius = 0.5f;
            EarmuffActivationsCount++;
        }

        private void CompleteEarmuffPassage()
        {
            BarrierOpenFactor = 0f;
            SilenceWaveRadius = 0f;
            if (!IsEarmuffActive)
            {
                return;
            }

            // Balanceamento 2026-12-20: no Normal a travessia bem-sucedida nao
            // reseta mais o abafador gratis; ele recarrega por 1,5 s. No Easy o
            // reset gratuito volta (recarga pos-sucesso de 0 s).
            _currentRechargeDuration = PostSuccessRechargeSeconds;
            if (_currentRechargeDuration <= 0f)
            {
                EarmuffState = CityEarmuffState.Ready;
                EarmuffTimer = 0f;
                EarmuffNormalizedCharge = 1f;
                return;
            }

            EarmuffState = CityEarmuffState.Recharging;
            EarmuffTimer = _currentRechargeDuration;
            EarmuffNormalizedCharge = 0f;
        }

        private void ExpireEarmuffsIfNeeded()
        {
            if (!IsEarmuffActive || EarmuffTimer > 0.000001f)
            {
                return;
            }

            DeferOccupiedBlockers();
            EarmuffState = CityEarmuffState.Recharging;
            _currentRechargeDuration = ExpiryRechargeSeconds;
            EarmuffTimer = _currentRechargeDuration;
            EarmuffNormalizedCharge = 0f;
            BarrierOpenFactor = 0f;
        }

        private void DeferOccupiedBlockers()
        {
            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker blocker = _catalog.StreetBlockers[i];
                _blockerClosingDeferred[i] = CanOpenBlocker(i)
                    && IsCircleOverlappingAabb(PlayerX, PlayerZ, PlayerRadius + 0.05f,
                        blocker.CenterX, blocker.CenterZ, blocker.HalfWidth, blocker.HalfDepth);
            }
        }

        private void UpdateBlockerClosingSafety()
        {
            for (int i = 0; i < _blockerClosingDeferred.Length; i++)
            {
                if (!_blockerClosingDeferred[i])
                {
                    continue;
                }

                CityStreetBlocker blocker = _catalog.StreetBlockers[i];
                _blockerClosingDeferred[i] = IsCircleOverlappingAabb(PlayerX, PlayerZ,
                    PlayerRadius + 0.05f, blocker.CenterX, blocker.CenterZ,
                    blocker.HalfWidth, blocker.HalfDepth);
            }
        }

        private void UpdateEarmuffLifecycle(float dt)
        {
            switch (EarmuffState)
            {
                case CityEarmuffState.Active:
                    EarmuffTimer -= dt;
                    SilenceWaveRadius = Math.Min(MaxSilenceWaveRadius, SilenceWaveRadius + dt * 22.0f);
                    AudioMuffleFactor = MoveTowards(AudioMuffleFactor, 1.0f, dt * 6.0f);
                    PathVisibility = MoveTowards(PathVisibility, 1.0f, dt * 5.0f);
                    BarrierOpenFactor = MoveTowards(BarrierOpenFactor, 1.0f, dt * 6.0f);
                    EarmuffNormalizedCharge = Clamp01(EarmuffTimer / ActiveDurationSeconds);
                    break;

                case CityEarmuffState.Recharging:
                    EarmuffTimer -= dt;
                    SilenceWaveRadius = MoveTowards(SilenceWaveRadius, 0f, dt * 18.0f);
                    AudioMuffleFactor = MoveTowards(AudioMuffleFactor, 0f, dt * 2.4f);
                    PathVisibility = MoveTowards(PathVisibility, 0.0f, dt * 1.8f);
                    BarrierOpenFactor = MoveTowards(BarrierOpenFactor, 0.0f, dt * 2.4f);
                    if (EarmuffTimer <= 0f)
                    {
                        EarmuffState = CityEarmuffState.Ready;
                        EarmuffTimer = 0f;
                        EarmuffNormalizedCharge = 1f;
                    }
                    else
                    {
                        EarmuffNormalizedCharge = Clamp01(1f - (EarmuffTimer / _currentRechargeDuration));
                    }
                    break;

                case CityEarmuffState.Ready:
                default:
                    EarmuffNormalizedCharge = 1f;
                    SilenceWaveRadius = MoveTowards(SilenceWaveRadius, 0f, dt * 18.0f);
                    AudioMuffleFactor = MoveTowards(AudioMuffleFactor, 0f, dt * 2.4f);
                    PathVisibility = MoveTowards(PathVisibility, 0.0f, dt * 1.8f);
                    BarrierOpenFactor = MoveTowards(BarrierOpenFactor, 0.0f, dt * 2.4f);
                    break;
            }
        }

        private void UpdateMovementAndCollisions(float moveX, float moveZ, float dt)
        {
            LastMovementBlockerId = string.Empty;
            float mag = (float)Math.Sqrt(moveX * moveX + moveZ * moveZ);
            if (mag < 0.05f)
            {
                Speed = 0f;
                return;
            }

            float nx = moveX / Math.Max(1f, mag);
            float nz = moveZ / Math.Max(1f, mag);

            // Disorientation gently slows footsteps when noise is overwhelming
            float speedScale = IsEarmuffActive ? 1.06f : (1.0f - Overload * 0.38f);
            float stepSpeed = BaseMoveSpeed * speedScale;

            float targetX = PlayerX + nx * stepSpeed * dt;
            float targetZ = PlayerZ + nz * stepSpeed * dt;

            // ZERO virtual corridor walls! Only real physical 3D object collisions & raised street curbs stop Yuna
            // (she steps up onto sidewalks ONLY at Casa 1/2 doorsteps, the Grand Plaza, and the Teatro plaza).
            bool alreadyInGrandPlaza = StoryStage == CityStoryStage.GoingToTheater && PlayerZ >= 32.0f;

            for (int iter = 0; iter < 2; iter++)
            {
                ResolveWorldBounds(ref targetX, ref targetZ);
                ResolveSidewalkCurbCollisions(ref targetX, ref targetZ);
                ResolveBuildingCollisions(ref targetX, ref targetZ);
                ResolvePlazaMonumentCollisions(ref targetX, ref targetZ);
                ResolveLanternAndPropCollisions(ref targetX, ref targetZ);
                ResolveStreetBlockerCollisions(ref targetX, ref targetZ);

                // Once Yuna climbs into the Grand Festival Plaza, she stays strictly inside the plaza & Teatro
                // and cannot exit out to side-street corners!
                if (alreadyInGrandPlaza)
                {
                    if (targetZ < 32.25f) targetZ = 32.25f;
                    if (targetX < -20.45f) targetX = -20.45f;
                    if (targetX > 20.45f) targetX = 20.45f;
                    if (targetZ > 48.75f && (targetX < -6.0f || targetX > 6.0f))
                    {
                        targetZ = 48.75f;
                    }
                }
            }

            if (IsPlayerPositionBlocked(targetX, targetZ))
            {
                // A narrow curb/object wedge is not a valid walkable position.
                targetX = PlayerX;
                targetZ = PlayerZ;
            }

            int crossedGateIndex = _barrierProgression.NextBlockerIndex;
            if (crossedGateIndex >= 0)
            {
                CityStreetBlocker gate = _catalog.StreetBlockers[crossedGateIndex];
                bool occupiesGate = IsCircleOverlappingAabb(targetX, targetZ, PlayerRadius + 0.05f,
                    gate.CenterX, gate.CenterZ, gate.HalfWidth, gate.HalfDepth);
                if (!IsBlockerPhysicallyBlocking(crossedGateIndex) && occupiesGate)
                {
                    _barrierPassageInProgress = true;
                }

                // A pulse expiring in the last centimeters must not lose a valid crossing.
                if (_barrierPassageInProgress
                    && _barrierProgression.TryAdvance(PlayerX, PlayerZ, targetX, targetZ, StoryStage))
                {
                    _blockerClosingDeferred[crossedGateIndex] = false;
                    _barrierPassageInProgress = false;
            _pedestrianEscapeCursor = 0;
                    CompleteEarmuffPassage();
                }
                else if (!occupiesGate && _barrierProgression.IsOnApproachSide(targetX, targetZ))
                {
                    _barrierPassageInProgress = false;
            _pedestrianEscapeCursor = 0;
                }
            }

            float actualDx = targetX - PlayerX;
            float actualDz = targetZ - PlayerZ;
            PlayerX = targetX;
            PlayerZ = targetZ;

            float actualDist = (float)Math.Sqrt(actualDx * actualDx + actualDz * actualDz);
            Speed = actualDist / dt;
            WalkCycle += actualDist * 2.4f;

            // Face the direction she actually travelled, not the requested input.
            // Collision resolution slides her along walls, curbs and blockers;
            // facing the input while sliding made her walk sideways (the recurring
            // "torcicolo"). Only when a push is almost fully blocked does she keep
            // facing the requested direction (pressing against the obstacle).
            float intendedDist = stepSpeed * dt;
            if (actualDist > 0.0001f && actualDist >= intendedDist * 0.35f)
            {
                FacingX = actualDx / actualDist;
                FacingZ = actualDz / actualDist;
            }
            else
            {
                float dirLen = (float)Math.Sqrt(nx * nx + nz * nz);
                if (dirLen > 0.01f)
                {
                    FacingX = nx / dirLen;
                    FacingZ = nz / dirLen;
                }
            }
        }

        private bool IsPlayerPositionBlocked(float x, float z)
        {
            if (IsPenetratingSolidObstacle(x, z, PlayerRadius, 0.002f))
            {
                return true;
            }

            if (_catalog.IsAllowedSidewalkStepUp(x, z))
            {
                return false;
            }

            for (int i = 0; i < _catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment sidewalk = _catalog.Sidewalks[i];
                if (IsCircleOverlappingAabb(x, z, PlayerRadius - 0.002f,
                    sidewalk.CenterX, sidewalk.CenterZ, sidewalk.Width * 0.5f, sidewalk.Depth * 0.5f))
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolveWorldBounds(ref float x, ref float z, float radius = PlayerRadius)
        {
            float minX = _catalog.MinX + radius;
            float maxX = _catalog.MaxX - radius;
            float minZ = _catalog.MinZ + radius;
            float maxZ = _catalog.MaxZ - radius;

            if (x < minX) x = minX;
            if (x > maxX) x = maxX;
            if (z < minZ) z = minZ;
            if (z > maxZ) z = maxZ;
        }

        private void ResolveSidewalkCurbCollisions(ref float x, ref float z, float radius = PlayerRadius)
        {
            if (_catalog.IsAllowedSidewalkStepUp(x, z))
            {
                return;
            }

            for (int i = 0; i < _catalog.Sidewalks.Count; i++)
            {
                CitySidewalkSegment sw = _catalog.Sidewalks[i];
                ResolveAabbPush(ref x, ref z, sw.CenterX, sw.CenterZ, sw.Width * 0.5f, sw.Depth * 0.5f, radius);
            }
        }

        private void ResolveBuildingCollisions(ref float x, ref float z, float radius = PlayerRadius)
        {
            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = _buildingIndex.Next(x, z, radius); i >= 0; i = _buildingIndex.Next(x, z, radius, i))
                {
                    CityBuildingPlacement b = _catalog.Buildings[i];
                    ResolveAabbPush(ref x, ref z, b.CenterX, b.CenterZ, b.HalfWidth, b.HalfDepth, radius);
                }
            }
        }

        private void ResolveStreetBlockerCollisions(ref float x, ref float z, float radius = PlayerRadius)
        {
            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                if (!IsBlockerBodyPresent(i))
                {
                    continue;
                }

                CityStreetBlocker spec = _catalog.StreetBlockers[i];
                for (int body = 0; body < CityBlockerGeometry.GetBodyCount(spec); body++)
                {
                    CityBlockerGeometry.GetBody(spec, _blockerArrivalFactors[i], GetBlockerOpenFactor(i), body,
                        ElapsedSeconds, out float bx, out float bz, out float hw, out float hd);
                    float previousX = x;
                    float previousZ = z;
                    ResolveAabbPush(ref x, ref z, bx, bz, hw, hd, radius);
                    if (Math.Abs(x - previousX) > 0.00001f || Math.Abs(z - previousZ) > 0.00001f)
                    {
                        LastMovementBlockerId = spec.Id;
                    }
                }
            }
        }

        private void UpdateLabyrinthProgress()
        {
            var path = _catalog.GoldenPath;
            if (path.Count == 0)
            {
                return;
            }

            // Advance sequentially (at most 2 waypoints ahead) so backtrack crossings never skip ahead prematurely
            int maxCheck = Math.Min(path.Count - 1, LabyrinthProgress + 2);
            for (int i = LabyrinthProgress; i <= maxCheck; i++)
            {
                float dx = path[i].X - PlayerX;
                float dz = path[i].Z - PlayerZ;
                if ((dx * dx + dz * dz) <= 2.4f * 2.4f)
                {
                    LabyrinthProgress = i;
                }
            }
        }

        private void UpdateDynamicBlockers(float dt)
        {
            float arrivalStep = dt / DynamicBlockerArrivalDuration;
            float safeDistSq = DynamicBlockerSafeMargin * DynamicBlockerSafeMargin;

            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker sb = _catalog.StreetBlockers[i];
                if (!sb.IsDynamic)
                {
                    _blockerArrivalFactors[i] = 1f;
                    continue;
                }

                if (!sb.IsPresentInStage(StoryStage))
                {
                    _blockerTriggered[i] = false;
                    _blockerArrivalFactors[i] = 0f;
                    continue;
                }

                if (!_blockerTriggered[i] && LabyrinthProgress >= sb.TriggerMinProgress)
                {
                    // Anti-pinch rule: never drive/walk a dynamic blocker on top of Yuna!
                    float dx = PlayerX - sb.CenterX;
                    float dz = PlayerZ - sb.CenterZ;
                    if ((dx * dx + dz * dz) >= safeDistSq)
                    {
                        _blockerTriggered[i] = true;
                    }
                }

                if (_blockerTriggered[i] && _blockerArrivalFactors[i] < 1f)
                {
                    _blockerArrivalFactors[i] = Math.Min(1f, _blockerArrivalFactors[i] + arrivalStep);
                }
            }
        }

        private void ResolveLanternAndPropCollisions(ref float x, ref float z, float radius = PlayerRadius)
        {
            // Street lantern stone plinths (tight 1:1 with actual stone base)
            for (int i = _lanternIndex.Next(x, z, radius); i >= 0; i = _lanternIndex.Next(x, z, radius, i))
            {
                CityWaypoint lantern = _catalog.StreetLanterns[i];
                ResolveAabbPush(ref x, ref z, lantern.X, lantern.Z, 0.18f, 0.18f, radius);
            }

            // Destination checkpoint beacon lamp posts (0.18m plinth)
            for (int i = _checkpointIndex.Next(x, z, radius); i >= 0; i = _checkpointIndex.Next(x, z, radius, i))
            {
                CityWaypoint lamp = _catalog.CheckpointLamps[i];
                ResolveAabbPush(ref x, ref z, lamp.X, lamp.Z, 0.18f, 0.18f, radius);
            }

            // Grand Festival Plaza banner poles (0.18m plinth)
            for (int i = _bannerIndex.Next(x, z, radius); i >= 0; i = _bannerIndex.Next(x, z, radius, i))
            {
                CityWaypoint banner = _catalog.PlazaBanners[i];
                ResolveAabbPush(ref x, ref z, banner.X, banner.Z, 0.18f, 0.18f, radius);
            }

            // Sidewalk props (planters, benches, bollards, low stone walls, wooden crates)
            for (int i = _propIndex.Next(x, z, radius); i >= 0; i = _propIndex.Next(x, z, radius, i))
            {
                CityStreetPropPlacement prop = _catalog.StreetProps[i];
                GetPropColliderHalfExtents(prop.Kind, prop.YawDegrees, out float hw, out float hd);
                ResolveAabbPush(ref x, ref z, prop.X, prop.Z, hw, hd, radius);
            }
        }

        private void ResolvePlazaMonumentCollisions(ref float x, ref float z, float radius = PlayerRadius)
        {
            ResolveCirclePush(ref x, ref z, _catalog.FountainX, _catalog.FountainZ, _catalog.FountainRadius, radius);
            ResolveCirclePush(ref x, ref z, _catalog.WestStatueX, _catalog.StatueZ, _catalog.StatueRadius, radius);
            ResolveCirclePush(ref x, ref z, _catalog.EastStatueX, _catalog.StatueZ, _catalog.StatueRadius, radius);
            if (StoryStage == CityStoryStage.GoingToTheater)
            {
                for (int i = _cordonIndex.Next(x, z, radius); i >= 0; i = _cordonIndex.Next(x, z, radius, i))
                {
                    _catalog.PlazaCordons[i].ClosestPoint(x, z, out float cx, out float cz);
                    float beforeX = x;
                    float beforeZ = z;
                    ResolveCirclePush(ref x, ref z, cx, cz, CityCordonSegment.Radius, radius);
                    if (Math.Abs(x - beforeX) + Math.Abs(z - beforeZ) > 0.00001f)
                    {
                        LastMovementBlockerId = "plaza_enclosure";
                    }
                }
                var enclosure = _catalog.PlazaEnclosure;
                for (int p = _enclosureIndex.Next(x, z, radius); p >= 0; p = _enclosureIndex.Next(x, z, radius, p))
                {
                    CityCrowdVisitorSpec person = enclosure[p];
                    float beforeX = x;
                    float beforeZ = z;
                    ResolveCirclePush(ref x, ref z, person.X, person.Z, CityCrowdVisitorSpec.BodyRadius, radius);
                    if (Math.Abs(x - beforeX) + Math.Abs(z - beforeZ) > 0.00001f)
                    {
                        LastMovementBlockerId = "plaza_enclosure";
                    }
                }
            }
        }

        private static void ResolveCirclePush(ref float x, ref float z, float cx, float cz, float obsRadius, float actorRadius)
        {
            float minDist = obsRadius + actorRadius;
            float dx = x - cx;
            float dz = z - cz;
            float distSq = dx * dx + dz * dz;
            if (distSq < minDist * minDist)
            {
                if (distSq > 1e-6f)
                {
                    float dist = (float)Math.Sqrt(distSq);
                    float push = minDist - dist;
                    x += (dx / dist) * push;
                    z += (dz / dist) * push;
                }
                else
                {
                    z = cz - minDist;
                }
            }
        }

        private void ResolvePedestrianCollisions(ref float x, ref float z)
        {
            for (int iter = 0; iter < 3; iter++)
            {
                ResolveWorldBounds(ref x, ref z, PedestrianRadius);
                ResolveBuildingCollisions(ref x, ref z, PedestrianRadius);
                ResolvePlazaMonumentCollisions(ref x, ref z, PedestrianRadius);
                ResolveLanternAndPropCollisions(ref x, ref z, PedestrianRadius);
                ResolveStreetBlockerCollisions(ref x, ref z, PedestrianRadius);
            }
        }

        public bool IsPenetratingSolidObstacle(float x, float z, float radius, float epsilon = 0.02f)
        {
            float testR = Math.Max(0.01f, radius - epsilon);

            if (StoryStage == CityStoryStage.GoingToTheater)
            {
                for (int i = _cordonIndex.Next(x, z, testR); i >= 0; i = _cordonIndex.Next(x, z, testR, i))
                {
                    _catalog.PlazaCordons[i].ClosestPoint(x, z, out float cx, out float cz);
                    if (IsCircleOverlappingCircle(x, z, testR, cx, cz, CityCordonSegment.Radius))
                    {
                        return true;
                    }
                }
                var enclosure = _catalog.PlazaEnclosure;
                for (int p = _enclosureIndex.Next(x, z, testR); p >= 0; p = _enclosureIndex.Next(x, z, testR, p))
                {
                    CityCrowdVisitorSpec person = enclosure[p];
                    if (IsCircleOverlappingCircle(x, z, testR, person.X, person.Z, CityCrowdVisitorSpec.BodyRadius))
                    {
                        return true;
                    }
                }
            }

            for (int i = _buildingIndex.Next(x, z, testR); i >= 0; i = _buildingIndex.Next(x, z, testR, i))
            {
                CityBuildingPlacement b = _catalog.Buildings[i];
                if (IsCircleOverlappingAabb(x, z, testR, b.CenterX, b.CenterZ, b.HalfWidth, b.HalfDepth))
                {
                    return true;
                }
            }

            if (IsCircleOverlappingCircle(x, z, testR, _catalog.FountainX, _catalog.FountainZ, _catalog.FountainRadius) ||
                IsCircleOverlappingCircle(x, z, testR, _catalog.WestStatueX, _catalog.StatueZ, _catalog.StatueRadius) ||
                IsCircleOverlappingCircle(x, z, testR, _catalog.EastStatueX, _catalog.StatueZ, _catalog.StatueRadius))
            {
                return true;
            }

            for (int i = _lanternIndex.Next(x, z, testR); i >= 0; i = _lanternIndex.Next(x, z, testR, i))
            {
                CityWaypoint lantern = _catalog.StreetLanterns[i];
                if (IsCircleOverlappingAabb(x, z, testR, lantern.X, lantern.Z, 0.18f, 0.18f))
                {
                    return true;
                }
            }

            for (int i = _checkpointIndex.Next(x, z, testR); i >= 0; i = _checkpointIndex.Next(x, z, testR, i))
            {
                CityWaypoint lamp = _catalog.CheckpointLamps[i];
                if (IsCircleOverlappingAabb(x, z, testR, lamp.X, lamp.Z, 0.18f, 0.18f))
                {
                    return true;
                }
            }

            for (int i = _bannerIndex.Next(x, z, testR); i >= 0; i = _bannerIndex.Next(x, z, testR, i))
            {
                CityWaypoint banner = _catalog.PlazaBanners[i];
                if (IsCircleOverlappingAabb(x, z, testR, banner.X, banner.Z, 0.18f, 0.18f))
                {
                    return true;
                }
            }

            for (int i = _propIndex.Next(x, z, testR); i >= 0; i = _propIndex.Next(x, z, testR, i))
            {
                CityStreetPropPlacement prop = _catalog.StreetProps[i];
                GetPropColliderHalfExtents(prop.Kind, prop.YawDegrees, out float hw, out float hd);
                if (IsCircleOverlappingAabb(x, z, testR, prop.X, prop.Z, hw, hd))
                {
                    return true;
                }
            }

            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                if (!IsBlockerBodyPresent(i))
                {
                    continue;
                }

                CityStreetBlocker spec = _catalog.StreetBlockers[i];
                for (int body = 0; body < CityBlockerGeometry.GetBodyCount(spec); body++)
                {
                    CityBlockerGeometry.GetBody(spec, _blockerArrivalFactors[i], GetBlockerOpenFactor(i), body,
                        ElapsedSeconds, out float bx, out float bz, out float hw, out float hd);
                    if (IsCircleOverlappingAabb(x, z, testR, bx, bz, hw, hd))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsCircleOverlappingCircle(float x, float z, float r1, float cx, float cz, float r2)
        {
            float dx = x - cx;
            float dz = z - cz;
            float sum = r1 + r2;
            return (dx * dx + dz * dz) < (sum * sum);
        }

        private static bool IsCircleOverlappingAabb(
            float x,
            float z,
            float radius,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth)
        {
            float closestX = Clamp(x, centerX - halfWidth, centerX + halfWidth);
            float closestZ = Clamp(z, centerZ - halfDepth, centerZ + halfDepth);
            float dx = x - closestX;
            float dz = z - closestZ;
            return (dx * dx + dz * dz) < (radius * radius);
        }

        private static void GetPropColliderHalfExtents(
            CityStreetPropKind kind,
            float yawDegrees,
            out float halfW,
            out float halfD)
        {
            switch (kind)
            {
                case CityStreetPropKind.LowStoneWall:
                    halfW = 1.16f;
                    halfD = 0.22f;
                    break;
                case CityStreetPropKind.StoneBench:
                    halfW = 0.80f;
                    halfD = 0.24f;
                    break;
                case CityStreetPropKind.FlowerPlanter:
                    halfW = 0.62f;
                    halfD = 0.30f;
                    break;
                case CityStreetPropKind.WoodenCrateCluster:
                    halfW = 0.52f;
                    halfD = 0.36f;
                    break;
                case CityStreetPropKind.StreetTree:
                    halfW = 0.28f;
                    halfD = 0.28f;
                    break;
                case CityStreetPropKind.MossyBollard:
                default:
                    halfW = 0.20f;
                    halfD = 0.20f;
                    break;
            }

            // Swap half-extents when prop is rotated roughly 90 degrees
            float absMod = Math.Abs(yawDegrees % 180f);
            if (absMod > 45f && absMod < 135f)
            {
                float tmp = halfW;
                halfW = halfD;
                halfD = tmp;
            }
        }

        private static void ResolveAabbPush(
            ref float x,
            ref float z,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float radius = PlayerRadius)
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

        private void ResolvePedestrianPeerSeparation(int selfIndex, ref float x, ref float z)
        {
            float minDist = PedestrianRadius * 2.0f;
            float minDistSq = minDist * minDist;

            for (int j = _peerIndex.Next(x, z, minDist); j >= 0; j = _peerIndex.Next(x, z, minDist, j))
            {
                if (j == selfIndex)
                {
                    continue;
                }

                float dx = x - _pedestrians[j].X;
                float dz = z - _pedestrians[j].Z;
                float distSq = dx * dx + dz * dz;
                if (distSq < minDistSq && distSq > 1e-6f)
                {
                    float dist = (float)Math.Sqrt(distSq);
                    float push = (minDist - dist) * 0.55f;
                    x += (dx / dist) * push;
                    z += (dz / dist) * push;
                }
            }
        }

        private bool ProbePedestrianObstacle(float x, float z, float radius)
        {
            return IsPenetratingSolidObstacle(x, z, radius, epsilon: 0f);
        }

        private void InitializePedestrians()
        {
            for (int i = 0; i < _catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = _catalog.Pedestrians[i];
                CityPedestrianState state = _pedestrians[i];

                float segDx = spec.EndX - spec.StartX;
                float segDz = spec.EndZ - spec.StartZ;
                float pingPong = PingPong(spec.PhaseOffset, 1.0f);
                float initX = spec.StartX + segDx * pingPong;
                float initZ = spec.StartZ + segDz * pingPong;
                ResolvePedestrianCollisions(ref initX, ref initZ);

                state.X = initX;
                state.Z = initZ;
                CityPedestrianAi.Initialize(state, spec, i, _catalog, ProbePedestrianObstacle);
            }
        }

        /// <summary>WebGL perf: each escape search costs ~55 obstacle probes; cap them per simulation step.</summary>
        public const int MaxEscapeSearchesPerStep = 2;

        private int _pedestrianEscapeCursor;

        private void TryChooseEscape(CityPedestrianState state, int index, ref int escapeBudget)
        {
            if (escapeBudget <= 0)
            {
                return;
            }

            escapeBudget--;
            CityPedestrianAi.ChooseEscapeDirection(state, _catalog, ProbePedestrianObstacle, _pedestrians, index, _peerIndex);
        }

        private void UpdatePedestrians(float dt)
        {
            for (int i = 0; i < _pedestrians.Length; i++)
            {
                _peerIndex.MovePoint(i, _pedestrians[i].X, _pedestrians[i].Z);
            }

            float speedScale = IsEarmuffActive ? 0.55f : 1.0f;
            int escapeBudget = MaxEscapeSearchesPerStep;
            int count = _catalog.Pedestrians.Count;
            if (dt > 0f && count > 0)
            {
                _pedestrianEscapeCursor = (_pedestrianEscapeCursor + 1) % count;
            }

            for (int k = 0; k < count; k++)
            {
                // Rotating start keeps the per-step escape budget fair across pedestrians.
                int i = (k + _pedestrianEscapeCursor) % count;
                CityPedestrianSpec spec = _catalog.Pedestrians[i];
                CityPedestrianState state = _pedestrians[i];

                state.IsCalmed = IsEarmuffActive;
                state.CurrentNoiseLevel = IsEarmuffActive ? 0.12f : spec.NoiseIntensity;

                if (dt <= 0f)
                {
                    continue;
                }

                if (state.TurnPauseTimer > 0f)
                {
                    state.TurnPauseTimer = Math.Max(0f, state.TurnPauseTimer - dt);
                    state.SpeedNormalized = Math.Max(0f, state.SpeedNormalized - dt * 5.0f);

                    float safeX = state.X;
                    float safeZ = state.Z;
                    ResolvePedestrianCollisions(ref safeX, ref safeZ);
                    state.X = safeX;
                    state.Z = safeZ;
                    _peerIndex.MovePoint(i, state.X, state.Z);
                    continue;
                }

                // Look ahead for obstacles (buildings, props, lanterns, solid blockers, or peers).
                // When Yuna activates "Fome de ouvido", ClearsWithEarmuffs blockers open for pedestrians too!
                if (CityPedestrianAi.IsPathBlockedAhead(state, _catalog, ProbePedestrianObstacle, _pedestrians, i, _peerIndex))
                {
                    TryChooseEscape(state, i, ref escapeBudget);
                    state.SpeedNormalized = Math.Max(0f, state.SpeedNormalized - dt * 4.5f);
                    continue;
                }

                state.DecisionCooldown -= dt;
                if (state.DecisionCooldown <= 0f)
                {
                    CityPedestrianAi.TryChooseIntersectionTurn(state, _catalog, ProbePedestrianObstacle, _pedestrians, i, _peerIndex);
                }

                float intendedStep = spec.Speed * speedScale * dt;
                float nextX = state.X + state.DirX * intendedStep;
                float nextZ = state.Z + state.DirZ * intendedStep;

                ResolvePedestrianPeerSeparation(i, ref nextX, ref nextZ);
                ResolvePedestrianCollisions(ref nextX, ref nextZ);

                float actualDx = nextX - state.X;
                float actualDz = nextZ - state.Z;
                float actualDist = (float)Math.Sqrt(actualDx * actualDx + actualDz * actualDz);
                float forwardProgress = actualDx * state.DirX + actualDz * state.DirZ;

                state.X = nextX;
                state.Z = nextZ;
                _peerIndex.MovePoint(i, state.X, state.Z);

                // Blocked mid-step or corner-clipped -> immediately pick an open street direction (never stuck!)
                if (intendedStep > 1e-4f && forwardProgress < intendedStep * 0.40f)
                {
                    state.StuckTimer += dt;
                    TryChooseEscape(state, i, ref escapeBudget);
                    state.SpeedNormalized = Math.Max(0f, state.SpeedNormalized - dt * 4.5f);
                    continue;
                }

                state.StuckTimer = 0f;
                if (actualDist > 1e-4f)
                {
                    state.FacingX = actualDx / actualDist;
                    state.FacingZ = actualDz / actualDist;
                }

                float maxStep = Math.Max(1e-4f, spec.Speed * dt);
                state.SpeedNormalized = Clamp01(actualDist / maxStep);
                state.WalkPhase += actualDist * 2.2f;
            }
        }

        private void UpdateSensoryOverload(float dt)
        {
            float noiseExposure = 0f;
            for (int i = 0; i < _pedestrians.Length; i++)
            {
                CityPedestrianState p = _pedestrians[i];
                float dx = PlayerX - p.X;
                float dz = PlayerZ - p.Z;
                float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                if (dist < p.NoiseRadius)
                {
                    float proximity = 1f - (dist / p.NoiseRadius);
                    noiseExposure += p.CurrentNoiseLevel * (0.45f + 0.55f * proximity);
                }
            }

            // Quiet plaza has almost zero ambient noise
            float districtBase = CurrentDistrict == CityDistrict.TownHallPlaza ? 0.0f : 0.05f;
            AmbientNoiseIntensity = Clamp01(districtBase + noiseExposure);

            if (IsEarmuffActive)
            {
                Overload = Math.Max(0f, Overload - dt * 0.65f);
                return;
            }

            if (noiseExposure > 0.01f)
            {
                Overload = Math.Min(1f, Overload + noiseExposure * dt * OverloadFillRate);
                if (Overload >= 1f)
                {
                    OverwhelmedCount++;
                    _pauseTimer = OverwhelmedPauseSeconds;
                    Phase = CityPhase.OverwhelmedPause;
                }
            }
            else
            {
                Overload = Math.Max(0f, Overload - dt * 0.16f);
            }
        }

        private static float PingPong(float t, float length)
        {
            float mod = t % (length * 2f);
            if (mod < 0f) mod += length * 2f;
            return length - Math.Abs(mod - length);
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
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
