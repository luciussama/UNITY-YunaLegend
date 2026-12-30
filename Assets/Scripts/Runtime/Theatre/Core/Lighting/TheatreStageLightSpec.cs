using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Visual-only theatrical palette and dimensions; independent of route physics.</summary>
    public readonly struct TheatreStageLightSpec
    {
        // v4.13 scenery anchors survive removal of the former route below them.
        public static float AnchorX(int index)
        {
            if (index == 74) return 187.1500091553f;
            if (index == 82) return 208.5500030518f;
            return TheatreRhythmRoute.X(index);
        }

        public static float AnchorTop(int index)
        {
            if (index == 74) return 10.2206277847f;
            if (index == 82) return 9.0047235489f;
            return TheatreRhythmRoute.Top(index);
        }

        public const int DarknessOrder = 6;
        public const int LightOrder = 7;
        public const float HerSpotRadiusMultiplier = 1.3f;
        public const float WarmRed = 1f;
        public const float WarmGreen = 217f / 255f;
        public const float WarmBlue = 160f / 255f;
        public readonly float Angle;
        public readonly float Length;
        public readonly float Width;
        public readonly float Red;
        public readonly float Green;
        public readonly float Blue;

        private TheatreStageLightSpec(float angle, float length, float width, float red, float green, float blue)
        {
            Angle = angle;
            Length = length;
            Width = width;
            Red = red;
            Green = green;
            Blue = blue;
        }

        public static TheatreStageLightSpec ForSupport(int index)
        {
            int seed = Math.Abs(index % 1000);
            float angle = -35f + ((seed * 29) % 71);
            float length = 3.5f + ((seed * 17) % 36) * 0.1f;
            float width = length * (0.35f + ((seed * 7) % 5) * 0.045f);
            switch (seed % 4)
            {
                case 0: return new TheatreStageLightSpec(angle, length, width, 1f, 0.85f, 0.63f);
                case 1: return new TheatreStageLightSpec(angle, length, width, 1f, 0.58f, 0.22f);
                case 2: return new TheatreStageLightSpec(angle, length, width, 0.25f, 0.73f, 1f);
                default: return new TheatreStageLightSpec(angle, length, width, 1f, 0.32f, 0.67f);
            }
        }

        public static float Pulse(double phaseInBeat)
        {
            return 1f + 0.04f * (float)Math.Cos(phaseInBeat * Math.PI * 2.0);
        }
    }
}
