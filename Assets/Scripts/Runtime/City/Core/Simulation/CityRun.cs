using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure deterministic simulation for Phase 08 (City_Gameplay).
    /// Models 5-year-old Yuna navigating a nocturnal 3D isometric maze with her "Fome de ouvido"
    /// (timed 7s silence pulse / 3s fast recharge) to calm noisy crowds and illuminate the path to PREFEITURA.
    /// </summary>
    public sealed class CityRun
    {
        public const float PlayerRadius = 0.45f;
        public const float BaseMoveSpeed = 4.6f;
        public const float EarmuffActiveDuration = 7.0f;
        public const float EarmuffRechargeDuration = 3.0f;
        public const float OverwhelmedPauseDuration = 1.6f;
        public const float MaxSilenceWaveRadius = 26.0f;

        private readonly CityMazeCatalog _catalog;
        private readonly CityPedestrianState[] _pedestrians;
        private float _pauseTimer;

        public CityMazeCatalog Catalog => _catalog;
        public CityOpening Opening { get; }
        public CityCatRoomMiniStage CatRoom { get; }
        public CityFlowerHouseCinematic FlowerHouse { get; }
        public CityEndingCinematic Ending { get; }

        public CityPhase Phase { get; private set; }
        public CityStoryStage StoryStage { get; private set; }
        public CityDistrict CurrentDistrict { get; private set; }
        public CityEarmuffState EarmuffState { get; private set; }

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

        public CityRun(CityMazeCatalog catalog = null)
        {
            _catalog = catalog ?? CityMazeCatalog.CreateDefault();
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

            Reset();
        }

        public void Reset()
        {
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
            EarmuffNormalizedCharge = 1f;
            SilenceWaveRadius = 0f;
            AudioMuffleFactor = 0f;
            PathVisibility = 0f;
            BarrierOpenFactor = 0f;
            EarmuffActivationsCount = 0;
            OverwhelmedCount = 0;
            _pauseTimer = 0f;
            CurrentDistrict = _catalog.ResolveDistrict(PlayerZ);
            UpdatePedestrians(0f);
        }

        public void Step(CityInputFrame input, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            ElapsedSeconds += dt;
            UpdatePedestrians(dt);

            switch (Phase)
            {
                case CityPhase.Opening:
                    Speed = 0f;
                    if (input.AdvanceDialogue)
                    {
                        Opening.Advance();
                        if (Opening.IsComplete)
                        {
                            Phase = CityPhase.Exploring;
                        }
                    }
                    return;

                case CityPhase.OverwhelmedPause:
                    StepOverwhelmedPause(input, dt);
                    return;

                case CityPhase.CatRoomMiniStage:
                    Speed = 0f;
                    Overload = Math.Max(0f, Overload - dt * 0.5f);
                    CatRoom.Step(input.MoveX, input.TriggerEarmuffs || input.MoveZ > 0.35f, input.AdvanceDialogue, dt);
                    if (CatRoom.IsComplete)
                    {
                        StoryStage = CityStoryStage.GoingToCasa2;
                        PlayerX = _catalog.Casa1X - 1.4f;
                        PlayerZ = _catalog.Casa1Z;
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
                        PlayerX = _catalog.Casa2X + 1.4f;
                        PlayerZ = _catalog.Casa2Z;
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
            if (input.TriggerEarmuffs && EarmuffState == CityEarmuffState.Ready)
            {
                ActivateEarmuffs();
            }

            UpdateEarmuffLifecycle(dt);
            UpdateMovementAndCollisions(input.MoveX, input.MoveZ, dt);
            UpdateSensoryOverload(dt);

            CurrentDistrict = _catalog.ResolveDistrict(PlayerZ);

            // Check progressive story house triggers (Casa 1 -> Casa 2 -> Casa 3 Teatro)
            if (StoryStage == CityStoryStage.GoingToCasa1)
            {
                float dx1 = PlayerX - _catalog.Casa1X;
                float dz1 = PlayerZ - _catalog.Casa1Z;
                if ((dx1 * dx1 + dz1 * dz1) <= 2.15f * 2.15f)
                {
                    CatRoom.Reset();
                    Speed = 0f;
                    Phase = CityPhase.CatRoomMiniStage;
                    return;
                }
            }
            else if (StoryStage == CityStoryStage.GoingToCasa2)
            {
                float dx2 = PlayerX - _catalog.Casa2X;
                float dz2 = PlayerZ - _catalog.Casa2Z;
                if ((dx2 * dx2 + dz2 * dz2) <= 2.15f * 2.15f)
                {
                    FlowerHouse.Begin();
                    Speed = 0f;
                    Phase = CityPhase.FlowerHouseCinematic;
                    return;
                }
            }
            else if (StoryStage == CityStoryStage.GoingToTheater)
            {
                float dxGoal = PlayerX - _catalog.GoalX;
                float dzGoal = PlayerZ - _catalog.GoalZ;
                if ((dxGoal * dxGoal + dzGoal * dzGoal) <= (_catalog.GoalRadius * _catalog.GoalRadius))
                {
                    Phase = CityPhase.Ending;
                    Speed = 0f;
                    Overload = 0f;
                    Ending.Begin();
                }
            }
        }

        private void StepOverwhelmedPause(CityInputFrame input, float dt)
        {
            Speed = 0f;
            UpdateEarmuffLifecycle(dt);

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
            EarmuffTimer = EarmuffActiveDuration;
            EarmuffNormalizedCharge = 1f;
            SilenceWaveRadius = 0.5f;
            EarmuffActivationsCount++;
        }

        private void UpdateEarmuffLifecycle(float dt)
        {
            switch (EarmuffState)
            {
                case CityEarmuffState.Active:
                    EarmuffTimer -= dt;
                    SilenceWaveRadius = Math.Min(MaxSilenceWaveRadius, SilenceWaveRadius + dt * 22.0f);
                    AudioMuffleFactor = MoveTowards(AudioMuffleFactor, 1.0f, dt * 3.8f);
                    PathVisibility = MoveTowards(PathVisibility, 1.0f, dt * 2.8f);
                    BarrierOpenFactor = MoveTowards(BarrierOpenFactor, 1.0f, dt * 3.4f);
                    if (EarmuffTimer <= 0f)
                    {
                        EarmuffState = CityEarmuffState.Recharging;
                        EarmuffTimer = EarmuffRechargeDuration;
                        EarmuffNormalizedCharge = 0f;
                    }
                    else
                    {
                        EarmuffNormalizedCharge = Clamp01(EarmuffTimer / EarmuffActiveDuration);
                    }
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
                        EarmuffNormalizedCharge = Clamp01(1f - (EarmuffTimer / EarmuffRechargeDuration));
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

            ResolveWorldBounds(ref targetX, ref targetZ);
            ResolveBuildingCollisions(ref targetX, ref targetZ);
            ResolveLanternAndPropCollisions(ref targetX, ref targetZ);
            ResolveStreetBlockerCollisions(ref targetX, ref targetZ);

            // Strictly enforce mapped walkable route: Yuna can NEVER leave the mapped corridors!
            if (!_catalog.IsInsideMappedWalkableRoute(targetX, targetZ))
            {
                // Allow smooth wall-sliding along whichever single axis stays inside the mapped corridor
                bool xOk = _catalog.IsInsideMappedWalkableRoute(targetX, PlayerZ);
                bool zOk = _catalog.IsInsideMappedWalkableRoute(PlayerX, targetZ);
                if (xOk && !zOk)
                {
                    targetZ = PlayerZ;
                }
                else if (zOk && !xOk)
                {
                    targetX = PlayerX;
                }
                else
                {
                    targetX = PlayerX;
                    targetZ = PlayerZ;
                }
            }

            float actualDx = targetX - PlayerX;
            float actualDz = targetZ - PlayerZ;
            PlayerX = targetX;
            PlayerZ = targetZ;

            float actualDist = (float)Math.Sqrt(actualDx * actualDx + actualDz * actualDz);
            Speed = actualDist / dt;
            WalkCycle += actualDist * 2.4f;

            float dirLen = (float)Math.Sqrt(nx * nx + nz * nz);
            if (dirLen > 0.01f)
            {
                FacingX = nx / dirLen;
                FacingZ = nz / dirLen;
            }
        }

        private void ResolveWorldBounds(ref float x, ref float z)
        {
            float minX = _catalog.MinX + PlayerRadius;
            float maxX = _catalog.MaxX - PlayerRadius;
            float minZ = _catalog.MinZ + PlayerRadius;
            float maxZ = _catalog.MaxZ - PlayerRadius;

            if (x < minX) x = minX;
            if (x > maxX) x = maxX;
            if (z < minZ) z = minZ;
            if (z > maxZ) z = maxZ;
        }

        private void ResolveBuildingCollisions(ref float x, ref float z)
        {
            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 0; i < _catalog.Buildings.Count; i++)
                {
                    CityBuildingPlacement b = _catalog.Buildings[i];
                    ResolveAabbPush(ref x, ref z, b.CenterX, b.CenterZ, b.HalfWidth, b.HalfDepth);
                }
            }
        }

        private void ResolveStreetBlockerCollisions(ref float x, ref float z)
        {
            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                CityStreetBlocker sb = _catalog.StreetBlockers[i];
                // True-route blockers yield and open cleanly when Yuna wears her "Fome de ouvido";
                // decoy blockers STAY solid to guide the player diegetically!
                if (sb.ClearsWithEarmuffs && IsEarmuffActive)
                {
                    continue;
                }

                ResolveAabbPush(ref x, ref z, sb.CenterX, sb.CenterZ, sb.HalfWidth, sb.HalfDepth);
            }
        }

        private void ResolveLanternAndPropCollisions(ref float x, ref float z)
        {
            // Street lantern stone plinths (solid obstacles)
            for (int i = 0; i < _catalog.StreetLanterns.Count; i++)
            {
                CityWaypoint lantern = _catalog.StreetLanterns[i];
                ResolveAabbPush(ref x, ref z, lantern.X, lantern.Z, 0.30f, 0.30f);
            }

            // Sidewalk props (planters, benches, bollards, low stone walls, wooden crates)
            for (int i = 0; i < _catalog.StreetProps.Count; i++)
            {
                CityStreetPropPlacement prop = _catalog.StreetProps[i];
                GetPropColliderHalfExtents(prop.Kind, prop.YawDegrees, out float hw, out float hd);
                ResolveAabbPush(ref x, ref z, prop.X, prop.Z, hw, hd);
            }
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
                    halfW = 1.28f;
                    halfD = 0.30f;
                    break;
                case CityStreetPropKind.StoneBench:
                    halfW = 0.94f;
                    halfD = 0.32f;
                    break;
                case CityStreetPropKind.FlowerPlanter:
                    halfW = 0.74f;
                    halfD = 0.38f;
                    break;
                case CityStreetPropKind.WoodenCrateCluster:
                    halfW = 0.64f;
                    halfD = 0.44f;
                    break;
                case CityStreetPropKind.StreetTree:
                    halfW = 0.42f;
                    halfD = 0.42f;
                    break;
                case CityStreetPropKind.MossyBollard:
                default:
                    halfW = 0.28f;
                    halfD = 0.28f;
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
            float halfDepth)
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

            if (distSq < PlayerRadius * PlayerRadius)
            {
                if (distSq > 1e-6f)
                {
                    float dist = (float)Math.Sqrt(distSq);
                    float push = PlayerRadius - dist;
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
                    if (minPen == penLeft) x = minX - PlayerRadius;
                    else if (minPen == penRight) x = maxX + PlayerRadius;
                    else if (minPen == penBottom) z = minZ - PlayerRadius;
                    else z = maxZ + PlayerRadius;
                }
            }
        }

        private void UpdatePedestrians(float dt)
        {
            for (int i = 0; i < _catalog.Pedestrians.Count; i++)
            {
                CityPedestrianSpec spec = _catalog.Pedestrians[i];
                CityPedestrianState state = _pedestrians[i];

                float segDx = spec.EndX - spec.StartX;
                float segDz = spec.EndZ - spec.StartZ;
                float segLen = (float)Math.Sqrt(segDx * segDx + segDz * segDz);
                if (segLen < 0.01f)
                {
                    continue;
                }

                // Ping-pong patrol along street segment
                float speedScale = IsEarmuffActive ? 0.55f : 1.0f;
                float cycle = (ElapsedSeconds * spec.Speed * speedScale / segLen) + spec.PhaseOffset;
                float pingPong = PingPong(cycle, 1.0f);
                float nextX = spec.StartX + segDx * pingPong;
                float nextZ = spec.StartZ + segDz * pingPong;

                float moveDx = nextX - state.X;
                float moveDz = nextZ - state.Z;
                float stepLen = (float)Math.Sqrt(moveDx * moveDx + moveDz * moveDz);
                if (stepLen > 1e-4f)
                {
                    state.FacingX = moveDx / stepLen;
                    state.FacingZ = moveDz / stepLen;
                }

                state.X = nextX;
                state.Z = nextZ;
                state.WalkPhase += dt * spec.Speed * 3.0f * speedScale;
                state.IsCalmed = IsEarmuffActive;
                state.CurrentNoiseLevel = IsEarmuffActive ? 0.12f : spec.NoiseIntensity;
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
                Overload = Math.Min(1f, Overload + noiseExposure * dt * 0.85f);
                if (Overload >= 1f)
                {
                    OverwhelmedCount++;
                    _pauseTimer = OverwhelmedPauseDuration;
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
