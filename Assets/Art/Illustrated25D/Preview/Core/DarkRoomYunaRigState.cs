using System;

namespace YunaLegend.Illustrated25D
{
    /// <summary>
    /// Pure kinematic snapshot passed from Stage 1's 3D player controller to the 2D skeletal rig evaluator.
    /// </summary>
    public readonly struct DarkRoomYunaRigInput
    {
        public bool IsGrounded { get; }
        public bool AutoRunActive { get; }
        public bool ShowIdle { get; }
        public bool IsDead { get; }
        public bool IsStumbling { get; }
        public float StumbleDelayRemaining { get; }
        public float StumblePoseAmount { get; }
        public bool IsCinematicFalling { get; }
        public float VelocityX { get; }
        public float VelocityY { get; }
        public float RunDirection { get; }
        public float GaitPhase { get; }

        public DarkRoomYunaRigInput(
            bool isGrounded,
            bool autoRunActive,
            bool showIdle,
            bool isDead,
            bool isStumbling,
            float stumbleDelayRemaining,
            float stumblePoseAmount,
            bool isCinematicFalling,
            float velocityX,
            float velocityY,
            float runDirection,
            float gaitPhase)
        {
            IsGrounded = isGrounded;
            AutoRunActive = autoRunActive;
            ShowIdle = showIdle;
            IsDead = isDead;
            IsStumbling = isStumbling;
            StumbleDelayRemaining = stumbleDelayRemaining;
            StumblePoseAmount = stumblePoseAmount;
            IsCinematicFalling = isCinematicFalling;
            VelocityX = velocityX;
            VelocityY = velocityY;
            RunDirection = runDirection;
            GaitPhase = gaitPhase;
        }
    }

    /// <summary>
    /// Pure command produced by <see cref="DarkRoomYunaRigState"/> for the Runtime 2D skeletal rig view.
    /// </summary>
    public readonly struct DarkRoomYunaRigCommand
    {
        public DarkRoomYunaMotionKind Motion { get; }
        public DarkRoomYunaExpressionKind Expression { get; }
        public bool FreezePose { get; }
        public bool OnGround { get; }
        public int Facing { get; }
        public float HorizontalSpeedPx { get; }
        public float VerticalVelocityPx { get; }
        public float StridePhase { get; }
        public float ExtraTiltDeg { get; }
        public float ExtraBounceY { get; }

        public DarkRoomYunaRigCommand(
            DarkRoomYunaMotionKind motion,
            DarkRoomYunaExpressionKind expression,
            bool freezePose,
            bool onGround,
            int facing,
            float horizontalSpeedPx,
            float verticalVelocityPx,
            float stridePhase,
            float extraTiltDeg,
            float extraBounceY)
        {
            Motion = motion;
            Expression = expression;
            FreezePose = freezePose;
            OnGround = onGround;
            Facing = facing;
            HorizontalSpeedPx = horizontalSpeedPx;
            VerticalVelocityPx = verticalVelocityPx;
            StridePhase = stridePhase;
            ExtraTiltDeg = extraTiltDeg;
            ExtraBounceY = extraBounceY;
        }
    }

    /// <summary>
    /// Pure deterministic state evaluator bridging Stage 1 (Dark Room) 3D controller kinematics
    /// to the unified 16-joint 2D skeletal rig parameters (Picnic/Garden standard).
    /// </summary>
    public static class DarkRoomYunaRigState
    {
        /// <summary>
        /// World-to-pixel speed scale matching Stage 1's 5.2 u/s run to Picnic's ~210 px/s cadence.
        /// </summary>
        public const float HorizontalWorldToPx = 40.3846f;

        /// <summary>
        /// World-to-pixel vertical scale mapping Stage 1's ~10.7 u/s takeoff to Picnic's -430 px/s rise.
        /// Note: Picnic's evaluator uses screen-space Y-down (negative vy = rising, positive vy = falling).
        /// </summary>
        public const float VerticalWorldToPx = 42f;

        /// <summary>
        /// Canonical vertical height multiplier so the 0.98u base rig matches Stage 1's ~1.25u illustrated Yuna.
        /// </summary>
        public const float DarkRoomRigWorldScale = 1.28f;

