using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Uniform-scale camera transform for illustrated 16:9 interiors (zero aspect-ratio distortion).
    /// </summary>
    public readonly struct CityInteriorCameraTransform
    {
        public float Scale { get; }
        public float OffsetX { get; }
        public float OffsetY { get; }
        public float ZoomFactor { get; }

        public CityInteriorCameraTransform(float scale, float offsetX, float offsetY, float zoomFactor)
        {
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
            ZoomFactor = zoomFactor;
        }
    }

    /// <summary>
    /// Fits the complete illustrated interior into a viewport without changing its aspect ratio.
    /// On mobile viewports, starts with an establishing wide shot and smoothly pushes in on Yuna
    /// with clamped pan so she stays legible while preserving 100% of the room art and desktop framing.
    /// </summary>
    public static class CityInteriorFraming
    {
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;
        public const float EstablishHoldSeconds = 0.65f;
        public const float PushInDurationSeconds = 0.95f;
        public const float DialogueAdvanceGateSeconds = EstablishHoldSeconds + PushInDurationSeconds;
        public const float PortraitTargetZoom = 2.05f;
        public const float MobileLandscapeTargetZoom = 1.32f;

        public static bool ShouldHoldDialogueForPushIn(float sceneElapsedSeconds, bool isMobileViewport)
        {
            return isMobileViewport && sceneElapsedSeconds < DialogueAdvanceGateSeconds;
        }

        public static float EvaluateScale(float viewportWidth, float viewportHeight)
        {
            if (!IsPositiveFinite(viewportWidth) || !IsPositiveFinite(viewportHeight))
            {
                return 1f;
            }

            return Math.Min(viewportWidth / ReferenceWidth, viewportHeight / ReferenceHeight);
        }

        public static CityInteriorCameraTransform EvaluateMobileCamera(
            float viewportWidth,
            float viewportHeight,
            float focusNormX,
            float focusNormY,
            float sceneElapsedSeconds,
            bool isMobileViewport)
        {
            float baseScale = EvaluateScale(viewportWidth, viewportHeight);
            if (!isMobileViewport || !IsPositiveFinite(viewportWidth) || !IsPositiveFinite(viewportHeight))
            {
                return new CityInteriorCameraTransform(baseScale, 0f, 0f, 1f);
            }

            float rawBlend = Clamp01((sceneElapsedSeconds - EstablishHoldSeconds) / PushInDurationSeconds);
            float smoothBlend = rawBlend * rawBlend * (3f - 2f * rawBlend);
            bool isPortrait = viewportHeight > viewportWidth;
            float targetZoom = isPortrait ? PortraitTargetZoom : MobileLandscapeTargetZoom;
            float zoom = 1f + (targetZoom - 1f) * smoothBlend;
            float scale = baseScale * zoom;

            float focusLocalX = (Clamp01(focusNormX) - 0.5f) * ReferenceWidth;
            float focusLocalY = (Clamp01(focusNormY) - 0.5f) * ReferenceHeight;
            float desiredOffsetX = -focusLocalX * scale;
            float desiredOffsetY = -focusLocalY * scale;

            float maxPanX = Math.Max(0f, (ReferenceWidth * scale - viewportWidth) * 0.5f);
            float maxPanY = Math.Max(0f, (ReferenceHeight * scale - viewportHeight) * 0.5f);
            float offsetX = Clamp(desiredOffsetX, -maxPanX, maxPanX);
            float offsetY = Clamp(desiredOffsetY, -maxPanY, maxPanY);

            return new CityInteriorCameraTransform(scale, offsetX, offsetY, zoom);
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float Clamp01(float value)
        {
            return Clamp(value, 0f, 1f);
        }
    }
}
