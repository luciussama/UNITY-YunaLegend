using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Evaluated local joint Euler angles (degrees) and root offset for Yuna's 15-bone 3D skeleton,
    /// matching the user's exact blue-circle articulation diagram (Assets/Art/City/References/yuna-skeleton-ref.jpg).
    /// </summary>
    public readonly struct CityYunaSkeletonPose
    {
        public float HipsShiftX { get; }
        public float HipsBobY { get; }
        public float HipsYaw { get; }
        public float HipsRoll { get; }
        public float ChestPitch { get; }
        public float ChestYaw { get; }
        public float ChestRoll { get; }
        public float ChestBreathScale { get; }
        public float HeadPitch { get; }
        public float HeadYaw { get; }
        public float HeadRoll { get; }

        public float ShoulderLeftPitch { get; }
        public float ShoulderLeftRoll { get; }
        public float ElbowLeftPitch { get; }
        public float WristLeftPitch { get; }

        public float ShoulderRightPitch { get; }
        public float ShoulderRightRoll { get; }
        public float ElbowRightPitch { get; }
        public float WristRightPitch { get; }

        public float UpperLegLeftPitch { get; }
        public float UpperLegLeftYaw { get; }
        public float UpperLegLeftRoll { get; }
        public float KneeLeftPitch { get; }
        public float AnkleLeftPitch { get; }
        public float AnkleLeftYaw { get; }

        public float UpperLegRightPitch { get; }
        public float UpperLegRightYaw { get; }
        public float UpperLegRightRoll { get; }
        public float KneeRightPitch { get; }
        public float AnkleRightPitch { get; }
        public float AnkleRightYaw { get; }

        public CityYunaSkeletonPose(
            float hipsShiftX, float hipsBobY, float hipsYaw, float hipsRoll,
            float chestPitch, float chestYaw, float chestRoll, float chestBreathScale,
            float headPitch, float headYaw, float headRoll,
            float shoulderLeftPitch, float shoulderLeftRoll, float elbowLeftPitch, float wristLeftPitch,
            float shoulderRightPitch, float shoulderRightRoll, float elbowRightPitch, float wristRightPitch,
            float upperLegLeftPitch, float upperLegLeftYaw, float upperLegLeftRoll,
            float kneeLeftPitch, float ankleLeftPitch, float ankleLeftYaw,
            float upperLegRightPitch, float upperLegRightYaw, float upperLegRightRoll,
            float kneeRightPitch, float ankleRightPitch, float ankleRightYaw)
        {
            HipsShiftX = hipsShiftX;
            HipsBobY = hipsBobY;
            HipsYaw = hipsYaw;
            HipsRoll = hipsRoll;
            ChestPitch = chestPitch;
            ChestYaw = chestYaw;
            ChestRoll = chestRoll;
            ChestBreathScale = chestBreathScale;
            HeadPitch = headPitch;
            HeadYaw = headYaw;
            HeadRoll = headRoll;
            ShoulderLeftPitch = shoulderLeftPitch;
            ShoulderLeftRoll = shoulderLeftRoll;
            ElbowLeftPitch = elbowLeftPitch;
            WristLeftPitch = wristLeftPitch;
            ShoulderRightPitch = shoulderRightPitch;
            ShoulderRightRoll = shoulderRightRoll;
            ElbowRightPitch = elbowRightPitch;
            WristRightPitch = wristRightPitch;
            UpperLegLeftPitch = upperLegLeftPitch;
            UpperLegLeftYaw = upperLegLeftYaw;
            UpperLegLeftRoll = upperLegLeftRoll;
            KneeLeftPitch = kneeLeftPitch;
            AnkleLeftPitch = ankleLeftPitch;
            AnkleLeftYaw = ankleLeftYaw;
            UpperLegRightPitch = upperLegRightPitch;
            UpperLegRightYaw = upperLegRightYaw;
            UpperLegRightRoll = upperLegRightRoll;
            KneeRightPitch = kneeRightPitch;
            AnkleRightPitch = ankleRightPitch;
            AnkleRightYaw = ankleRightYaw;
        }
    }

    /// <summary>
    /// Pure deterministic skeletal kinematics solver for 5-year-old Yuna in 3D omnidirectional movement.
    /// Produces fluid alternating 180-degree leg strides, knee flexion, ankle push-off, counter-swinging
    /// arms/elbows/wrists, hip/chest counter-rotation, gentle breathing idle, and exact footfall plant events.
    /// </summary>
    public sealed class CityYunaSkeletonSolver
    {
        private float _lastPhaseSin;
        private bool _hasLastPhase;

        public bool ConsumeFootstep(float walkCycle, float speedNormalized, out bool isLeftFoot)
        {
            isLeftFoot = true;
            if (speedNormalized < 0.12f)
            {
                _hasLastPhase = false;
                return false;
            }

            float s = (float)Math.Sin(walkCycle);
            if (!_hasLastPhase)
            {
                _lastPhaseSin = s;
                _hasLastPhase = true;
                return false;
            }

            bool stepped = false;
            // Positive-to-negative zero crossing = Left foot strike; negative-to-positive = Right foot strike
            if (_lastPhaseSin >= 0f && s < 0f)
            {
                stepped = true;
                isLeftFoot = true;
            }
            else if (_lastPhaseSin <= 0f && s > 0f)
            {
                stepped = true;
                isLeftFoot = false;
            }

            _lastPhaseSin = s;
            return stepped;
        }

        public static CityYunaSkeletonPose Evaluate(
            float walkCycle,
            float speedNormalized,
            float elapsedSeconds,
            bool isOverwhelmed,
            float turnRateDegreesPerSec)
        {
            return Evaluate(
                walkCycle,
                speedNormalized,
                elapsedSeconds,
                isOverwhelmed,
                turnRateDegreesPerSec,
                0f);
        }

        public static CityYunaSkeletonPose Evaluate(
            float walkCycle,
            float speedNormalized,
            float elapsedSeconds,
            bool isOverwhelmed,
            float turnRateDegreesPerSec,
            float turnHeadingDeltaDegrees,
            float sensoryTension = 0f)
        {
            float stride = Clamp01(speedNormalized);
            float tension = Clamp01(sensoryTension);

            // Natural 5-year-old rhythmic respiratory wave (faster shallow breaths under sensory tension)
            float breathPhase = elapsedSeconds * (2.3f + stride * 0.65f + tension * 1.1f);
            float breathWave = (float)Math.Sin(breathPhase) - 0.16f * (float)Math.Sin(breathPhase * 2f);
            float breath01 = Clamp01(0.5f + 0.45f * breathWave);

            // Unified organic turn intensity (-1 = turning left, +1 = turning right)
            float rateFactor = Clamp(turnRateDegreesPerSec / 160f, -1f, 1f);
            float deltaFactor = Clamp(turnHeadingDeltaDegrees / 65f, -1f, 1f);
            float turnFactor = Clamp(rateFactor * 0.65f + deltaFactor * 0.55f, -1f, 1f);
            float turnAbs = Math.Abs(turnFactor);
            float turnMotion = Math.Max(stride, turnAbs * 0.65f);

            float sinL = (float)Math.Sin(walkCycle);
            float cosL = (float)Math.Cos(walkCycle);
            float sinR = -sinL;
            float cosR = -cosL;

            // Root hips: weight shifts laterally over the stance foot and leans smoothly into turns (never cuts like a tank)
            float hipsShiftX = cosL * 0.018f * stride + turnFactor * 0.026f * (0.4f + 0.6f * stride);
            float hipsBobY = Math.Abs(cosL) * 0.042f * turnMotion + breath01 * 0.011f * (1f - stride * 0.55f);
            float hipsYaw = sinL * 9.5f * turnMotion - turnFactor * 6.5f;
            float turnBank = -turnFactor * 6.5f * (0.35f + 0.65f * stride);
            float hipsRoll = -cosL * 3.8f * stride + turnBank;

            // Chest: rhythmic breathing pitch & ribcage expansion + upper-body follow-through leading hips into lateral turns
            float chestPitch = 5.0f * stride + tension * 4.5f - breathWave * (2.6f + 0.5f * stride);
            float chestYaw = -hipsYaw * 0.72f + turnFactor * 9.5f;
            float chestRoll = cosL * 2.2f * stride - turnFactor * 4.2f * (0.4f + 0.6f * stride);
            float chestBreathScale = 1.0f + breath01 * (0.028f + 0.008f * stride);

            // Head: head leads FIRST into turns (natural anticipation) while staying horizon-level
            // (HeadRoll compensates HipsRoll + ChestRoll so the neck never tilts into a stiff-neck posture).
            float stepNod = -(float)Math.Cos(walkCycle * 2f) * 1.8f * stride;
            float headLeadYaw = Clamp(turnHeadingDeltaDegrees * 0.45f + rateFactor * 5.0f, -24f, 24f);
            float headPitch = isOverwhelmed
                ? 12f
                : (-chestPitch * 0.35f + tension * 7.5f + stepNod + breathWave * 1.0f);
            float headYaw = isOverwhelmed
                ? (float)Math.Sin(elapsedSeconds * 14f) * 9f
                : (-(hipsYaw + chestYaw) + headLeadYaw);
            float headRoll = isOverwhelmed
                ? (float)Math.Sin(elapsedSeconds * 10f) * 3f
                : -(hipsRoll + chestRoll);

            // Symmetric 180-degree alternating 5-year-old walk stride + organic lateral step-out & foot pivoting during turns
            float swingLiftL = Math.Max(0f, -cosL);
            float upperLegL = (sinL * 34f - swingLiftL * 11f) * turnMotion;
            float upperLegLYaw = turnFactor * (13f * swingLiftL + 4f) * turnMotion;
            float upperLegLRoll = -cosL * 1.8f * stride
                - Math.Max(0f, -turnFactor) * 8.5f * (0.35f + 0.65f * swingLiftL)
                + Math.Max(0f, turnFactor) * 3.5f * swingLiftL;
            float kneeL = (swingLiftL * 54f + Math.Max(0f, -sinL) * 5f) * turnMotion;
            float ankleL = (Math.Max(0f, sinL) * 10f - Math.Max(0f, -sinL) * 9f - swingLiftL * 11f) * turnMotion;
            float ankleLYaw = turnFactor * 9.5f * swingLiftL * turnMotion;

            float swingLiftR = Math.Max(0f, -cosR);
            float upperLegR = (sinR * 34f - swingLiftR * 11f) * turnMotion;
            float upperLegRYaw = turnFactor * (13f * swingLiftR + 4f) * turnMotion;
            float upperLegRRoll = -cosL * 1.8f * stride
                + Math.Max(0f, turnFactor) * 8.5f * (0.35f + 0.65f * swingLiftR)
                - Math.Max(0f, -turnFactor) * 3.5f * swingLiftR;
            float kneeR = (swingLiftR * 54f + Math.Max(0f, -sinR) * 5f) * turnMotion;
            float ankleR = (Math.Max(0f, sinR) * 10f - Math.Max(0f, -sinR) * 9f - swingLiftR * 11f) * turnMotion;
            float ankleRYaw = turnFactor * 9.5f * swingLiftR * turnMotion;

            // True 180-degree counter-swinging arms with subtle shoulder breathing rise and natural turn counterbalance
            float shoulderLPitch, shoulderLRoll, elbowLPitch, wristLPitch;
            float shoulderRPitch, shoulderRRoll, elbowRPitch, wristRPitch;

            if (isOverwhelmed)
            {
                // Hands gently raised toward ears during sensory overload pause
                shoulderLPitch = -68f;
                shoulderLRoll = -22f;
                elbowLPitch = -62f;
                wristLPitch = -12f;

                shoulderRPitch = -68f;
                shoulderRRoll = 22f;
                elbowRPitch = -62f;
                wristRPitch = -12f;
            }
            else
            {
                float breathShoulderRoll = breathWave * 1.6f;
                float tensionGuardPitch = -tension * 8.0f;
                float tensionGuardRoll = tension * 5.5f;
                shoulderLPitch = sinR * 26f * turnMotion + breathWave * 1.3f + turnFactor * 5f + tensionGuardPitch;
                shoulderLRoll = 5f + turnMotion * 3.5f + breathShoulderRoll - tensionGuardRoll;
                elbowLPitch = -(8f + Math.Max(0f, -sinR) * 16f * turnMotion + tension * 10f);
                wristLPitch = -cosR * 8f * turnMotion;

                shoulderRPitch = sinL * 26f * turnMotion + breathWave * 1.3f - turnFactor * 5f + tensionGuardPitch;
                shoulderRRoll = -(5f + turnMotion * 3.5f + breathShoulderRoll - tensionGuardRoll);
                elbowRPitch = -(8f + Math.Max(0f, -sinL) * 16f * turnMotion + tension * 10f);
                wristRPitch = -cosL * 8f * turnMotion;
            }

            return new CityYunaSkeletonPose(
                hipsShiftX, hipsBobY, hipsYaw, hipsRoll,
                chestPitch, chestYaw, chestRoll, chestBreathScale,
                headPitch, headYaw, headRoll,
                shoulderLPitch, shoulderLRoll, elbowLPitch, wristLPitch,
                shoulderRPitch, shoulderRRoll, elbowRPitch, wristRPitch,
                upperLegL, upperLegLYaw, upperLegLRoll, kneeL, ankleL, ankleLYaw,
                upperLegR, upperLegRYaw, upperLegRRoll, kneeR, ankleR, ankleRYaw);
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        private static float Clamp01(float v) => Clamp(v, 0f, 1f);
    }
}
