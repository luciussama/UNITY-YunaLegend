namespace YunaLegend.City.Core
{
    public sealed class CityPedestrianState
    {
        public string Id { get; }
        public float X { get; set; }
        public float Z { get; set; }
        public float FacingX { get; set; }
        public float FacingZ { get; set; }
        public float NoiseRadius { get; }
        public float CurrentNoiseLevel { get; set; }
        public bool IsCalmed { get; set; }
        public float WalkPhase { get; set; }

        public CityPedestrianState(string id, float x, float z, float noiseRadius)
        {
            Id = id;
            X = x;
            Z = z;
            NoiseRadius = noiseRadius;
            FacingZ = 1f;
        }
    }
}
