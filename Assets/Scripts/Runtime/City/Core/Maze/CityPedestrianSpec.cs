namespace YunaLegend.City.Core
{
    public sealed class CityPedestrianSpec
    {
        public string Id { get; }
        public float StartX { get; }
        public float StartZ { get; }
        public float EndX { get; }
        public float EndZ { get; }
        public float Speed { get; }
        public float NoiseRadius { get; }
        public float NoiseIntensity { get; }
        public float PhaseOffset { get; }
        public CityDistrict District { get; }

        public CityPedestrianSpec(
            string id,
            float startX,
            float startZ,
            float endX,
            float endZ,
            float speed,
            float noiseRadius,
            float noiseIntensity,
            float phaseOffset,
            CityDistrict district)
        {
            Id = id;
            StartX = startX;
            StartZ = startZ;
            EndX = endX;
            EndZ = endZ;
            Speed = speed;
            NoiseRadius = noiseRadius;
            NoiseIntensity = noiseIntensity;
            PhaseOffset = phaseOffset;
            District = district;
        }
    }
}
