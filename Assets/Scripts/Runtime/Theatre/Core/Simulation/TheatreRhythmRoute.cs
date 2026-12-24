using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreRhythmRoute
    {
        public const int Count = 9;
        public const float Width = 1.4f;

        public static float X(int index)
        {
            return -10.6f + index * TheatreRhythmRules.MoveSpeed * (float)TheatreRhythmRules.FlightSeconds;
        }

        public static float SupportWidth(int index)
        {
            return index % 3 == 0 ? 2.6f : Width;
        }

        public static float Top(int index)
        {
            return 1.6f;
        }

        public static int NextIndex(float x)
        {
            double position = (x + 10.6f) / (TheatreRhythmRules.MoveSpeed * TheatreRhythmRules.FlightSeconds);
            int destination = (int)Math.Floor(position + 0.000001) + 1;
            return Math.Min(Count - 1, Math.Max(0, destination));
        }
    }
}
