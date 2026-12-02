using System;

namespace YunaLegend.DreamWorld.Core
{
    public readonly struct DreamWorldMobileCameraFrame
    {
        public DreamWorldMobileCameraFrame(
            float lookAheadX,
            float offsetY,
            float distanceZ,
            float visibleWorldWidth,
            float visibleWorldHeight)
        {
            LookAheadX = lookAheadX;
            OffsetY = offsetY;
            DistanceZ = distanceZ;
            VisibleWorldWidth = visibleWorldWidth;
            VisibleWorldHeight = visibleWorldHeight;
        }

        public float LookAheadX { get; }
        public float OffsetY { get; }
        public float DistanceZ { get; }
        public float VisibleWorldWidth { get; }
        public float VisibleWorldHeight { get; }
    }

    /// <summary>
    /// Perfil puro de enquadramento mobile (retrato e paisagem) para o Jardim dos Sonhos,
    /// sem alterar a camera desktop aprovada (PADRAO-UNIFICADO-FASES-25D §3).
    /// </summary>
    public static class DreamWorldMobileCameraFraming
    {
        private const float DefaultFovDeg = 42f;
        private const float MinAspect = 0.45f;
        private const float MaxPortraitDistance = 21.5f;
        private const float MaxLandscapeDistance = 15.5f;

        public static DreamWorldMobileCameraFrame Evaluate(
            DreamWorldPhase phase,
            float desktopLookAheadX,
            float desktopOffsetY,
            float desktopDistanceZ,
            float aspect,
            float verticalFovDeg = DefaultFovDeg)
        {
            float safeAspect = Math.Max(MinAspect, aspect);
            float halfFovRad = Math.Max(10f, verticalFovDeg) * 0.5f * (float)Math.PI / 180f;
            float tanHalfFov = (float)Math.Tan(halfFovRad);
            float baseDist = Math.Max(6f, Math.Abs(desktopDistanceZ));

            bool isPortrait = safeAspect < 1f;
            float minHorizontalSpan;
            switch (phase)
            {
                case DreamWorldPhase.Opening:
                    minHorizontalSpan = isPortrait ? 8.2f : 11.5f;
                    break;
                case DreamWorldPhase.Gliding:
                case DreamWorldPhase.GlideGust:
                    minHorizontalSpan = isPortrait ? 10.6f : 14.5f;
                    break;
                case DreamWorldPhase.Climbing:
                    minHorizontalSpan = isPortrait ? 9.4f : 13.0f;
                    break;
                default:
                    minHorizontalSpan = isPortrait ? 9.2f : 12.8f;
                    break;
            }

            float requiredDist = minHorizontalSpan / (2f * tanHalfFov * safeAspect);
            float maxDist = isPortrait ? MaxPortraitDistance : MaxLandscapeDistance;
            float distance = Math.Min(maxDist, Math.Max(baseDist, requiredDist));

            float visibleHeight = 2f * distance * tanHalfFov;
            float visibleWidth = visibleHeight * safeAspect;

            float lookAheadX = desktopLookAheadX;
            float offsetY = desktopOffsetY;
            if (isPortrait)
            {
                if (phase == DreamWorldPhase.Opening)
                {
                    lookAheadX = -0.25f;
                    offsetY = desktopOffsetY + 0.35f;
                }
                else if (phase == DreamWorldPhase.Gliding || phase == DreamWorldPhase.GlideGust)
                {
                    lookAheadX = Math.Min(desktopLookAheadX, visibleWidth * 0.24f);
                    offsetY = desktopOffsetY + 0.25f;
                }
                else
                {
                    lookAheadX = Math.Min(desktopLookAheadX, visibleWidth * 0.22f);
                    offsetY = desktopOffsetY + 0.35f;
                }
            }

            return new DreamWorldMobileCameraFrame(
                lookAheadX,
                offsetY,
                -distance,
                visibleWidth,
                visibleHeight);
        }
    }
}
