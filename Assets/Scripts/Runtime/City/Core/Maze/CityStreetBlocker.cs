namespace YunaLegend.City.Core
{
    /// <summary>
    /// Diegetic urban obstacle (vintage car, flower cart, bustling crowd, street crates) that physically
    /// blocks a street passage. Only blockers on the true route (ClearsWithEarmuffs == true) smoothly
    /// yield/slide aside when Yuna activates her "Fome de ouvido"; decoy paths remain blocked!
    /// </summary>
    public sealed class CityStreetBlocker
    {
        public string Id { get; }
        public CityBlockerKind Kind { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float YawDegrees { get; }
        public bool ClearsWithEarmuffs { get; }
        public float SlideOffsetX { get; }
        public float SlideOffsetZ { get; }
        public CityDistrict District { get; }

        public CityStreetBlocker(
            string id,
            CityBlockerKind kind,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float yawDegrees,
            bool clearsWithEarmuffs,
            float slideOffsetX,
            float slideOffsetZ,
            CityDistrict district)
        {
            Id = id;
            Kind = kind;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            YawDegrees = yawDegrees;
            ClearsWithEarmuffs = clearsWithEarmuffs;
            SlideOffsetX = slideOffsetX;
            SlideOffsetZ = slideOffsetZ;
            District = district;
        }
    }
}
