namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure descriptor for a decorative European sidewalk prop placed along sidewalk edges.
    /// </summary>
    public sealed class CityStreetPropPlacement
    {
        public string Id { get; }
        public CityStreetPropKind Kind { get; }
        public float X { get; }
        public float Z { get; }
        public float YawDegrees { get; }
        public CityDistrict District { get; }

        public CityStreetPropPlacement(
            string id,
            CityStreetPropKind kind,
            float x,
            float z,
            float yawDegrees,
            CityDistrict district)
        {
            Id = id;
            Kind = kind;
            X = x;
            Z = z;
            YawDegrees = yawDegrees;
            District = district;
        }
    }
}
