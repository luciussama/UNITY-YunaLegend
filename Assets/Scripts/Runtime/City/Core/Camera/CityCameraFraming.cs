using System;

namespace YunaLegend.City.Core
{
    public readonly struct CityCameraPose
    {
        public float CameraX { get; }
        public float CameraY { get; }
        public float CameraZ { get; }
        public float LookAtX { get; }
        public float LookAtY { get; }
        public float LookAtZ { get; }
        public float FieldOfView { get; }

        public CityCameraPose(
            float cameraX,
            float cameraY,
            float cameraZ,
            float lookAtX,
            float lookAtY,
            float lookAtZ,
            float fieldOfView)
        {
            CameraX = cameraX;
            CameraY = cameraY;
            CameraZ = cameraZ;
            LookAtX = lookAtX;
            LookAtY = lookAtY;
            LookAtZ = lookAtZ;
            FieldOfView = fieldOfView;
        }
    }

    /// <summary>
    /// Pure Diablo-style fixed 3/4 isometric camera framing and building occlusion detection.
    /// Supports Desktop, Mobile Landscape, and Mobile Portrait viewports.
    /// </summary>
    public static class CityCameraFraming
    {
        // Fixed 3/4 Diablo isometric offset: slightly lower angle so building facades, PREFEITURA sign, and Yuna's pigtails/dress read clearly.
        // Scaled to ~0.72x on 2026-12-22 (Sergio's playtest: the camera sat ~17.9 m
        // away and the character art got lost; now ~12.9 m, same direction/angle).
        private const float BaseOffsetX = -4.5f;
        private const float BaseOffsetY = 8.2f;
        private const float BaseOffsetZ = -8.9f;

        public static CityCameraPose Evaluate(
            float playerX,
            float playerZ,
            float viewportAspect,
            bool isEnding,
            float reliefBlend)
        {
            float aspect = viewportAspect > 0.1f ? viewportAspect : (16f / 9f);
            bool isPortrait = aspect < 0.95f;

            float distScale = isPortrait ? 1.12f : (aspect < 1.35f ? 1.10f : 1.0f);
            float fov = isPortrait ? 44f : 38f;

            // Gentle cinematic pull-up on PREFEITURA arrival
            float endingLift = isEnding ? (reliefBlend * 2.2f) : 0f;
            float lookZBias = isEnding ? (reliefBlend * 3.0f) : 1.1f;

            float lookX = playerX;
            float lookY = 0.85f;
            float lookZ = playerZ + lookZBias;

            float camX = lookX + BaseOffsetX * distScale;
            float camY = BaseOffsetY * distScale + endingLift;
            float camZ = lookZ + BaseOffsetZ * distScale;

            return new CityCameraPose(camX, camY, camZ, lookX, lookY, lookZ, fov);
        }

        /// <summary>
        /// Returns true when a 3D building's volume lies between the Diablo camera and Yuna,
        /// so the runtime renderer can gently fade the building roof/upper wall and show Yuna's silhouette.
        /// </summary>
        public static bool IsBuildingOccludingPlayer(
            CityBuildingPlacement building,
            float playerX,
            float playerZ,
            CityCameraPose cameraPose)
        {
            // Expand footprint slightly for visual roof overhang
            float minX = building.CenterX - building.HalfWidth - 0.6f;
            float maxX = building.CenterX + building.HalfWidth + 0.6f;
            float minZ = building.CenterZ - building.HalfDepth - 0.6f;
            float maxZ = building.CenterZ + building.HalfDepth + 0.6f;

            // Ray segment from player (t=0) to camera (t=1) projected onto XZ
            float dx = cameraPose.CameraX - playerX;
            float dz = cameraPose.CameraZ - playerZ;

            float tMin = 0.04f;
            float tMax = 0.92f;

            if (!ClipAxis(playerX, dx, minX, maxX, ref tMin, ref tMax))
            {
                return false;
            }

            if (!ClipAxis(playerZ, dz, minZ, maxZ, ref tMin, ref tMax))
            {
                return false;
            }

            // Check ray height at entry point tMin against building height
            float rayY = 0.75f + (cameraPose.CameraY - 0.75f) * tMin;
            return rayY <= building.Height + 0.6f;
        }

        /// <summary>Project a world point into the final camera's usable viewport without engine dependencies.</summary>
        public static bool IsPointVisible(float x, float y, float z, CityCameraPose pose, float aspect)
        {
            float fx = pose.LookAtX - pose.CameraX;
            float fy = pose.LookAtY - pose.CameraY;
            float fz = pose.LookAtZ - pose.CameraZ;
            float length = (float)Math.Sqrt(fx * fx + fy * fy + fz * fz);
            fx /= length;
            fy /= length;
            fz /= length;
            float horizontalLength = (float)Math.Sqrt(fx * fx + fz * fz);
            float rightX = fz / horizontalLength;
            float rightZ = -fx / horizontalLength;
            float upX = fy * rightZ;
            float upY = fz * rightX - fx * rightZ;
            float upZ = -fy * rightX;
            float dx = x - pose.CameraX;
            float dy = y - pose.CameraY;
            float dz = z - pose.CameraZ;
            float depth = dx * fx + dy * fy + dz * fz;
            if (depth <= 0.1f)
            {
                return false;
            }

            float halfHeight = depth * (float)Math.Tan(pose.FieldOfView * Math.PI / 360f);
            float screenX = (dx * rightX + dz * rightZ) / (halfHeight * Math.Max(0.1f, aspect));
            float screenY = (dx * upX + dy * upY + dz * upZ) / halfHeight;
            return Math.Abs(screenX) <= 0.88f && Math.Abs(screenY) <= 0.88f;
        }

        private static bool ClipAxis(
            float origin,
            float delta,
            float minBound,
            float maxBound,
            ref float tMin,
            ref float tMax)
        {
            if (Math.Abs(delta) < 1e-5f)
            {
                return origin >= minBound && origin <= maxBound;
            }

            float inv = 1f / delta;
            float t1 = (minBound - origin) * inv;
            float t2 = (maxBound - origin) * inv;
            if (t1 > t2)
            {
                float tmp = t1;
                t1 = t2;
                t2 = tmp;
            }

            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            return tMin <= tMax;
        }
    }
}
