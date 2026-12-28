using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Deterministic painted metal variations, independent of lighting and support metrics.</summary>
    public readonly struct TheatreSpotlightHousingSpec
    {
        public readonly float Scale;
        public readonly float Red;
        public readonly float Green;
        public readonly float Blue;

        private TheatreSpotlightHousingSpec(float scale, float red, float green, float blue)
        {
            Scale = scale;
            Red = red;
            Green = green;
            Blue = blue;
        }

        public static TheatreSpotlightHousingSpec ForSupport(int index)
        {
            int seed = Math.Abs(index % 1000);
            float scale = 0.90f + ((seed * 17) % 26) * 0.01f;
            float warmth = (seed * 11) % 23 / 22f;
            float value = 0.94f + ((seed * 7) % 13) * 0.005f;
            return new TheatreSpotlightHousingSpec(scale,
                value * (0.96f + warmth * 0.04f),
                value * 0.98f,
                value * (1f - warmth * 0.04f));
        }
    }
}
