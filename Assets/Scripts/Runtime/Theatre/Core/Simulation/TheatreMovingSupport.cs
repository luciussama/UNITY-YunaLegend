using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreMovingSupport
    {
        public const float Amplitude = 0.7f;

        public static float OffsetAt(int index, BeatClock clock, double time)
        {
            double beats = clock.BeatPositionAt(time);
            double cycle = beats - 2.0 * Math.Floor(beats / 2.0);
            return (float)(Amplitude * Math.Sin(Math.PI * cycle) * (index % 2 == 0 ? 1.0 : -1.0));
        }
    }
}
