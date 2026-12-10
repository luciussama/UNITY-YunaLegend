namespace YunaLegend.City.Core
{
    public readonly struct CityWaypoint
    {
        public float X { get; }
        public float Z { get; }
        public CityDistrict District { get; }

        public CityWaypoint(float x, float z, CityDistrict district)
        {
            X = x;
            Z = z;
            District = district;
        }
    }
}
