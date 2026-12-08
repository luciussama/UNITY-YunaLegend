namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure descriptor for a sensory noise wall that physically blocks a maze passage
    /// when Yuna is NOT wearing her "Fome de ouvido", and opens/dissolves when active.
    /// </summary>
    public sealed class CityNoiseBarrier
    {
        public string Id { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float Height { get; }
        public CityDistrict District { get; }

        public CityNoiseBarrier(
            string id,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float height,
            CityDistrict district)
        {
            Id = id;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Height = height;
            District = district;
        }
    }
}
