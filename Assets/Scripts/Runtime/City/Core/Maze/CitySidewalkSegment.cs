namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure descriptor for a raised warm brick/flagstone sidewalk segment marking where Yuna walks.
    /// </summary>
    public sealed class CitySidewalkSegment
    {
        public string Id { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float Width { get; }
        public float Depth { get; }
        public CityDistrict District { get; }

        public CitySidewalkSegment(
            string id,
            float centerX,
            float centerZ,
            float width,
            float depth,
            CityDistrict district)
        {
            Id = id;
            CenterX = centerX;
            CenterZ = centerZ;
            Width = width;
            Depth = depth;
            District = district;
        }

        public bool Contains(float x, float z)
        {
            float hw = Width * 0.5f;
            float hd = Depth * 0.5f;
            return x >= (CenterX - hw) && x <= (CenterX + hw)
                && z >= (CenterZ - hd) && z <= (CenterZ + hd);
        }
    }
}
