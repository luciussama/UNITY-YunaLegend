using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreCurtainSlide
    {
        public const int EntryIndex = 90;
        public const float DurationSeconds = 4.5f;

        public static bool IsEntry(int index) => index == EntryIndex;

        public static CurtainSlideSample Sample(double seconds)
        {
            double t = Math.Max(0, Math.Min(1, seconds / DurationSeconds));
            return AtParameter((float)(t * t * (3 - 2 * t)));
        }

        public static CurtainSlideSample AtParameter(float parameter)
        {
            float t = Math.Max(0f, Math.Min(1f, parameter));
            float u = 1f - t;
            float x0 = TheatreRhythmRoute.X(90);
            float y0 = TheatreRhythmRoute.Top(90);
            float x3 = TheatreRhythmRoute.X(107);
            float y3 = TheatreRhythmRoute.Top(107);
            float span = x3 - x0;
            float x1 = x0 + span * 0.24f;
            float y1 = y0 - 0.2f;
            float x2 = x0 + span * 0.76f;
            float y2 = y3 - 6f;
            float x = u * u * u * x0 + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * x3;
            float y = u * u * u * y0 + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * y3;
            float tx = 3 * u * u * (x1 - x0) + 6 * u * t * (x2 - x1) + 3 * t * t * (x3 - x2);
            float ty = 3 * u * u * (y1 - y0) + 6 * u * t * (y2 - y1) + 3 * t * t * (y3 - y2);
            return new CurtainSlideSample(x, y, tx, ty, t);
        }
    }
}
