using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Gentle, human-paced additive expression & individuality delta (in degrees) applied on top
    /// of the Humanoid dance clips. Runs at half-time (0.5 Hz / 0.25 Hz) so dancers feel alive,
    /// musical, and distinct without ever looking frantic or jittery.
    /// </summary>
    public readonly struct TheatreDanceExpressionDelta
    {
        public float HeadPitchDeg { get; }
        public float HeadRollDeg { get; }
        public float HeadYawDeg { get; }
        public float NeckPitchDeg { get; }
        public float NeckRollDeg { get; }
        public float ChestPitchDeg { get; }
        public float ChestRollDeg { get; }
        public float LeftShoulderRollDeg { get; }
        public float RightShoulderRollDeg { get; }

        public TheatreDanceExpressionDelta(
            float headPitchDeg,
            float headRollDeg,
            float headYawDeg,
            float neckPitchDeg,
            float neckRollDeg,
            float chestPitchDeg,
            float chestRollDeg,
            float leftShoulderRollDeg,
            float rightShoulderRollDeg)
        {
            HeadPitchDeg = headPitchDeg;
            HeadRollDeg = headRollDeg;
            HeadYawDeg = headYawDeg;
            NeckPitchDeg = neckPitchDeg;
            NeckRollDeg = neckRollDeg;
            ChestPitchDeg = chestPitchDeg;
            ChestRollDeg = chestRollDeg;
            LeftShoulderRollDeg = leftShoulderRollDeg;
            RightShoulderRollDeg = rightShoulderRollDeg;
        }
    }

    /// <summary>
    /// Pure individuality and half-time expressive motion policy (Character Designer + Technical Artist).
    /// Compensates for the approved 22-bone rig having no facial blendshapes with calm, human-paced
    /// Head/Neck/Chest/Shoulder acting and subtle per-dancer personality.
    /// </summary>
    public static class TheatreDanceDancerStyle
    {
        /// <summary>
        /// Small organic phase offset in clip-normalized progress (2-beat clip) so friends never
        /// look like robotic clones while staying locked to the musical phrase.
        /// </summary>
        public static float ClipPhaseOffset(TheatreDanceDancerId dancer)
        {
            switch (dancer)
            {
                case TheatreDanceDancerId.Azul: return -0.015f;    // ~-15 ms: graceful lead
                case TheatreDanceDancerId.Yuna: return 0.0f;       // Center protagonist anchor
                case TheatreDanceDancerId.Amarela: return 0.018f;  // ~+18 ms: relaxed groove
                default: return 0.0f;
            }
        }

        public static float ApplyPhaseOffset(double normalizedProgress, TheatreDanceDancerId dancer, bool isBow, bool isError)
        {
            if (isBow || isError)
            {
                return Clamp((float)normalizedProgress, 0f, 0.995f);
            }

            float shifted = (float)normalizedProgress + ClipPhaseOffset(dancer);
            return Clamp(shifted, 0f, 0.995f);
        }

        /// <summary>
        /// Evaluates calm half-time (2-beat / 4-beat) head, neck, chest, and shoulder phrasing
        /// so the body breathes with the music rather than twitching on every beat.
        /// </summary>
        public static TheatreDanceExpressionDelta Evaluate(
            TheatreDanceDancerId dancer,
            int beatIndex,
            double beatPhase,
            TheatreDanceSection section,
            bool isBow,
            bool isError)
        {
            float dampen = isBow ? 0.15f : (isError ? 0.25f : 1.0f);
            float energy = TheatreDancePhraseCatalog.SectionEnergy(section) * dampen;

            float phaseOffset;
            float ampScale;
            float baseYaw;
            float baseRoll;
            float headTiltSign;

            switch (dancer)
            {
                case TheatreDanceDancerId.Azul:
                    phaseOffset = -0.030f;
                    ampScale = 0.92f;
                    baseYaw = 4.5f;      // Warm slight glance toward center/audience
                    baseRoll = 2.0f;
                    headTiltSign = 1.0f;
                    break;
                case TheatreDanceDancerId.Amarela:
                    phaseOffset = 0.036f;
                    ampScale = 1.05f;
                    baseYaw = -5.0f;     // Counter-glance balancing the trio
                    baseRoll = -2.2f;
                    headTiltSign = -1.0f;
                    break;
                default: // Yuna
                    phaseOffset = 0.0f;
                    ampScale = 1.0f;
                    baseYaw = 0.0f;
                    baseRoll = 0.0f;
                    headTiltSign = 1.0f;
                    break;
            }

            // Half-time & full-bar phrasing (1 cycle per 2 beats / 4 beats / 8 beats) — zero 2 Hz twitch
            double beatCoord = Math.Max(0.0, beatIndex + beatPhase + phaseOffset);
            double twoBeatAngle = beatCoord * Math.PI;          // 1 cycle every 2 beats (1.0s)
            double fourBeatAngle = beatCoord * Math.PI * 0.5;   // 1 cycle every 4 beats (2.0s)
            double eightBeatAngle = beatCoord * Math.PI * 0.25; // 1 cycle every 8 beats (4.0s)

            // Gentle nod once per 2-beat gesture + slow head tilt & audience sweep
            float headPitch = (float)((Math.Sin(twoBeatAngle - 0.35) * 3.0 + 0.8) * ampScale * energy);
            float headRoll = (float)((Math.Sin(fourBeatAngle - 0.20) * 4.2 * headTiltSign + baseRoll) * ampScale * energy);
            float headYaw = (float)((Math.Sin(eightBeatAngle - 0.15) * 4.0 + baseYaw) * ampScale * energy);

            float neckPitch = headPitch * 0.40f;
            float neckRoll = headRoll * 0.35f;

            // Slow chest breath over 4 beats
            float chestPitch = (float)(Math.Sin(fourBeatAngle - 0.45) * 2.0 * ampScale * energy);
            float chestRoll = (float)(Math.Sin(fourBeatAngle - 0.30) * 1.8 * ampScale * energy);

            // Soft shoulder sway over 4 beats
            float shoulderSway = (float)(Math.Sin(fourBeatAngle - 0.50) * 2.6 * ampScale * energy);

            return new TheatreDanceExpressionDelta(
                headPitch,
                headRoll,
                headYaw,
                neckPitch,
                neckRoll,
                chestPitch,
                chestRoll,
                shoulderSway,
                -shoulderSway);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }
    }
}
