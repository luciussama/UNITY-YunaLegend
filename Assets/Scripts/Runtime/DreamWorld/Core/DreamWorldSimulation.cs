using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Maquina de estados pura (sem engine) do Jardim dos Sonhos: abertura, travessia aerea
    /// (chao, folhas, gramas, besouros, abelhas, teias) e voo planado na folha.
    /// Coordenadas do roteiro (Y para baixo); a posicao de Yuna e a dos pes.
    /// </summary>
    public sealed class DreamWorldSimulation
    {
        public const string RescueMessage = "O vento do sonho amparou Yuna de volta à folha segura.";
        public const string ThornMessage = "Os espinhos rasgaram o voo da folha...";
        public const string LeafHint = "Aproxime-se da folha e aperte pulo para agarrá-la.";
        public const string GlideHint = "O vento levou Yuna na folha! Use W/S ou ▲/▼ para desviar dos espinhos.";
        public const string MudEscapeHint = "Uma barata gigante espreita atrás das pedras! Esconda-se atrás das pedras e segure S/↓ na lama para mergulhar.";
        public const string CockroachSpottedMessage = "Os olhos da barata gigante encontraram Yuna na lama!";
        public const string MudBreathMessage = "Yuna precisou subir da lama para respirar!";

        private readonly float[] climberBreakTimes;
        private readonly float[] beetleFlightTime;
        private readonly float[] previousBeetleFlightTime;
        private readonly float[] beetleWait;
        private readonly bool[] beetleArrived;
        private float regrabCooldown;
        private float glideTimer;
        private int lastClimberIndex = -1;
        private float cockroachClock;
        private float cockroachAnchorX;
        private float cockroachFootstepTimer;
        private float cockroachFootstepDecay;
        private float mudBreath;
        private float mudEnterStartX;
        private bool mudSplashTriggered;

        public DreamWorldSimulation(bool easyMode = false, bool skipOpening = false, int initialCheckpointIndex = -1)
        {
            EasyMode = easyMode;
            Layout = DreamWorldLayout.Build(easyMode);
            Opening = new DreamWorldOpeningTimeline();
            climberBreakTimes = new float[Layout.Climbers.Count];
            ResetClimbers();
            beetleFlightTime = new float[Layout.Beetles.Count];
            previousBeetleFlightTime = new float[Layout.Beetles.Count];
            beetleWait = new float[Layout.Beetles.Count];
            beetleArrived = new bool[Layout.Beetles.Count];
            CheckpointIndex = -1;
            ResetCockroachEscape();
            PlaceOnPlatform(Layout.Platforms[0], 400f);
            Phase = DreamWorldPhase.Opening;
            if (initialCheckpointIndex >= 0 && Layout.FindCheckpoint(initialCheckpointIndex).CheckpointIndex == initialCheckpointIndex)
            {
                Opening.Skip();
                CheckpointIndex = initialCheckpointIndex;
                RetryFromCheckpoint();
            }
            else if (skipOpening)
            {
                Opening.Skip();
                Phase = DreamWorldPhase.Grounded;
            }
        }

        public event Action<DreamWorldPhase> PhaseChanged;
        public event Action<int> CheckpointReached;
        public event Action<string> MessageRaised;

        public bool EasyMode { get; }
        public DreamWorldLayoutSpec Layout { get; }
        public DreamWorldOpeningTimeline Opening { get; }
        public DreamWorldPhase Phase { get; private set; }
        public float Time { get; private set; }
        public float PhaseTimer { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public bool UsesCameraFallBoundary { get; set; }
        public bool IsOnFallingClimber => Phase == DreamWorldPhase.Climbing && CurrentClimber.BreaksOnGrab;
        public bool IsDropping => IsOnFallingClimber || Phase == DreamWorldPhase.GlideFalling ||
            (Phase == DreamWorldPhase.Airborne && VelocityY > 0f && Y > airborneStartY + 85f);

        private float airborneStartY;

        public void ResolveFallBoundary(bool fullyBelowCamera)
        {
            if (fullyBelowCamera && IsDropping)
            {
                Fail(RescueMessage);
            }
        }
        public int Facing { get; private set; } = 1;
        public int CheckpointIndex { get; private set; }
        public int ClimberIndex { get; private set; } = -1;
        public DreamWorldSupportKind SupportKind { get; private set; }
        public int SupportIndex { get; private set; } = -1;
        public int Falls { get; private set; }
        public float GlidePitch { get; private set; }
        public bool IsWalking { get; private set; }
        public bool IsHiddenBehindRock { get; private set; }
        public bool IsSubmergedInMud => Phase == DreamWorldPhase.MudSubmerged;
        public bool IsHiddenFromCockroach => IsHiddenBehindRock
            || Phase == DreamWorldPhase.MudSubmerged
            || (Phase == DreamWorldPhase.MudEnter && MudTransitionProgress >= 0.35f);
        public int ActiveCoverRockIndex { get; private set; } = -1;
        public int ActiveMudPoolIndex { get; private set; } = -1;
        public float CockroachX { get; private set; }
        public float CockroachBeamX { get; private set; }
        public float CockroachBeamVelocityX { get; private set; }
        public float CockroachWalkPhase { get; private set; }
        public int CockroachFootstepCount { get; private set; }
        public float CockroachFootstepImpact { get; private set; }
        public float CockroachEyePulse { get; private set; } = 1f;
        public float MudTransitionProgress { get; private set; }
        public int MudSplashCount { get; private set; }
        public float CockroachBeamHalfWidth => EasyMode
            ? DreamWorldConfig.CockroachBeamHalfWidthEasy
            : DreamWorldConfig.CockroachBeamHalfWidthNormal;
        public float CockroachDetectionLevel { get; private set; }
        public bool IsCockroachBeamBlockedByRock { get; private set; }
        public float MudBreathNormalized => DreamWorldMath.Clamp01(mudBreath / MaxMudBreath);
        public bool IsInCockroachZone => X >= DreamWorldConfig.MudEscapeStartX
            && X < DreamWorldConfig.MudEscapeFinishX
            && (Phase == DreamWorldPhase.Grounded
                || Phase == DreamWorldPhase.Airborne
                || Phase == DreamWorldPhase.MudEnter
                || Phase == DreamWorldPhase.MudSubmerged
                || Phase == DreamWorldPhase.MudExit);

        private float MaxMudBreath => EasyMode ? DreamWorldConfig.MudMaxBreathEasy : DreamWorldConfig.MudMaxBreathNormal;

        public DreamWorldClimberSpec CurrentClimber => ClimberIndex >= 0 ? Layout.Climbers[ClimberIndex] : null;

        public float ClimberBreakAge(int index) => Time - climberBreakTimes[index];

        public float ClimberDrop(int index)
        {
            float age = Math.Max(0f, ClimberBreakAge(index));
            return 0.5f * DreamWorldConfig.BreakingGrassDropAcceleration * age * age;
        }

        public float ClimberLean(int index)
        {
            float age = ClimberBreakAge(index);
            DreamWorldClimberSpec climber = Layout.Climbers[index];
            if (age < 0f)
            {
                return climber.LeanRadians(Time);
            }

            float initialLean = climber.LeanRadians(climberBreakTimes[index]);
            return initialLean + Math.Min(age * DreamWorldConfig.BreakingGrassTiltSpeed, 1.5f);
        }

        public float ClimberXAt(int index, float y)
        {
            DreamWorldClimberSpec climber = Layout.Climbers[index];
            if (ClimberBreakAge(index) < 0f)
            {
                return climber.XAt(y, Time);
            }

            float height = climber.Bottom + ClimberDrop(index) - y;
            return climber.BaseX + (height * (float)Math.Tan(ClimberLean(index)));
        }

        private void ResetClimbers()
        {
            for (int i = 0; i < climberBreakTimes.Length; i++)
            {
                climberBreakTimes[i] = float.PositiveInfinity;
            }
        }

        public int SectionIndex
        {
            get
            {
                int found = 0;
                for (int i = 0; i < Layout.Sections.Count; i++)
                {
                    if (X >= Layout.Sections[i].StartX)
                    {
                        found = i;
                    }
                }

                return found;
            }
        }

        public bool IsBeetleArrived(int index) => beetleArrived[index];

        public float BeetleProgress(int index)
        {
            DreamWorldBeetleSpec beetle = Layout.Beetles[index];
            return DreamWorldMath.Clamp01(beetleFlightTime[index] / beetle.Duration);
        }

        public DreamWorldPoint BeetlePosition(int index) => BeetlePositionAt(index, beetleFlightTime[index], Time);

        public DreamWorldPoint BeePosition(int index) => BeePositionAt(index, Time);

        private DreamWorldPoint BeetlePositionAt(int index, float flightTime, float time)
        {
            DreamWorldBeetleSpec beetle = Layout.Beetles[index];
            DreamWorldPoint pose = beetle.PositionAt(flightTime / beetle.Duration);
            return new DreamWorldPoint(pose.X, pose.Y - DreamWorldInsectSupport.BeetleBobAt(index, time));
        }

        private DreamWorldPoint BeePositionAt(int index, float time)
        {
            DreamWorldBeeSpec bee = Layout.Bees[index];
            return new DreamWorldPoint(bee.X, bee.TopAt(time) - DreamWorldInsectSupport.BeeBobAt(index, time));
        }

        public void Step(DreamWorldInput input, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            Time += dt;
            PhaseTimer += dt;
            regrabCooldown = Math.Max(0f, regrabCooldown - dt);
            UpdateBeetles(dt);
            IsWalking = false;

            switch (Phase)
            {
                case DreamWorldPhase.Opening:
                    StepOpening(input, dt);
                    break;
                case DreamWorldPhase.Grounded:
                    StepGrounded(input, dt);
                    break;
                case DreamWorldPhase.Airborne:
                    StepAirborne(input, dt);
                    break;
                case DreamWorldPhase.Climbing:
                    StepClimbing(input, dt);
                    break;
                case DreamWorldPhase.GlideApproach:
                    StepGlideApproach(input, dt);
                    break;
                case DreamWorldPhase.GlideGust:
                    StepGlideGust();
                    break;
                case DreamWorldPhase.Gliding:
                    StepGliding(input, dt);
                    break;
                case DreamWorldPhase.GlideFalling:
                    StepGlideFalling(dt);
                    break;
                case DreamWorldPhase.GlideLanding:
                    StepGlideLanding();
                    break;
                case DreamWorldPhase.MudEnter:
                    StepMudEnter(dt);
                    break;
                case DreamWorldPhase.MudSubmerged:
                    StepMudSubmerged(input, dt);
                    break;
                case DreamWorldPhase.MudExit:
                    StepMudExit(input, dt);
                    break;
                case DreamWorldPhase.GameOver:
                    if (input.JumpPressed && PhaseTimer > 0.5f)
                    {
                        RetryFromCheckpoint();
                    }

                    break;
            }

            UpdateCockroachEscape(dt);
        }

        public void RetryFromCheckpoint()
        {
            DreamWorldPlatformSpec checkpoint = CheckpointIndex >= 0
                ? Layout.FindCheckpoint(CheckpointIndex)
                : Layout.Platforms[0];
            ResetBeetles();
            ResetClimbers();
            ResetCockroachEscape();
            regrabCooldown = 0f;
            float spawnOffset = checkpoint.CheckpointIndex == DreamWorldConfig.MudEscapeCheckpointIndex
                ? 138f
                : Math.Min(80f, checkpoint.Width * 0.3f);
            PlaceOnPlatform(checkpoint, spawnOffset);
            SetPhase(DreamWorldPhase.Grounded);
            if (checkpoint.CheckpointIndex == DreamWorldConfig.GlideCheckpointIndex)
            {
                SetPhase(DreamWorldPhase.GlideApproach);
            }
        }

        private void StepOpening(DreamWorldInput input, float dt)
        {
            Opening.Tick(dt, input.JumpPressed);
            if (Opening.IsFinished)
            {
                SetPhase(DreamWorldPhase.Grounded);
            }
        }

        private void StepGrounded(DreamWorldInput input, float dt)
        {
            if (SupportKind == DreamWorldSupportKind.Beetle)
            {
                DreamWorldPoint beetle = BeetlePosition(SupportIndex);
                X += beetle.X - BeetlePositionCache.X;
                BeetlePositionCache = beetle;
            }

            float move = DreamWorldMath.Clamp(input.Move, -1f, 1f);
            if (Math.Abs(move) > 0.05f)
            {
                Facing = move > 0f ? 1 : -1;
                IsWalking = true;
            }

            float speed = DreamWorldConfig.WalkSpeed;
            if (SupportKind == DreamWorldSupportKind.Platform && SupportIndex >= 0
                && Layout.Platforms[SupportIndex].Kind == DreamWorldPlatformKind.MudGround)
            {
                speed *= DreamWorldConfig.MudWalkSpeedMultiplier;
            }

            VelocityX = move * speed;
            X += VelocityX * dt;
            if (!TryGetSupportSurface(out float supportTop))
            {
                StartFalling();
                return;
            }

            Y = supportTop;
            VelocityY = 0f;

            if (X >= DreamWorldConfig.MudEscapeFinishX)
            {
                IsWalking = false;
                VelocityX = 0f;
                SetPhase(DreamWorldPhase.Finished);
                return;
            }

            int mudPoolIndex = FindMudPoolAt(X);
            if (mudPoolIndex >= 0 && input.Vertical <= DreamWorldConfig.MudDiveInputThreshold && mudBreath > 0.35f)
            {
                ActiveMudPoolIndex = mudPoolIndex;
                IsWalking = false;
                VelocityX = 0f;
                mudEnterStartX = X;
                mudSplashTriggered = false;
                MudTransitionProgress = 0f;
                SetPhase(DreamWorldPhase.MudEnter);
                return;
            }

            if (input.JumpPressed)
            {
                LeaveSupport();
                VelocityY = -DreamWorldConfig.GroundJumpImpulse;
                SetPhase(DreamWorldPhase.Airborne);
            }
        }

        private void StepAirborne(DreamWorldInput input, float dt)
        {
            float move = DreamWorldMath.Clamp(input.Move, -1f, 1f);
            if (Math.Abs(move) > 0.05f)
            {
                Facing = move > 0f ? 1 : -1;
                float target = move * Math.Max(DreamWorldConfig.WalkSpeed, Math.Abs(VelocityX));
                VelocityX = DreamWorldMath.MoveTowards(VelocityX, target, DreamWorldConfig.AirControlAcceleration * dt);
            }

            float previousX = X;
            float previousY = Y;
            VelocityY += DreamWorldConfig.Gravity * dt;
            X += VelocityX * dt;
            Y += VelocityY * dt;

            if (VelocityY >= 0f && TryLand(previousX, previousY, Time - dt))
            {
                return;
            }

            if (regrabCooldown <= 0f && TryGrab())
            {
                return;
            }

            float fallLimit = X >= DreamWorldConfig.MudEscapeStartX
                ? DreamWorldConfig.MudEscapeGroundTop + 450f
                : DreamWorldConfig.FallLimit;
            if (!UsesCameraFallBoundary && Y > fallLimit)
            {
                Fail(RescueMessage);
            }
        }

        private void StepClimbing(DreamWorldInput input, float dt)
        {
            DreamWorldClimberSpec climber = CurrentClimber;
            float vertical = DreamWorldMath.Clamp(input.Vertical, -1f, 1f);
            float drop = ClimberDrop(ClimberIndex);
            float breakAge = ClimberBreakAge(ClimberIndex);
            float dropSpeed = DreamWorldConfig.BreakingGrassDropAcceleration * Math.Max(0f, breakAge);
            float previousDropSpeed = Math.Max(0f, dropSpeed - (DreamWorldConfig.BreakingGrassDropAcceleration * dt));
            float minY = climber.Top + DreamWorldConfig.YunaBodyHeight + drop;
            Y = DreamWorldMath.Clamp(Y + (((dropSpeed + previousDropSpeed) * 0.5f - vertical * DreamWorldConfig.ClimbSpeed) * dt), minY, climber.Bottom + drop);
            X = ClimberXAt(ClimberIndex, Y);
            VelocityX = climber.SwayVelocityAt(Y, Time);
            VelocityY = dropSpeed;

            if (climber.Kind == DreamWorldClimberKind.Web)
            {
                DreamWorldSpiderSpec spider = SpiderForClimber(ClimberIndex);
                if (!CanReachSilk(spider, Y))
                {
                    LeaveClimber();
                    return;
                }

                if (TouchesSpider(spider, Y))
                {
                    Fail(RescueMessage);
                    return;
                }
            }

            if (!input.JumpPressed)
            {
                if (IsOnFallingClimber && !UsesCameraFallBoundary &&
                    climber.Top + drop > DreamWorldConfig.FallLimit)
                {
                    Fail(RescueMessage);
                }

                return;
            }

            int direction = input.Move < -0.05f ? -1 : 1;
            Facing = direction;
            float jumpSpeed = climber.BreaksOnGrab ? DreamWorldConfig.BreakingGrassJumpLateral : DreamWorldConfig.ClimbJumpLateral;
            VelocityX = (direction * jumpSpeed) + (DreamWorldConfig.ClimbSwayInheritance * VelocityX);
            VelocityY = -DreamWorldConfig.ClimbJumpVertical;
            LeaveClimber();
        }

        private void LeaveClimber()
        {
            lastClimberIndex = ClimberIndex;
            ClimberIndex = -1;
            regrabCooldown = DreamWorldConfig.RegrabCooldown;
            SetPhase(DreamWorldPhase.Airborne);
        }

        private void StepGlideApproach(DreamWorldInput input, float dt)
        {
            float move = DreamWorldMath.Clamp(input.Move, -1f, 1f);
            IsWalking = Math.Abs(move) > 0.05f;
            if (IsWalking)
            {
                Facing = move > 0f ? 1 : -1;
            }

            DreamWorldPlatformSpec platform = Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex);
            X = DreamWorldMath.Clamp(X + move * DreamWorldConfig.WalkSpeed * dt, platform.Left, platform.Right);
            Y = platform.Top;
            VelocityX = IsWalking ? move * DreamWorldConfig.WalkSpeed : 0f;
            if (input.JumpPressed && Math.Abs(X - DreamWorldConfig.GlideApproachTipX) <= 55f)
            {
                SetPhase(DreamWorldPhase.GlideGust);
                MessageRaised?.Invoke(GlideHint);
            }
        }

        private void StepGlideGust()
        {
            float t = DreamWorldMath.Clamp01(PhaseTimer / DreamWorldConfig.GlideGustDuration);
            float baseY = Layout.FindCheckpoint(DreamWorldConfig.GlideCheckpointIndex).Top;
            // Accelerate out of the pickup, then carry the impulse into forward flight.
            float travel = t * t * (2f - t);
            X = DreamWorldMath.Lerp(gustStartX, DreamWorldConfig.GlideStartX, travel);
            Y = baseY - (DreamWorldConfig.GlideGustRise * travel);
            GlidePitch = -0.18f * (float)Math.Sin(Math.PI * t);
            if (t >= 1f)
            {
                VelocityY = 0f;
                glideTimer = 0f;
                SetPhase(DreamWorldPhase.Gliding);
            }
        }

        private void StepGliding(DreamWorldInput input, float dt)
        {
            glideTimer += dt;
            float vertical = DreamWorldMath.Clamp(input.Vertical, -1f, 1f);
            float targetVy = Math.Abs(vertical) > 0.05f
                ? -vertical * DreamWorldConfig.GlideMaxVertical
                : DreamWorldConfig.GlideSink;
            VelocityY = DreamWorldMath.MoveTowards(VelocityY, targetVy, DreamWorldConfig.GlideVerticalAcceleration * dt);
            VelocityX = DreamWorldConfig.GlideForwardSpeed;
            X += VelocityX * dt;
            Y += VelocityY * dt;
            GlidePitch = DreamWorldConfig.GlideMaxPitchRadians * DreamWorldMath.Clamp(VelocityY / DreamWorldConfig.GlideMaxVertical, -1f, 1f);

            if (HitsThorn() || Math.Abs(GliderCenterY - Layout.CorridorCenterAt(X)) > DreamWorldConfig.CorridorEscapeDistance)
            {
                Falls++;
                MessageRaised?.Invoke(ThornMessage);
                SetPhase(DreamWorldPhase.GlideFalling);
                return;
            }

            if (X >= DreamWorldConfig.GlideEndX)
            {
                SetPhase(DreamWorldPhase.GlideLanding);
            }
        }

        private void StepGlideFalling(float dt)
        {
            VelocityY += DreamWorldConfig.Gravity * 0.5f * dt;
            Y += VelocityY * dt;
            X += VelocityX * 0.3f * dt;
            if (!UsesCameraFallBoundary && PhaseTimer >= DreamWorldConfig.GlideFallingDuration)
            {
                RetryFromCheckpoint();
            }
        }

        private float gustStartX;
        private float landingStartX;
        private float landingStartY;

        private void StepGlideLanding()
        {
            if (PhaseTimer <= 0.0001f || landingStartX <= 0f)
            {
                landingStartX = X;
                landingStartY = Y;
            }

            float t = DreamWorldMath.Clamp01(PhaseTimer / DreamWorldConfig.GlideLandingDuration);
            DreamWorldPlatformSpec mudStart = Layout.FindCheckpoint(DreamWorldConfig.MudEscapeCheckpointIndex);
            float targetX = DreamWorldConfig.GlideFinishX;
            float targetY = DreamWorldLayout.MudTerrainTopAt(targetX);
            // O vento cessa: movimento horizontal desacelera enquanto Yuna despenca verticalmente do ceu.
            float horizEase = 1f - ((1f - t) * (1f - t));
            X = DreamWorldMath.Lerp(landingStartX, targetX, horizEase);
            Y = DreamWorldMath.Lerp(landingStartY, targetY, t * t);
            GlidePitch = DreamWorldMath.Lerp(0.05f, 0.52f, t);
            if (t >= 1f)
            {
                int mudIndex = Layout.Platforms.IndexOf(mudStart);
                ResetCockroachEscape();
                MudSplashCount++;
                LandOn(DreamWorldSupportKind.Platform, mudIndex, targetY);
                MessageRaised?.Invoke(MudEscapeHint);
            }
        }

        private void StepMudEnter(float dt)
        {
            VelocityX = 0f;
            VelocityY = 0f;
            MudTransitionProgress = DreamWorldMath.Clamp01(PhaseTimer / DreamWorldConfig.MudEnterDuration);
            Y = DreamWorldLayout.MudTerrainTopAt(X);

            if (!mudSplashTriggered && MudTransitionProgress >= 0.55f)
            {
                mudSplashTriggered = true;
                MudSplashCount++;
            }

            if (MudTransitionProgress >= 1f)
            {
                MudTransitionProgress = 1f;
                SetPhase(DreamWorldPhase.MudSubmerged);
            }
        }

        private void StepMudSubmerged(DreamWorldInput input, float dt)
        {
            VelocityX = 0f;
            VelocityY = 0f;
            Y = DreamWorldLayout.MudTerrainTopAt(X);
            mudBreath = Math.Max(0f, mudBreath - dt);
            ActiveMudPoolIndex = FindMudPoolAt(X);

            if (ActiveMudPoolIndex < 0 || input.Vertical > DreamWorldConfig.MudDiveInputThreshold || input.JumpPressed)
            {
                MudTransitionProgress = 0f;
                SetPhase(DreamWorldPhase.MudExit);
                return;
            }

            if (mudBreath <= 0f)
            {
                MessageRaised?.Invoke(MudBreathMessage);
                MudTransitionProgress = 0f;
                SetPhase(DreamWorldPhase.MudExit);
            }
        }

        private void StepMudExit(DreamWorldInput input, float dt)
        {
            float move = DreamWorldMath.Clamp(input.Move, -1f, 1f);
            if (Math.Abs(move) > 0.05f)
            {
                Facing = move > 0f ? 1 : -1;
            }

            // Slow effortful climb out of the mud bank.
            VelocityX = move * DreamWorldConfig.WalkSpeed * 0.38f;
            X += VelocityX * dt;
            Y = DreamWorldLayout.MudTerrainTopAt(X);
            VelocityY = 0f;
            MudTransitionProgress = DreamWorldMath.Clamp01(PhaseTimer / DreamWorldConfig.MudExitDuration);

            if (MudTransitionProgress >= 1f)
            {
                MudTransitionProgress = 0f;
                SetPhase(DreamWorldPhase.Grounded);
            }
        }

        private void ResetCockroachEscape()
        {
            cockroachClock = 0f;
            cockroachFootstepTimer = 0f;
            cockroachFootstepDecay = 0f;
            CockroachFootstepImpact = 0f;
            CockroachWalkPhase = 0f;
            CockroachEyePulse = 1f;
            MudTransitionProgress = 0f;
            mudBreath = MaxMudBreath;
            cockroachAnchorX = DreamWorldConfig.MudEscapeStartX + 680f;
            CockroachX = cockroachAnchorX;
            CockroachBeamX = CockroachX;
            CockroachBeamVelocityX = 0f;
            CockroachDetectionLevel = 0f;
            IsHiddenBehindRock = false;
            ActiveCoverRockIndex = -1;
            ActiveMudPoolIndex = -1;
            IsCockroachBeamBlockedByRock = false;
        }

        private void UpdateCockroachEscape(float dt)
        {
            bool activeScenery = IsInCockroachZone || Phase == DreamWorldPhase.GlideLanding;
            if (!activeScenery)
            {
                IsHiddenBehindRock = false;
                ActiveCoverRockIndex = -1;
                ActiveMudPoolIndex = -1;
                CockroachDetectionLevel = 0f;
                CockroachFootstepImpact = 0f;
                return;
            }

            cockroachClock += dt;
            float desiredAnchorX = DreamWorldMath.Clamp(
                X + 180f,
                DreamWorldConfig.MudEscapeStartX + 420f,
                DreamWorldConfig.MudEscapeFinishX - 240f);
            cockroachAnchorX = DreamWorldMath.MoveTowards(cockroachAnchorX, desiredAnchorX, DreamWorldConfig.CockroachTrackSpeed * dt);

            float patrolOmega = (float)(2.0 * Math.PI / DreamWorldConfig.CockroachPatrolPeriod);
            float patrolOffset = DreamWorldConfig.CockroachPatrolAmplitude * (float)Math.Sin(patrolOmega * cockroachClock);
            CockroachX = cockroachAnchorX + patrolOffset;
            CockroachWalkPhase = cockroachClock * 3.1f;
            CockroachEyePulse = 1f + (0.14f * (float)Math.Sin(cockroachClock * 4.2f));

            // Heavy colossal footsteps trigger screen shake, dust, vegetation tremor, and puddle ripples.
            cockroachFootstepTimer += dt;
            if (cockroachFootstepTimer >= DreamWorldConfig.CockroachFootstepInterval)
            {
                cockroachFootstepTimer -= DreamWorldConfig.CockroachFootstepInterval;
                CockroachFootstepCount++;
                cockroachFootstepDecay = DreamWorldConfig.CockroachFootstepShakeDuration;
            }

            if (cockroachFootstepDecay > 0f)
            {
                cockroachFootstepDecay = Math.Max(0f, cockroachFootstepDecay - dt);
                float norm = cockroachFootstepDecay / DreamWorldConfig.CockroachFootstepShakeDuration;
                CockroachFootstepImpact = norm * norm;
            }
            else
            {
                CockroachFootstepImpact = 0f;
            }

            float period = EasyMode ? DreamWorldConfig.CockroachSweepPeriodEasy : DreamWorldConfig.CockroachSweepPeriodNormal;
            float omega = (float)(2.0 * Math.PI / period);
            float sweepPhase = omega * cockroachClock;
            CockroachBeamX = cockroachAnchorX + (DreamWorldConfig.CockroachSweepAmplitude * (float)Math.Sin(sweepPhase));
            CockroachBeamVelocityX = DreamWorldConfig.CockroachSweepAmplitude * omega * (float)Math.Cos(sweepPhase);
            IsCockroachBeamBlockedByRock = FindCoverRockAt(CockroachBeamX) >= 0;

            ActiveCoverRockIndex = FindCoverRockAt(X);
            ActiveMudPoolIndex = FindMudPoolAt(X);
            IsHiddenBehindRock = Phase == DreamWorldPhase.Grounded && ActiveCoverRockIndex >= 0;

            if (!IsInCockroachZone)
            {
                CockroachDetectionLevel = 0f;
                return;
            }

            if (Phase != DreamWorldPhase.MudSubmerged)
            {
                mudBreath = Math.Min(MaxMudBreath, mudBreath + (DreamWorldConfig.MudBreathRecoveryRate * dt));
            }

            if (X < DreamWorldConfig.MudEscapeSafeEntryX)
            {
                CockroachDetectionLevel = 0f;
                return;
            }

            bool inBeam = Math.Abs(X - CockroachBeamX) <= CockroachBeamHalfWidth;
            if (inBeam && !IsHiddenFromCockroach)
            {
                float detectSeconds = EasyMode
                    ? DreamWorldConfig.CockroachDetectSecondsEasy
                    : DreamWorldConfig.CockroachDetectSecondsNormal;
                CockroachDetectionLevel = DreamWorldMath.Clamp01(CockroachDetectionLevel + (dt / detectSeconds));
                if (CockroachDetectionLevel >= 1f)
                {
                    Fail(CockroachSpottedMessage);
                }
            }
            else
            {
                CockroachDetectionLevel = Math.Max(0f, CockroachDetectionLevel - (DreamWorldConfig.CockroachDetectDecayRate * dt));
            }
        }

        private int FindCoverRockAt(float x)
        {
            for (int i = 0; i < Layout.CoverRocks.Count; i++)
            {
                if (Layout.CoverRocks[i].CoversX(x))
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindMudPoolAt(float x)
        {
            for (int i = 0; i < Layout.MudPools.Count; i++)
            {
                if (Layout.MudPools[i].ContainsX(x))
                {
                    return i;
                }
            }

            return -1;
        }

        public float GliderCenterY => Y - (DreamWorldConfig.YunaBodyHeight * 0.5f);

        private bool HitsThorn()
        {
            float center = GliderCenterY;
            float half = DreamWorldConfig.GliderHalfHeight;
            float topEdge = center - half;
            float bottomEdge = center + half;

            foreach (DreamWorldThornPairSpec thorn in Layout.Thorns)
            {
                float upperRoot = thorn.UpperTip - thorn.UpperLength;
                float lowerRoot = thorn.LowerTip + thorn.LowerLength;
                bool hitsUpper = Math.Abs(X - thorn.X) <= thorn.UpperHalfThickness
                    && topEdge < thorn.UpperTip
                    && bottomEdge > upperRoot;
                bool hitsLower = Math.Abs(X - thorn.X) <= thorn.LowerHalfThickness
                    && bottomEdge > thorn.LowerTip
                    && topEdge < lowerRoot;
                if (hitsUpper || hitsLower)
                {
                    return true;
                }
            }

            return false;
        }

        public DreamWorldSpiderSpec SpiderForClimber(int climberIndex)
        {
            foreach (DreamWorldSpiderSpec spider in Layout.Spiders)
            {
                if (spider.ClimberIndex == climberIndex)
                {
                    return spider;
                }
            }

            return null;
        }

        private bool CanReachSilk(DreamWorldSpiderSpec spider, float feetY)
        {
            return spider != null && spider.HasSilkAt(Time) &&
                feetY - DreamWorldConfig.YunaBodyHeight <= spider.YAt(Time);
        }

        private bool TouchesSpider(DreamWorldSpiderSpec spider, float feetY)
        {
            float mid = feetY - (DreamWorldConfig.YunaBodyHeight * 0.5f);
            return Math.Abs(spider.YAt(Time) - mid) < DreamWorldConfig.SpiderHitHalfHeight + (DreamWorldConfig.YunaBodyHeight * 0.5f);
        }

        private bool TryLand(float previousX, float previousY, float previousTime)
        {
            float extra = EasyMode ? DreamWorldConfig.EasyLandingExtraWidth * 0.5f : 0f;
            for (int i = 0; i < Layout.Platforms.Count; i++)
            {
                DreamWorldPlatformSpec platform = Layout.Platforms[i];
                float platformTop = platform.Kind == DreamWorldPlatformKind.MudGround
                    ? DreamWorldLayout.MudTerrainTopAt(X)
                    : platform.Top;
                if (Crosses(previousY, platformTop, 0f) && Within(X, platform.Left - extra, platform.Right + extra))
                {
                    LandOn(DreamWorldSupportKind.Platform, i, platformTop);
                    return true;
                }
            }

            for (int i = 0; i < Layout.Beetles.Count; i++)
            {
                DreamWorldPoint previous = BeetlePositionAt(i, previousBeetleFlightTime[i], previousTime);
                if (TryLandOnInsect(DreamWorldSupportKind.Beetle, i, DreamWorldInsectSupport.Beetle,
                    BeetlePosition(i), previous, previousX, previousY))
                {
                    return true;
                }
            }

            for (int i = 0; i < Layout.Bees.Count; i++)
            {
                if (TryLandOnInsect(DreamWorldSupportKind.Bee, i, DreamWorldInsectSupport.Bee,
                    BeePosition(i), BeePositionAt(i, previousTime), previousX, previousY))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryLandOnInsect(DreamWorldSupportKind kind, int index, DreamWorldInsectSupport profile,
            DreamWorldPoint pose, DreamWorldPoint previous, float previousX, float previousY)
        {
            float offset = X - pose.X;
            if (!Within(offset, profile.Left, profile.Right))
            {
                return false;
            }

            float top = pose.Y + profile.TopAt(offset);
            float previousTop = previous.Y + profile.TopAt(previousX - previous.X);
            if (previousY > previousTop || Y < top)
            {
                return false;
            }

            LandOn(kind, index, top);
            return true;
        }

        private bool Crosses(float previousY, float top, float tolerance)
        {
            return previousY <= top + tolerance && Y >= top;
        }

        private static bool Within(float value, float min, float max)
        {
            return value >= min && value <= max;
        }

        private void LandOn(DreamWorldSupportKind kind, int index, float top)
        {
            SupportKind = kind;
            SupportIndex = index;
            Y = top;
            VelocityY = 0f;
            lastClimberIndex = -1;
            SetPhase(DreamWorldPhase.Grounded);

            if (kind == DreamWorldSupportKind.Beetle)
            {
                BeetlePositionCache = BeetlePosition(index);
                beetleWait[index] = 0f;
                return;
            }

            if (kind != DreamWorldSupportKind.Platform)
            {
                return;
            }

            DreamWorldPlatformSpec platform = Layout.Platforms[index];
            if (platform.CheckpointIndex > CheckpointIndex)
            {
                CheckpointIndex = platform.CheckpointIndex;
                CheckpointReached?.Invoke(CheckpointIndex);
            }

            if (platform.CheckpointIndex == DreamWorldConfig.GlideCheckpointIndex)
            {
                SetPhase(DreamWorldPhase.GlideApproach);
            }
        }

        private bool TryGrab()
        {
            float capture = DreamWorldConfig.ClimberCaptureHalfWidth + (EasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
            for (int i = 0; i < Layout.Climbers.Count; i++)
            {
                if (i == lastClimberIndex || ClimberBreakAge(i) >= 0f)
                {
                    continue;
                }

                DreamWorldClimberSpec climber = Layout.Climbers[i];
                float minY = climber.Top + DreamWorldConfig.YunaBodyHeight;
                if (Y < minY - 40f || Y > climber.Bottom)
                {
                    continue;
                }

                if (Math.Abs(X - climber.XAt(Y, Time)) > capture)
                {
                    continue;
                }

                if (climber.Kind == DreamWorldClimberKind.Web)
                {
                    DreamWorldSpiderSpec spider = SpiderForClimber(i);
                    if (!CanReachSilk(spider, Y))
                    {
                        continue;
                    }

                    if (TouchesSpider(spider, Y))
                    {
                        Fail(RescueMessage);
                        return true;
                    }
                }

                ClimberIndex = i;
                Y = Math.Max(Y, minY);
                X = climber.XAt(Y, Time);
                SupportKind = DreamWorldSupportKind.None;
                SupportIndex = -1;
                if (climber.BreaksOnGrab)
                {
                    climberBreakTimes[i] = Time;
                }

                SetPhase(DreamWorldPhase.Climbing);
                return true;
            }

            return false;
        }

        private bool TryGetSupportSurface(out float top)
        {
            switch (SupportKind)
            {
                case DreamWorldSupportKind.Platform:
                    DreamWorldPlatformSpec platform = Layout.Platforms[SupportIndex];
                    top = platform.Kind == DreamWorldPlatformKind.MudGround
                        ? DreamWorldLayout.MudTerrainTopAt(X)
                        : platform.Top;
                    float margin = DreamWorldConfig.YunaHalfWidth;
                    if (EasyMode)
                    {
                        margin = Math.Max(margin, DreamWorldConfig.EasyLandingExtraWidth * 0.5f);
                    }

                    return Within(X, platform.Left - margin, platform.Right + margin);
                case DreamWorldSupportKind.Beetle:
                    return TryGetInsectSupport(DreamWorldInsectSupport.Beetle, BeetlePosition(SupportIndex), out top);
                case DreamWorldSupportKind.Bee:
                    return TryGetInsectSupport(DreamWorldInsectSupport.Bee, BeePosition(SupportIndex), out top);
                default:
                    top = 0f;
                    return false;
            }
        }

        private bool TryGetInsectSupport(DreamWorldInsectSupport profile, DreamWorldPoint pose, out float top)
        {
            float offset = X - pose.X;
            top = pose.Y + profile.TopAt(offset);
            return Within(offset, profile.Left, profile.Right);
        }

        private DreamWorldPoint BeetlePositionCache { get; set; }

        private void UpdateBeetles(float dt)
        {
            for (int i = 0; i < Layout.Beetles.Count; i++)
            {
                previousBeetleFlightTime[i] = beetleFlightTime[i];
                bool riding = (Phase == DreamWorldPhase.Grounded) && SupportKind == DreamWorldSupportKind.Beetle && SupportIndex == i;
                if (riding)
                {
                    if (beetleWait[i] < DreamWorldConfig.BeetleTakeoffDelay)
                    {
                        beetleWait[i] += dt;
                        continue;
                    }

                    beetleFlightTime[i] = Math.Min(Layout.Beetles[i].Duration, beetleFlightTime[i] + dt);
                    beetleArrived[i] = beetleFlightTime[i] >= Layout.Beetles[i].Duration;
                    continue;
                }

                if (!beetleArrived[i] && beetleFlightTime[i] > 0f)
                {
                    beetleFlightTime[i] = Math.Max(0f, beetleFlightTime[i] - (dt * 2f));
                }
            }
        }

        private void ResetBeetles()
        {
            for (int i = 0; i < beetleFlightTime.Length; i++)
            {
                beetleFlightTime[i] = 0f;
                beetleWait[i] = 0f;
                beetleArrived[i] = false;
            }
        }

        private void LeaveSupport()
        {
            SupportKind = DreamWorldSupportKind.None;
            SupportIndex = -1;
        }

        private void StartFalling()
        {
            LeaveSupport();
            SetPhase(DreamWorldPhase.Airborne);
        }

        private void Fail(string message)
        {
            Falls++;
            ClimberIndex = -1;
            LeaveSupport();
            if (EasyMode)
            {
                MessageRaised?.Invoke(message);
                RetryFromCheckpoint();
                return;
            }

            SetPhase(DreamWorldPhase.GameOver);
        }

        private void PlaceOnPlatform(DreamWorldPlatformSpec platform, float offsetFromLeft)
        {
            X = platform.Left + offsetFromLeft;
            Y = platform.Kind == DreamWorldPlatformKind.MudGround
                ? DreamWorldLayout.MudTerrainTopAt(X)
                : platform.Top;
            VelocityX = 0f;
            VelocityY = 0f;
            ClimberIndex = -1;
            lastClimberIndex = -1;
            SupportKind = DreamWorldSupportKind.Platform;
            SupportIndex = Layout.Platforms.IndexOf(platform);
            landingStartX = 0f;
        }

        private void SetPhase(DreamWorldPhase phase)
        {
            if (Phase == phase && PhaseTimer > 0f)
            {
                return;
            }

            Phase = phase;
            PhaseTimer = 0f;
            if (phase == DreamWorldPhase.Airborne)
            {
                airborneStartY = Y;
            }

            if (phase == DreamWorldPhase.GlideGust)
            {
                gustStartX = X;
            }

            if (phase == DreamWorldPhase.GlideLanding)
            {
                landingStartX = 0f;
            }

            PhaseChanged?.Invoke(phase);
            if (phase == DreamWorldPhase.GlideApproach)
            {
                MessageRaised?.Invoke(LeafHint);
            }
        }
    }
}
