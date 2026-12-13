using System;

namespace YunaLegend.City.Core
{
    public readonly struct CityCordonSegment
    {
        public const float Radius = 0.055f;
        public float AX { get; }
        public float AZ { get; }
        public float BX { get; }
        public float BZ { get; }

        public CityCordonSegment(float ax, float az, float bx, float bz)
        {
            AX = ax;
            AZ = az;
            BX = bx;
            BZ = bz;
        }

        public void ClosestPoint(float x, float z, out float cx, out float cz)
        {
            float dx = BX - AX;
            float dz = BZ - AZ;
            float lengthSq = dx * dx + dz * dz;
            float t = lengthSq > 0f ? Math.Max(0f, Math.Min(1f, ((x - AX) * dx + (z - AZ) * dz) / lengthSq)) : 0f;
            cx = AX + t * dx;
            cz = AZ + t * dz;
        }
    }
}
