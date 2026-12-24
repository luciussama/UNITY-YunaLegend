using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Constrains the shared framing after smoothing, including the table's full landing surface.</summary>
    public static class TheatreMobileCameraFraming
    {
        public static float WorldWidth(float aspect, float sharedWidth)
        {
            return aspect < 1f ? Math.Max(7.8f, sharedWidth) : sharedWidth;
        }

        public static float ConstrainCenter(float center, float playerX, float supportMaxX, float width)
        {
            float halfWidth = width * 0.5f;
            float min = Math.Max(-12f + halfWidth, supportMaxX + 0.25f - halfWidth);
            float max = Math.Min(12f - halfWidth, playerX + halfWidth - 0.65f);
            return Math.Max(min, Math.Min(max, center));
        }

        public static float TargetY(float aspect, float sharedY, float worldHeight)
        {
            // In landscape, keep the landing above the lower touch-control band.
            return aspect >= 1f ? sharedY - worldHeight * 0.15f : sharedY;
        }

        public static float SmoothingFactor(float dt)
        {
            return 1f - (float)Math.Exp(-Math.Max(0f, dt) * 12f);
        }
    }
}
