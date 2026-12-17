using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Organic skipping gait ("andando pulando") and joyful admiration motion for Yuna.
    /// Decouples visual bounce and speed modulation from robotic NavMeshAgent linear velocity.
    /// </summary>
    public readonly struct GirlSkipPose
    {
        public float VerticalHopOffset { get; }
        public float SpeedMultiplier { get; }
        public float StridePhase { get; }
        public float JoyfulArmSwing { get; }
        public float AdmireSwayDegrees { get; }

        public GirlSkipPose(
            float verticalHopOffset,
            float speedMultiplier,
            float stridePhase,
            float joyfulArmSwing,
            float admireSwayDegrees)
        {
            VerticalHopOffset = verticalHopOffset;
            SpeedMultiplier = speedMultiplier;
            StridePhase = stridePhase;
            JoyfulArmSwing = joyfulArmSwing;
            AdmireSwayDegrees = admireSwayDegrees;
        }
    }

    public static class GirlSkipLocomotion
    {
        public static GirlSkipPose Evaluate(
            float skipCycle,
            float normalizedSpeed,
            GirlHerdingState state,
            bool isAdmiring,
            float elapsedSeconds)
        {
            float speed = Clamp01(normalizedSpeed);

            if (isAdmiring && state == GirlHerdingState.Distracted)
            {
                // Joyful stationary admiration: gentle knee bounce and swaying arms while smelling flowers.
                float sway = (float)Math.Sin(elapsedSeconds * 3.8f) * 14f;
                float bounce = Math.Abs((float)Math.Sin(elapsedSeconds * 4.2f)) * 0.045f;
                return new GirlSkipPose(
                    verticalHopOffset: bounce,
                    speedMultiplier: 0f,
                    stridePhase: skipCycle,
                    joyfulArmSwing: (float)Math.Sin(elapsedSeconds * 5.2f) * 0.55f,
                    admireSwayDegrees: sway);
            }

            if (speed < 0.05f)
            {
                return new GirlSkipPose(0f, 1f, skipCycle, 0f, 0f);
            }

            // Asymmetric skipping cadence: buoyant hop arc on each step (higher and lighter when following Nanda!).
            float hopWave = Math.Abs((float)Math.Sin(skipCycle));
            float hopArc = (float)Math.Pow(hopWave, 0.78f);
            float hopAmplitude = state == GirlHerdingState.FollowingFairy ? 0.24f : 0.14f;
            float verticalHop = hopArc * hopAmplitude * speed;

            // Modulate NavMesh movement speed so each hop surges slightly forward and softens on landing.
            float speedMultiplier = 0.78f + 0.42f * hopArc;
            float armSwing = (float)Math.Sin(skipCycle * 2f) * (state == GirlHerdingState.FollowingFairy ? 1.0f : 0.72f) * speed;

            return new GirlSkipPose(
                verticalHopOffset: verticalHop,
                speedMultiplier: speedMultiplier,
                stridePhase: skipCycle,
                joyfulArmSwing: armSwing,
                admireSwayDegrees: 0f);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
