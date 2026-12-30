using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>One uninterrupted velvet descent, timed by distance rather than Bezier parameter.</summary>
    public static class TheatreCurtainSlide
    {
        // Entry is a cinematic sentinel, never a platform or route destination.
        public const int EntryIndex = 72;
        public const float EntryX = 181.9000091553f;
        public const float EntryY = 10.5802125931f;
        public const float EndX = 275.3499755859f;
        public const float StageFloorY = 0f;
        public const float EndY = StageFloorY + 1.3f;
        public const float DurationSeconds = 10.5f;
        public const float FinalSpeedRatio = 4f;
        private const int ArcSegments = 2048;
        private static readonly double[] ArcLengths = BuildArcLengths();

        public static double PathLength => ArcLengths[ArcSegments];
        public static bool IsEntry(int index) => index == EntryIndex;

        public static double SpeedAt(double seconds)
        {
            double t = Math.Max(0, Math.Min(1, seconds / DurationSeconds));
            return PathLength / (DurationSeconds * 2.5) * (1 + 3 * t);
        }

        public static CurtainSlideSample Sample(double seconds)
        {
            double t = Math.Max(0, Math.Min(1, seconds / DurationSeconds));
            // Integral of v(t)=v0(1+3t): nonzero initial speed, strictly
            // increasing throughout, and four times as fast at arrival.
            double distance = PathLength * (t + 1.5 * t * t) / 2.5;
            int low = 0;
            int high = ArcSegments;
            while (high - low > 1)
            {
                int mid = (low + high) / 2;
                if (ArcLengths[mid] < distance)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }
            double fraction = (distance - ArcLengths[low]) / (ArcLengths[high] - ArcLengths[low]);
            return AtParameter((float)((low + fraction) / ArcSegments));
        }

        private static double[] BuildArcLengths()
        {
            var lengths = new double[ArcSegments + 1];
            var previous = AtParameter(0f);
            for (int i = 1; i <= ArcSegments; i++)
            {
                var current = AtParameter(i / (float)ArcSegments);
                double dx = current.X - previous.X;
                double dy = current.Y - previous.Y;
                lengths[i] = lengths[i - 1] + Math.Sqrt(dx * dx + dy * dy);
                previous = current;
            }
            return lengths;
        }

        public static CurtainSlideSample AtParameter(float parameter)
        {
            float t = Math.Max(0f, Math.Min(1f, parameter));
            float u = 1f - t;
            float span = EndX - EntryX;
            float x1 = EntryX + span * 0.24f;
            float y1 = EntryY - 0.2f;
            float x2 = EntryX + span * 0.76f;
            float y2 = EndY + 1.0f;
            float x = u * u * u * EntryX + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t * t * t * EndX;
            float y = u * u * u * EntryY + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t * t * t * EndY;
            float tx = 3 * u * u * (x1 - EntryX) + 6 * u * t * (x2 - x1) + 3 * t * t * (EndX - x2);
            float ty = 3 * u * u * (y1 - EntryY) + 6 * u * t * (y2 - y1) + 3 * t * t * (EndY - y2);
            return new CurtainSlideSample(x, y, tx, ty, t);
        }
    }
}
