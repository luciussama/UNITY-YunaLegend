using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Constrains the shared framing after smoothing, including the table's full landing surface.</summary>
    public static class TheatreMobileCameraFraming
    {
        public const float MaximumTraversalAhead = 6.5f;
        public const float TraversalLookAhead = 1.1f;
        public const float ApproachSeconds = 1.1f;

        public static float TraversalWorldWidth(float aspect)
        {
            return aspect < 1f ? 6.4f : Math.Min(10.4f, Math.Max(9.8f, 4.8f * aspect));
        }

        public static float TraversalOrthoSize(float aspect)
        {
            return TraversalWorldWidth(aspect) / (2f * Math.Max(0.3f, aspect));
        }

        public static float TraversalAhead(float aspect)
        {
            return TraversalWorldWidth(aspect) * 0.5f + TraversalLookAhead;
        }

        public static float ApproachProgress(float seconds)
        {
            float t = Math.Max(0f, Math.Min(1f, seconds / ApproachSeconds));
            return t * t * (3f - 2f * t);
        }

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
