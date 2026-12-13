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
        public float PartingSide { get; }

        public CityCrowdVisitorSpec WithPosition(float x, float z)
        {
            return new CityCrowdVisitorSpec(x, z, this);
        }

        public CityCrowdVisitorSpec WithQueuePosition(float x, float z, float side)
        {
            return new CityCrowdVisitorSpec(x, z, this, side);
        }

        private CityCrowdVisitorSpec(float x, float z, CityCrowdVisitorSpec source, float side)
        {
            X = x;
            Z = z;
            Yaw = source.Yaw;
            Scale = source.Scale;
            Phase = source.Phase;
            Variation = source.Variation;
            PartingSide = side;
        }

        private CityCrowdVisitorSpec(float x, float z, CityCrowdVisitorSpec source)
        {
            X = x;
            Z = z;
            Yaw = source.Yaw;
            Scale = source.Scale;
            Phase = source.Phase;
            Variation = source.Variation;
            PartingSide = source.PartingSide;
        }

        public CityCrowdVisitorSpec(float x, float z, float yaw, int seed)
        {
            X = x;
            Z = z;
            PartingSide = x < 0f ? -1f : 1f;
            Yaw = yaw;
            Scale = 1.02f + CityCrowdVariation.Unit(seed, 3) * 0.11f;
            Phase = CityCrowdVariation.Unit(seed, 4) * 6.283185f;
            Variation = (int)(CityCrowdVariation.Unit(seed, 5) * 1000f);
        }
    }
}
