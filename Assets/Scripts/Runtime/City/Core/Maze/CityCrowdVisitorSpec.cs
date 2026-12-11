namespace YunaLegend.City.Core
{
    public readonly struct CityCrowdVisitorSpec
    {
        public const float BodyRadius = 0.34f;

        public float X { get; }
        public float Z { get; }
        public float Yaw { get; }
        public float Scale { get; }
        public float Phase { get; }
        public int Variation { get; }

        public CityCrowdVisitorSpec(float x, float z, float yaw, int seed)
        {
            X = x;
            Z = z;
            Yaw = yaw;
            Scale = 1.02f + CityCrowdVariation.Unit(seed, 3) * 0.11f;
            Phase = CityCrowdVariation.Unit(seed, 4) * 6.283185f;
            Variation = (int)(CityCrowdVariation.Unit(seed, 5) * 1000f);
        }
    }
}
