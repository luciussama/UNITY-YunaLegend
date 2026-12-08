using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundTrampolineSurface
    {
        public const float ContactDelay = 0.09f;

        public static float Compression(float age)
        {
            if (age <= 0f || age >= 0.24f) return 0f;
            return 0.20f * (float)Math.Sin(Math.PI * age / 0.24f);
        }

        // Painted membrane polygon in the authorized 810x320 crop, top-left origin.
        // Frame, springs, rope and feet have zero weight and remain rigid.
        public static float MembraneWeight(float pixelX, float pixelY)
        {
            float v = (pixelY - 55f) / 83f;
            if (v <= 0f || v >= 1f) return 0f;
            float left = 170f + (104f - 170f) * v;
            float right = 635f + (698f - 635f) * v;
            float u = (pixelX - left) / (right - left);
            if (u <= 0f || u >= 1f) return 0f;
            return (float)(Math.Sin(Math.PI * u) * Math.Sin(Math.PI * v));
        }
    }
}
