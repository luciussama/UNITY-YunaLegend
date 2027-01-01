using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Pure Foot IK gating policy: enables Humanoid Foot IK during grounded contact phases
    /// and smoothly disables it during aerial flight or single-leg kicks/flourishes so legs
    /// in the air move freely without being pinned to the floor.
    /// </summary>
    public static class TheatreDanceFootIkPolicy
    {
        public const float ContactFullFlightMeters = 0.004f;
        public const float AirborneZeroFlightMeters = 0.045f;
        public const float FootSwingFullMeters = 0.03f;
        public const float FootSwingZeroMeters = 0.12f;

        public static float EvaluateFlightWeight(float clipFlightMeters, bool isClumsy, bool isMixamoDance)
        {
            if (isClumsy || !isMixamoDance)
            {
                return 0f;
            }

            if (clipFlightMeters <= ContactFullFlightMeters)
            {
                return 1f;
            }

            if (clipFlightMeters >= AirborneZeroFlightMeters)
            {
                return 0f;
            }

            float t = (clipFlightMeters - ContactFullFlightMeters)
                / (AirborneZeroFlightMeters - ContactFullFlightMeters);
            return 1f - t;
        }

        public static float EvaluateFootWeight(
            float clipFlightMeters,
            float footLiftAboveLowestMeters,
            bool isClumsy,
            bool isMixamoDance)
        {
            float baseWeight = EvaluateFlightWeight(clipFlightMeters, isClumsy, isMixamoDance);
            if (baseWeight <= 0f)
            {
                return 0f;
            }

            if (footLiftAboveLowestMeters <= FootSwingFullMeters)
            {
                return baseWeight;
            }

            if (footLiftAboveLowestMeters >= FootSwingZeroMeters)
            {
                return 0f;
            }

            float swingT = (footLiftAboveLowestMeters - FootSwingFullMeters)
                / (FootSwingZeroMeters - FootSwingFullMeters);
            return baseWeight * (1f - swingT);
        }
    }
}
