using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Evaluated local joint Euler angles (degrees) and root offset for Yuna's 15-bone 3D skeleton,
    /// matching the user's exact blue-circle articulation diagram (Assets/Art/City/References/yuna-skeleton-ref.jpg).
    /// </summary>
    public readonly struct CityYunaSkeletonPose
    {
        public float HipsBobY { get; }
        public float HipsYaw { get; }
        public float HipsRoll { get; }
        public float ChestPitch { get; }
        public float ChestYaw { get; }
        public float HeadPitch { get; }
        public float HeadYaw { get; }

        public float ShoulderLeftPitch { get; }
        public float ShoulderLeftRoll { get; }
        public float ElbowLeftPitch { get; }
        public float WristLeftPitch { get; }

        public float ShoulderRightPitch { get; }
        public float ShoulderRightRoll { get; }
        public float ElbowRightPitch { get; }
        public float WristRightPitch { get; }

        public float UpperLegLeftPitch { get; }
        public float KneeLeftPitch { get; }
        public float AnkleLeftPitch { get; }

        public float UpperLegRightPitch { get; }
        public float KneeRightPitch { get; }
        public float AnkleRightPitch { get; }

        public CityYunaSkeletonPose(
            float hipsBobY, float hipsYaw, float hipsRoll,
            float chestPitch, float chestYaw,
            float headPitch, float headYaw,
            float shoulderLeftPitch, float shoulderLeftRoll, float elbowLeftPitch, float wristLeftPitch,
            float shoulderRightPitch, float shoulderRightRoll, float elbowRightPitch, float wristRightPitch,
            float upperLegLeftPitch, float kneeLeftPitch, float ankleLeftPitch,
            float upperLegRightPitch, float kneeRightPitch, float ankleRightPitch)
        {
            HipsBobY = hipsBobY;
            HipsYaw = hipsYaw;
            HipsRoll = hipsRoll;
            ChestPitch = chestPitch;
            ChestYaw = chestYaw;
            HeadPitch = headPitch;
            HeadYaw = headYaw;
            ShoulderLeftPitch = shoulderLeftPitch;
            ShoulderLeftRoll = shoulderLeftRoll;
            ElbowLeftPitch = elbowLeftPitch;
            WristLeftPitch = wristLeftPitch;
            ShoulderRightPitch = shoulderRightPitch;
            ShoulderRightRoll = shoulderRightRoll;
            ElbowRightPitch = elbowRightPitch;
            WristRightPitch = wristRightPitch;
            UpperLegLeftPitch = upperLegLeftPitch;
            KneeLeftPitch = kneeLeftPitch;
            AnkleLeftPitch = ankleLeftPitch;
            UpperLegRightPitch = upperLegRightPitch;
            KneeRightPitch = kneeRightPitch;
            AnkleRightPitch = ankleRightPitch;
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
            float stride = Clamp01(speedNormalized);
            float breath = (float)Math.Sin(elapsedSeconds * 2.4f);

            float sinL = (float)Math.Sin(walkCycle);
            float cosL = (float)Math.Cos(walkCycle);
            float sinR = -sinL;
            float cosR = -cosL;

            // Root hips bounce (peaks at mid-stance cosL=±1, never dips negative so shoes never clip ground) + pelvic twist & turn bank
            float hipsBobY = Math.Abs(cosL) * 0.042f * stride + (breath * 0.5f + 0.5f) * 0.010f * (1f - stride * 0.6f);
            float hipsYaw = sinL * 9.5f * stride;
            float turnBank = Clamp(-turnRateDegreesPerSec * 0.045f, -7f, 7f) * stride;
            float hipsRoll = -cosL * 3.8f * stride + turnBank;

            // Chest counter-rotates smoothly against hips + slight forward lean while walking
            float chestPitch = 5.0f * stride + breath * 1.2f;
            float chestYaw = -hipsYaw * 0.72f;

            // Head stays gently stabilized looking forward (or shakes slightly when overwhelmed)
            float headPitch = isOverwhelmed ? 12f : (-chestPitch * 0.45f + breath * 0.9f);
            float headYaw = isOverwhelmed
                ? (float)Math.Sin(elapsedSeconds * 14f) * 9f
                : (-chestYaw * 0.35f + Clamp(turnRateDegreesPerSec * 0.06f, -12f, 12f));

            // Strictly symmetric 180-degree alternating legs with high passing-phase knee lift & ground-safe ankle pitch:
            // - Negative X pitch swings thigh forward (+Z); positive X pitch swings thigh backward (-Z).
            // - During passing phase (-cos > 0), thigh lifts slightly forward (-14 deg) + knee bends +66 deg so shoe clearly clears ground.
            // - Heel-strike dorsiflexes (-10 deg) and toe-off gently plantarflexes (+12 deg) so shoe tips never dip below Y=0.
            float swingLiftL = Math.Max(0f, -cosL);
            float upperLegL = (sinL * 40f - swingLiftL * 14f) * stride;
            float kneeL = (swingLiftL * 66f + Math.Max(0f, -sinL) * 6f) * stride;
            float ankleL = (Math.Max(0f, sinL) * 12f - Math.Max(0f, -sinL) * 10f - swingLiftL * 14f) * stride;

            float swingLiftR = Math.Max(0f, -cosR);
            float upperLegR = (sinR * 40f - swingLiftR * 14f) * stride;
            float kneeR = (swingLiftR * 66f + Math.Max(0f, -sinR) * 6f) * stride;
            float ankleR = (Math.Max(0f, sinR) * 12f - Math.Max(0f, -sinR) * 10f - swingLiftR * 14f) * stride;

            // True 180-degree counter-swinging arms (opposite to legs!) with childlike elbow bend & wrist follow-through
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
                shoulderLPitch = sinR * 36f * stride + breath * 1.2f;
                shoulderLRoll = 5f + stride * 4f;
                elbowLPitch = -(10f + (Math.Max(0f, -sinR) * 28f + 4f) * stride);
                wristLPitch = -cosR * 12f * stride;

                shoulderRPitch = sinL * 36f * stride + breath * 1.2f;
                shoulderRRoll = -(5f + stride * 4f);
                elbowRPitch = -(10f + (Math.Max(0f, -sinL) * 28f + 4f) * stride);
                wristRPitch = -cosL * 12f * stride;
            }

            return new CityYunaSkeletonPose(
                hipsBobY, hipsYaw, hipsRoll,
                chestPitch, chestYaw,
                headPitch, headYaw,
                shoulderLPitch, shoulderLRoll, elbowLPitch, wristLPitch,
                shoulderRPitch, shoulderRRoll, elbowRPitch, wristRPitch,
                upperLegL, kneeL, ankleL,
                upperLegR, kneeR, ankleR);
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        private static float Clamp01(float v) => Clamp(v, 0f, 1f);
    }
}
