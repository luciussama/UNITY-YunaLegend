using UnityEngine;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Axis-aligned rectangle (world X/Z) covered by the camera viewport on
    /// a horizontal plane. An inverted rectangle (Min greater than Max) is
    /// the "no visible rect" signal: callers must ignore it.
    /// </summary>
    public readonly struct FlowerHouseVisibleGroundRect
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }

        public FlowerHouseVisibleGroundRect(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
        }

        public bool IsValid => MinX <= MaxX && MinZ <= MaxZ;
        public float Width => MaxX - MinX;
        public float Depth => MaxZ - MinZ;
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterZ => (MinZ + MaxZ) * 0.5f;
    }

    /// <summary>
    /// Framing math for the FlowerHouse camera limit (Sérgio, 2026-12-20):
    /// the fairy (Nanda) may never leave the visible window — however far
    /// she flies, her flight limit is the camera frame. Runtime projects
    /// the orthographic viewport onto her flight plane each frame and
    /// clamps her ground position into it (both difficulty modes; this is
    /// a framing rule, not a difficulty rule). Static and scene-free so
    /// the geometry is EditMode-testable.
    /// </summary>
    public static class FlowerHouseCameraFraming
    {
        // A forward vector at or above this Y is not looking down at the
        // plane, so the viewport projection degenerates.
        private const float MinDownwardForwardY = -0.0001f;

        private static readonly FlowerHouseVisibleGroundRect InvalidRect =
            new FlowerHouseVisibleGroundRect(1f, -1f, 1f, -1f);

        /// <summary>
        /// Projects the four orthographic viewport corners along the camera
        /// forward onto the horizontal plane y = planeY and returns the
        /// X/Z bounds of the projected quad. Returns an inverted (invalid)
        /// rect when the camera is not looking down at the plane or the
        /// plane sits behind the camera.
        /// </summary>
        public static FlowerHouseVisibleGroundRect ComputeVisibleGroundRect(
            Vector3 cameraPosition,
            Quaternion cameraRotation,
            float orthographicSize,
            float aspect,
            float planeY)
        {
            Vector3 forward = cameraRotation * Vector3.forward;
            if (forward.y > MinDownwardForwardY || orthographicSize <= 0f || aspect <= 0f)
            {
                return InvalidRect;
            }

            Vector3 right = cameraRotation * Vector3.right;
            Vector3 up = cameraRotation * Vector3.up;
            float halfWidth = orthographicSize * aspect;
            float halfHeight = orthographicSize;

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector3 corner = cameraPosition + right * (sx * halfWidth) + up * (sy * halfHeight);
                    float t = (planeY - corner.y) / forward.y;
                    if (t < 0f)
                    {
                        // Plane behind the camera: nothing of it is visible.
                        return InvalidRect;
                    }

                    Vector3 point = corner + forward * t;
                    minX = Mathf.Min(minX, point.x);
                    maxX = Mathf.Max(maxX, point.x);
                    minZ = Mathf.Min(minZ, point.z);
                    maxZ = Mathf.Max(maxZ, point.z);
                }
            }

            return new FlowerHouseVisibleGroundRect(minX, maxX, minZ, maxZ);
        }

        /// <summary>
        /// Clamps a ground position into the rect shrunk by margin on every
        /// side. Returns true (with the clamped position) only when the
        /// position actually changes; invalid rects never clamp. A margin
        /// larger than the rect collapses that axis onto the rect center.
        /// </summary>
        public static bool TryClampToRect(
            FlowerHouseVisibleGroundRect rect,
            float margin,
            float x,
            float z,
            out float clampedX,
            out float clampedZ)
        {
            clampedX = x;
            clampedZ = z;
            if (!rect.IsValid)
            {
                return false;
            }

            float safeMargin = Mathf.Max(0f, margin);
            float minX = rect.MinX + safeMargin;
            float maxX = rect.MaxX - safeMargin;
            float minZ = rect.MinZ + safeMargin;
            float maxZ = rect.MaxZ - safeMargin;
            if (minX > maxX)
            {
                minX = maxX = rect.CenterX;
            }

            if (minZ > maxZ)
            {
                minZ = maxZ = rect.CenterZ;
            }

            clampedX = Mathf.Clamp(x, minX, maxX);
            clampedZ = Mathf.Clamp(z, minZ, maxZ);
            return clampedX != x || clampedZ != z;
        }
    }
}
