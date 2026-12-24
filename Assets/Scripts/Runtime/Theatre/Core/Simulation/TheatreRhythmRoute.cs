using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreRhythmRoute
    {
        public const int Count = 8;
        public const float Width = 1.4f;

        // The v4 auto-walk used to cover this distance before its first jump.
        // Waiting now takes place at that same launch point on the initial scaffold.
        public static float FirstJumpX => X(1) - TheatreRhythmRules.MoveSpeed * (float)TheatreRhythmRules.FlightSeconds;

        public static float X(int index)
        {
            return -10.6f + (index == 0 ? 0 : index + 1) * TheatreRhythmRules.MoveSpeed * (float)TheatreRhythmRules.FlightSeconds;
        }

        public static float SupportWidth(int index)
        {
            return index == 0 ? 6f : 2f;
        }

        public static float Top(int index)
        {
            return 7.2f;
        }

        public static int NextIndex(float x)
        {
            // Destination is the first platform whose center has not been
            // reached yet; reaching a center advances the destination.
            // Compare against the real centers so float rounding at a
            // center cannot flip the result.
            for (int i = 0; i < Count; i++)
            {
                if (X(i) > x + 0.001f)
                {
                    return i;
                }
            }
            return Count - 1;
        }
    }
}
