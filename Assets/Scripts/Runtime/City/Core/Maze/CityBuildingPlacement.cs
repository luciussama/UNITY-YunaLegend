namespace YunaLegend.City.Core
{
    public sealed class CityBuildingPlacement
    {
        public string Id { get; }
        public CityBuildingKind Kind { get; }
        public string ResourceSlug { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float Scale { get; }
        public float Height { get; }
        public float YawDegrees { get; }
        public CityDistrict District { get; }

        public CityBuildingPlacement(
            string id,
            CityBuildingKind kind,
            string resourceSlug,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float scale,
            float height,
            float yawDegrees,
            CityDistrict district)
        {
            Id = id;
            Kind = kind;
            ResourceSlug = resourceSlug;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Scale = scale;
            Height = height;
            YawDegrees = yawDegrees;
            District = district;
        }
    }
}
