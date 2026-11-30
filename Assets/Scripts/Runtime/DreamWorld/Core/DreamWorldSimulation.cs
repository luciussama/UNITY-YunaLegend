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
        public const string GlideHint = "O vento levou Yuna na folha! Use W/S ou ▲/▼ para desviar dos espinhos.";

        private readonly float[] beetleFlightTime;
        private readonly float[] beetleWait;
        private readonly bool[] beetleArrived;
        private float regrabCooldown;
        private float glideTimer;
        private int lastClimberIndex = -1;

        public DreamWorldSimulation(bool easyMode = false, bool skipOpening = false)
        {
            EasyMode = easyMode;
            Layout = DreamWorldLayout.Build(easyMode);
            Opening = new DreamWorldOpeningTimeline();
            beetleFlightTime = new float[Layout.Beetles.Count];
            beetleWait = new float[Layout.Beetles.Count];
            beetleArrived = new bool[Layout.Beetles.Count];
            CheckpointIndex = -1;
            PlaceOnPlatform(Layout.Platforms[0], 140f);
            Phase = DreamWorldPhase.Opening;
            if (skipOpening)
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
        public int Facing { get; private set; } = 1;
        public int CheckpointIndex { get; private set; }
        public int ClimberIndex { get; private set; } = -1;
        public DreamWorldSupportKind SupportKind { get; private set; }
        public int SupportIndex { get; private set; } = -1;
        public int Falls { get; private set; }
        public float GlidePitch { get; private set; }
        public bool IsWalking { get; private set; }

        public DreamWorldClimberSpec CurrentClimber => ClimberIndex >= 0 ? Layout.Climbers[ClimberIndex] : null;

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

        public DreamWorldPoint BeetlePosition(int index) => Layout.Beetles[index].PositionAt(BeetleProgress(index));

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
                    StepGlideApproach(dt);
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
                case DreamWorldPhase.GameOver:
                    if (input.JumpPressed && PhaseTimer > 0.5f)
                    {
                        RetryFromCheckpoint();
                    }

                    break;
            }
        }

        public void RetryFromCheckpoint()
        {
            DreamWorldPlatformSpec checkpoint = CheckpointIndex >= 0
                ? Layout.FindCheckpoint(CheckpointIndex)
                : Layout.Platforms[0];
            ResetBeetles();
            PlaceOnPlatform(checkpoint, Math.Min(80f, checkpoint.Width * 0.3f));
            SetPhase(DreamWorldPhase.Grounded);
            if (checkpoint.Kind == DreamWorldPlatformKind.TakeoffBranch)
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
            float supportTop;
            float left;
            float right;
            if (!TryGetSupportSurface(out supportTop, out left, out right))
            {
                StartFalling();
                return;
            }

            float move = DreamWorldMath.Clamp(input.Move, -1f, 1f);
            if (Math.Abs(move) > 0.05f)
            {
                Facing = move > 0f ? 1 : -1;
                IsWalking = true;
            }

            VelocityX = move * DreamWorldConfig.WalkSpeed;
            X += VelocityX * dt;
            Y = supportTop;
            VelocityY = 0f;

            if (input.JumpPressed)
            {
                LeaveSupport();
                VelocityY = -DreamWorldConfig.GroundJumpImpulse;
                SetPhase(DreamWorldPhase.Airborne);
                return;
            }

            if (X < left - DreamWorldConfig.YunaHalfWidth || X > right + DreamWorldConfig.YunaHalfWidth)
            {
                StartFalling();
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

            float previousY = Y;
            VelocityY += DreamWorldConfig.Gravity * dt;
            X += VelocityX * dt;
            Y += VelocityY * dt;

            if (VelocityY >= 0f && TryLand(previousY))
            {
                return;
            }

            if (regrabCooldown <= 0f && TryGrab())
            {
                return;
            }

            if (Y > DreamWorldConfig.FallLimit)
            {
                Fail(RescueMessage);
            }
        }

        private void StepClimbing(DreamWorldInput input, float dt)
        {
            DreamWorldClimberSpec climber = CurrentClimber;
            float vertical = DreamWorldMath.Clamp(input.Vertical, -1f, 1f);
            float minY = climber.Top + DreamWorldConfig.YunaBodyHeight;
            Y = DreamWorldMath.Clamp(Y - (vertical * DreamWorldConfig.ClimbSpeed * dt), minY, climber.Bottom);
            X = climber.XAt(Y, Time);
            VelocityX = climber.SwayVelocityAt(Y, Time);
            VelocityY = 0f;

            if (climber.Kind == DreamWorldClimberKind.Web && IsTouchingSpider())
            {
                Fail(RescueMessage);
                return;
            }

            if (!input.JumpPressed)
            {
                return;
            }

            int direction = input.Move < -0.05f ? -1 : 1;
            Facing = direction;
            VelocityX = (direction * DreamWorldConfig.ClimbJumpLateral) + (DreamWorldConfig.ClimbSwayInheritance * climber.SwayVelocityAt(Y, Time));
            VelocityY = -DreamWorldConfig.ClimbJumpVertical;
            lastClimberIndex = ClimberIndex;
            ClimberIndex = -1;
            regrabCooldown = DreamWorldConfig.RegrabCooldown;
            SetPhase(DreamWorldPhase.Airborne);
        }

        private void StepGlideApproach(float dt)
        {
            IsWalking = true;
            Facing = 1;
            X = DreamWorldMath.MoveTowards(X, DreamWorldConfig.GlideApproachTipX, DreamWorldConfig.WalkSpeed * dt);
            Y = Layout.FindCheckpoint(5).Top;
            if (X >= DreamWorldConfig.GlideApproachTipX)
            {
                SetPhase(DreamWorldPhase.GlideGust);
                MessageRaised?.Invoke(GlideHint);
            }
        }

        private void StepGlideGust()
        {
            float t = DreamWorldMath.Clamp01(PhaseTimer / DreamWorldConfig.GlideGustDuration);
            float baseY = Layout.FindCheckpoint(5).Top;
            X = DreamWorldConfig.GlideApproachTipX + (DreamWorldConfig.GlideGustAdvance * t);
            Y = baseY - (DreamWorldConfig.GlideGustRise * t);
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
            if (PhaseTimer >= DreamWorldConfig.GlideFallingDuration)
            {
                RetryFromCheckpoint();
            }
        }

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
            DreamWorldPlatformSpec finish = Layout.Platforms[Layout.Platforms.Count - 1];
            X = DreamWorldMath.Lerp(landingStartX, DreamWorldConfig.GlideFinishX, t);
            Y = DreamWorldMath.Lerp(landingStartY, finish.Top, t * t);
            if (t >= 1f)
            {
                SetPhase(DreamWorldPhase.Finished);
            }
        }

        public float GliderCenterY => Y - (DreamWorldConfig.YunaBodyHeight * 0.5f);

        private bool HitsThorn()
        {
            foreach (DreamWorldThornPairSpec thorn in Layout.Thorns)
            {
                if (Math.Abs(X - thorn.X) > DreamWorldConfig.ThornHalfThickness)
                {
                    continue;
                }

                float halfGap = thorn.Gap * 0.5f;
                float center = GliderCenterY;
                float half = DreamWorldConfig.GliderHalfHeight;
                return center - half < thorn.CenterY - halfGap || center + half > thorn.CenterY + halfGap;
            }

            return false;
        }

        private bool IsTouchingSpider()
        {
            foreach (DreamWorldSpiderSpec spider in Layout.Spiders)
            {
                if (spider.ClimberIndex != ClimberIndex)
                {
                    continue;
                }

                float mid = Y - (DreamWorldConfig.YunaBodyHeight * 0.5f);
                return Math.Abs(spider.YAt(Time) - mid) < DreamWorldConfig.SpiderHitHalfHeight + (DreamWorldConfig.YunaBodyHeight * 0.5f);
            }

            return false;
        }

        private bool TryLand(float previousY)
        {
            float extra = EasyMode ? DreamWorldConfig.EasyLandingExtraWidth * 0.5f : 0f;
            for (int i = 0; i < Layout.Platforms.Count; i++)
            {
                DreamWorldPlatformSpec platform = Layout.Platforms[i];
                if (Crosses(previousY, platform.Top, 0f) && Within(X, platform.Left - extra, platform.Right + extra))
                {
                    LandOn(DreamWorldSupportKind.Platform, i, platform.Top);
                    return true;
                }
            }

            for (int i = 0; i < Layout.Beetles.Count; i++)
            {
                DreamWorldPoint pos = BeetlePosition(i);
                float half = (DreamWorldConfig.BeetleWidth * 0.5f) + extra;
                if (Crosses(previousY, pos.Y, 12f) && Within(X, pos.X - half, pos.X + half))
                {
                    LandOn(DreamWorldSupportKind.Beetle, i, pos.Y);
                    return true;
                }
            }

            for (int i = 0; i < Layout.Bees.Count; i++)
            {
                DreamWorldBeeSpec bee = Layout.Bees[i];
                float top = bee.TopAt(Time);
                float half = (DreamWorldConfig.BeeWidth * 0.5f) + extra;
                if (Crosses(previousY, top, 20f) && Within(X, bee.X - half, bee.X + half))
                {
                    LandOn(DreamWorldSupportKind.Bee, i, top);
                    return true;
                }
            }

            return false;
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

            if (platform.Kind == DreamWorldPlatformKind.TakeoffBranch)
            {
                SetPhase(DreamWorldPhase.GlideApproach);
            }
        }

        private bool TryGrab()
        {
            float capture = DreamWorldConfig.ClimberCaptureHalfWidth + (EasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
            for (int i = 0; i < Layout.Climbers.Count; i++)
            {
                if (i == lastClimberIndex)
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

                ClimberIndex = i;
                Y = Math.Max(Y, minY);
                SupportKind = DreamWorldSupportKind.None;
                SupportIndex = -1;
                SetPhase(DreamWorldPhase.Climbing);
                return true;
            }

            return false;
        }

        private bool TryGetSupportSurface(out float top, out float left, out float right)
        {
            top = 0f;
            left = 0f;
            right = 0f;
            switch (SupportKind)
            {
                case DreamWorldSupportKind.Platform:
                {
                    DreamWorldPlatformSpec platform = Layout.Platforms[SupportIndex];
                    top = platform.Top;
                    left = platform.Left;
                    right = platform.Right;
                    return true;
                }

                case DreamWorldSupportKind.Beetle:
                {
                    DreamWorldPoint previous = BeetlePositionCache;
                    DreamWorldPoint pos = BeetlePosition(SupportIndex);
                    X += pos.X - previous.X;
                    BeetlePositionCache = pos;
                    float half = DreamWorldConfig.BeetleWidth * 0.5f;
                    top = pos.Y;
                    left = pos.X - half;
                    right = pos.X + half;
                    return true;
                }

                case DreamWorldSupportKind.Bee:
                {
                    DreamWorldBeeSpec bee = Layout.Bees[SupportIndex];
                    float half = DreamWorldConfig.BeeWidth * 0.5f;
                    top = bee.TopAt(Time);
                    left = bee.X - half;
                    right = bee.X + half;
                    return true;
                }

                default:
                    return false;
            }
        }

        private DreamWorldPoint BeetlePositionCache { get; set; }

        private void UpdateBeetles(float dt)
        {
            for (int i = 0; i < Layout.Beetles.Count; i++)
            {
                bool riding = (Phase == DreamWorldPhase.Grounded) && SupportKind == DreamWorldSupportKind.Beetle && SupportIndex == i;
                if (riding)
                {
                    if (beetleWait[i] < DreamWorldConfig.BeetleTakeoffDelay)
                    {
                        beetleWait[i] += dt;
                        BeetlePositionCache = BeetlePosition(i);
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
            Y = platform.Top;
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
            if (phase == DreamWorldPhase.GlideLanding)
            {
                landingStartX = 0f;
            }

            PhaseChanged?.Invoke(phase);
        }
    }
}
