using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreDanceFraming
    {
        public const float CameraCenterY = 1.4f;
        public const float StageFloorNormalizedY = 0.145f;
        public const double ApproachDurationSeconds = 2.0;
        public const float ApproachTravelHeightFraction = 0.65f;
        public const float ReceptorSideHeightFraction = 0.18f;
        public const float ArrowToReceptorScale = 0.82f;
        // Arrow is hittable as soon as it visibly enters the receptor frame (center within 0.55x frame side)
        public const float ReceptorOverlapHalfExtentFactor = 0.55f;

        public static float OrthoSize(float aspect) => Math.Max(4.8f, 3.9f / Math.Max(0.1f, aspect));
        public static float LaneX(int lane) => lane < 2 ? 0.10f + lane * 0.20f : 0.70f + (lane - 2) * 0.20f;
        public static float Approach(double noteTime, double musicTime) => (float)((noteTime - musicTime) / ApproachDurationSeconds);

        /// <summary>
        /// Approach half-span corresponding to visual overlap between the falling arrow and the receptor frame.
        /// </summary>
        public static float ReceptorOverlapApproach()
        {
            return (ReceptorOverlapHalfExtentFactor * ReceptorSideHeightFraction) / ApproachTravelHeightFraction;
        }

        /// <summary>
        /// Hit window (in seconds around noteTime) derived directly from visual arrow-in-receptor-frame overlap.
        /// </summary>
        public static double ReceptorOverlapWindowSeconds()
        {
            return ReceptorOverlapApproach() * ApproachDurationSeconds;
        }

        public static bool IsArrowOverlappingReceptor(double noteTime, double musicTime)
        {
            return Math.Abs(noteTime - musicTime) <= ReceptorOverlapWindowSeconds() + 1e-9;
        }

        public static float DancerSpacing(float aspect, bool bow)
        {
            float safeAspect = Math.Max(0.1f, aspect);
            float halfWidth = OrthoSize(safeAspect) * safeAspect;
            if (bow)
            {
                return Clamp(halfWidth * 0.255f, 1.40f, 2.15f);
            }

            return Clamp(halfWidth * 0.42f, 2.20f, 3.55f);
        }

        public static float DancerScale(float aspect)
        {
            float safeAspect = Math.Max(0.1f, aspect);
            float halfWidth = OrthoSize(safeAspect) * safeAspect;
            return Clamp(halfWidth / 7.2f, 0.52f, 0.78f);
        }

        public static float DancerModelScale(float aspect)
        {
            float safeAspect = Math.Max(0.1f, aspect);
            float halfWidth = OrthoSize(safeAspect) * safeAspect;
            return Clamp(halfWidth * 0.495f, 2.75f, 4.25f);
        }

        public static float DancerModelSpacing(float aspect, bool bow)
        {
            float baseSpacing = DancerSpacing(aspect, bow);
            if (!bow)
            {
                return baseSpacing;
            }

            float minBowSpacing = DancerModelScale(aspect) * 0.62f;
            return Math.Max(baseSpacing, minBowSpacing);
        }

        public static float BackdropCoverScale(float aspect, float spriteWidth, float spriteHeight)
        {
            float safeAspect = Math.Max(0.1f, aspect);
            float visibleHeight = OrthoSize(safeAspect) * 2f;
            float visibleWidth = visibleHeight * safeAspect;
            float scaleY = visibleHeight / Math.Max(0.01f, spriteHeight);
            float scaleX = visibleWidth / Math.Max(0.01f, spriteWidth);
            return Math.Max(scaleX, scaleY);
        }

        public static float StageFloorY(float aspect, float spriteWidth, float spriteHeight)
        {
            float backdropHeight = spriteHeight * BackdropCoverScale(aspect, spriteWidth, spriteHeight);
            float backdropBottom = CameraCenterY - backdropHeight * 0.5f;
            return backdropBottom + backdropHeight * StageFloorNormalizedY;
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }
    }
}
