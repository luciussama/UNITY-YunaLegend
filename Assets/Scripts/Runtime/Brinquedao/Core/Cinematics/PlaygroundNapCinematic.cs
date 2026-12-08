using System;

namespace YunaLegend.Brinquedao.Core
{
    public readonly struct PlaygroundNapFrame
    {
        public readonly PlaygroundNapPhase Phase;
        public readonly bool YunaAsleep;
        public readonly float YunaBreathScale;
        public readonly float YunaTiltDeg;
        public readonly float NandaOffsetX;
        public readonly float NandaOffsetY;
        public readonly float NandaTiltDeg;
        public readonly float NandaScale;
        public readonly float NandaWingRate;
        public readonly float NandaGlowAlpha;
        public readonly float CameraSize;
        public readonly float CameraOffsetX;
        public readonly float CameraOffsetY;
        public readonly bool ShowSleepSparkles;

        public PlaygroundNapFrame(
            PlaygroundNapPhase phase,
            bool yunaAsleep,
            float yunaBreathScale,
            float yunaTiltDeg,
            float nandaOffsetX,
            float nandaOffsetY,
            float nandaTiltDeg,
            float nandaScale,
            float nandaWingRate,
            float nandaGlowAlpha,
            float cameraSize,
            float cameraOffsetX,
            float cameraOffsetY,
            bool showSleepSparkles)
        {
            Phase = phase;
            YunaAsleep = yunaAsleep;
            YunaBreathScale = yunaBreathScale;
            YunaTiltDeg = yunaTiltDeg;
            NandaOffsetX = nandaOffsetX;
            NandaOffsetY = nandaOffsetY;
            NandaTiltDeg = nandaTiltDeg;
            NandaScale = nandaScale;
            NandaWingRate = nandaWingRate;
            NandaGlowAlpha = nandaGlowAlpha;
            CameraSize = cameraSize;
            CameraOffsetX = cameraOffsetX;
            CameraOffsetY = cameraOffsetY;
            ShowSleepSparkles = showSleepSparkles;
        }
    }

    // Pure director timeline for Yuna falling asleep and blue Nanda snuggling beside her.
    public static class PlaygroundNapCinematic
    {
        public const float DrowsyEnd = 1.4f;
        public const float SettlingEnd = 2.6f;
        public const float SnugglingEnd = 4.6f;
        public const float TotalDuration = 6.5f;

        public static PlaygroundNapFrame Evaluate(float napTime)
        {
            if (napTime <= 0f)
            {
                return new PlaygroundNapFrame(
                    PlaygroundNapPhase.None, false, 1f, 0f,
                    -0.96f, 1.16f, 0f, 0.75f, 20f, 0f,
                    5.6f, 1.6f, 3.6f, false);
            }

            float t = Math.Min(napTime, TotalDuration);
            PlaygroundNapPhase phase = t < DrowsyEnd ? PlaygroundNapPhase.Drowsy
                : t < SettlingEnd ? PlaygroundNapPhase.Settling
                : t < SnugglingEnd ? PlaygroundNapPhase.Snuggling
                : PlaygroundNapPhase.PeacefulClose;

            bool asleep = t >= DrowsyEnd;
            float breath = asleep
                ? 1f + 0.024f * (float)Math.Sin((t - DrowsyEnd) * 2.5f)
                : 1f + 0.012f * (float)Math.Sin(t * 3.8f);
            float yunaTilt = asleep ? 0f : -3.5f * Smooth01(t / DrowsyEnd) + 1.4f * (float)Math.Sin(t * 3.2f);

            // Nanda arcs gently from hovering above-left, over Yuna, down to snuggle beside Yuna's cheek and hands.
            float approach = Smooth01(t / DrowsyEnd);
            float descend = Smooth01((t - DrowsyEnd) / (SettlingEnd - DrowsyEnd));
            float snuggle = Smooth01((t - SettlingEnd) / (SnugglingEnd - SettlingEnd));

            float nandaX = Lerp(-0.96f, 0.32f, approach);
            float nandaY = Lerp(1.16f, 1.08f, approach) + 0.22f * (float)Math.Sin(approach * Math.PI);
            if (t >= DrowsyEnd)
            {
                nandaX = Lerp(0.32f, 0.66f, descend);
                nandaY = Lerp(1.08f, 0.34f, descend) + 0.12f * (float)Math.Sin(descend * Math.PI);
            }
            if (t >= SettlingEnd)
            {
                float nuzzle = (float)Math.Sin((t - SettlingEnd) * 5.2f) * (1f - snuggle);
                nandaX = Lerp(0.66f, 0.58f, snuggle) + nuzzle * 0.03f;
                nandaY = Lerp(0.34f, 0.30f, snuggle) + (breath - 1f) * 0.45f;
            }

            float nandaTilt = t < DrowsyEnd ? 4f * approach
                : t < SettlingEnd ? Lerp(4f, 20f, descend)
                : Lerp(20f, 26f, snuggle) + (float)Math.Sin((t - SettlingEnd) * 4.8f) * 4f * (1f - snuggle);
            float nandaScale = Lerp(0.75f, 0.62f, descend);
            float wingRate = t < DrowsyEnd ? Lerp(18f, 11f, approach)
                : t < SettlingEnd ? Lerp(11f, 3f, descend)
                : Lerp(3f, 0f, snuggle);
            float glowAlpha = t < DrowsyEnd ? Lerp(0.12f, 0.24f, approach)
                : 0.24f + 0.18f * Smooth01((t - DrowsyEnd) / 2.2f) + 0.05f * (float)Math.Sin(t * 2.5f);

            // Intimate storybook close-up compensated for the camera's 9° pitch / -5° yaw at Z=-18.
            float closeT = Smooth01(t / SnugglingEnd);
            float camSize = Lerp(3.15f, 1.42f, closeT);
            float camX = Lerp(1.65f, 1.72f, closeT);
            float camY = Lerp(3.55f, 3.30f, closeT);

            return new PlaygroundNapFrame(
                phase, asleep, breath, yunaTilt,
                nandaX, nandaY, nandaTilt, nandaScale, wingRate, glowAlpha,
                camSize, camX, camY, t >= SettlingEnd + 0.2f);
        }

        private static float Smooth01(float value)
        {
            float clamped = Math.Max(0f, Math.Min(1f, value));
            return clamped * clamped * (3f - 2f * clamped);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