        /// <summary>
        /// Horizontal world distance (in Unity units) covered by one complete 2-step stride cycle
        /// so leg alternation stays locked to actual ground displacement with zero sliding.
        /// </summary>
        public const float StrideWorldUnitsPerCycle = 1.85f;

        /// <summary>
        /// Computes the upward head pitch (in degrees) needed during running so Yuna looks directly
        /// toward the next platform ahead rather than down at the floor.
        /// </summary>
        public static float ComputeLookAtPlatformHeadTiltDeg(float forwardDistance, float verticalDelta)
        {
            if (forwardDistance <= 0.15f)
            {
                return 2f;
            }

            double angleDeg = Math.Atan2(verticalDelta, forwardDistance) * (180.0 / Math.PI);
            return Clamp((float)angleDeg * 0.72f + 2f, 0f, 22f);
        }

        public static DarkRoomYunaMotionKind ClassifyMotion(DarkRoomYunaRigInput input)
        {
            if (input.IsDead)
            {
                return DarkRoomYunaMotionKind.Dead;
            }

            if (input.IsStumbling && input.StumbleDelayRemaining <= 0f)
            {
                return DarkRoomYunaMotionKind.Stumble;
            }

            bool activeMotion = input.AutoRunActive && Math.Abs(input.VelocityX) > 0.05f;
            if (!input.IsGrounded && (activeMotion || input.IsCinematicFalling || Math.Abs(input.VelocityY) > 0.25f))
            {
                if (input.VelocityY > 2.2f)
                {
                    return DarkRoomYunaMotionKind.JumpRise;
                }

                if (input.VelocityY >= -2.2f)
                {
                    return DarkRoomYunaMotionKind.JumpApex;
                }

                return DarkRoomYunaMotionKind.Fall;
            }

            if (input.ShowIdle || !activeMotion)
            {
                return DarkRoomYunaMotionKind.Idle;
            }

            return DarkRoomYunaMotionKind.Run;
        }

        public static DarkRoomYunaExpressionKind ResolveExpression(DarkRoomYunaMotionKind motion)
        {
            switch (motion)
            {
                case DarkRoomYunaMotionKind.Dead:
                    return DarkRoomYunaExpressionKind.Panic;
                case DarkRoomYunaMotionKind.Stumble:
                    return DarkRoomYunaExpressionKind.Scared;
                default:
                    return DarkRoomYunaExpressionKind.Neutral;
            }
        }

        public static int ResolveFacing(float runDirection)
        {
            return runDirection < 0f ? -1 : 1;
        }

        public static DarkRoomYunaRigCommand Evaluate(DarkRoomYunaRigInput input)
        {
            DarkRoomYunaMotionKind motion = ClassifyMotion(input);
            DarkRoomYunaExpressionKind expression = ResolveExpression(motion);
            bool freezePose = !input.IsDead && input.IsStumbling && input.StumbleDelayRemaining > 0f;
            int facing = ResolveFacing(input.RunDirection);

            float speedPx = Math.Abs(input.VelocityX) * HorizontalWorldToPx;
            if (motion == DarkRoomYunaMotionKind.Run && speedPx < 120f)
            {
                speedPx = 210f;
            }

            // PicnicYunaRigState uses Y-down (negative vy = rising, positive vy = falling).
            float vyPx = -input.VelocityY * VerticalWorldToPx;
            float phase = PositiveMod(input.GaitPhase, 1f);

            float extraTiltDeg = 0f;
            float extraBounceY = 0f;
            if (motion == DarkRoomYunaMotionKind.Stumble)
            {
                float amount = Clamp(input.StumblePoseAmount, 0f, 1f);
                extraTiltDeg = -8f * amount * facing;
                extraBounceY = -0.035f * amount;
            }

            return new DarkRoomYunaRigCommand(
                motion,
                expression,
                freezePose,
                onGround: input.IsGrounded && motion != DarkRoomYunaMotionKind.JumpRise
                    && motion != DarkRoomYunaMotionKind.JumpApex
                    && motion != DarkRoomYunaMotionKind.Fall,
                facing: facing,
                horizontalSpeedPx: speedPx,
                verticalVelocityPx: vyPx,
                stridePhase: phase,
                extraTiltDeg: extraTiltDeg,
                extraBounceY: extraBounceY);
        }

        private static float PositiveMod(float value, float period)
        {
            float m = value % period;
            return m < 0f ? m + period : m;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }
    }
}
