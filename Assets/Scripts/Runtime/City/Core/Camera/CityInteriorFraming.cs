using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Fits the complete illustrated interior into a viewport without changing its aspect ratio.
    /// All room elements use the same reference coordinates and uniform scale.
    /// </summary>
    public static class CityInteriorFraming
    {
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        public static float EvaluateScale(float viewportWidth, float viewportHeight)
        {
            if (!IsPositiveFinite(viewportWidth) || !IsPositiveFinite(viewportHeight))
            {
                return 1f;
            }

            return Math.Min(viewportWidth / ReferenceWidth, viewportHeight / ReferenceHeight);
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
