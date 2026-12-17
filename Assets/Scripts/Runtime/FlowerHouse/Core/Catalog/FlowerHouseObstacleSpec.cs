namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Physical conservatory obstacle (wooden potting table, shelf, planter island, or wall pillar).
    /// Low furniture blocks Yuna's ground NavMesh while allowing Nanda to fly freely overhead.
    /// </summary>
    public readonly struct FlowerHouseObstacleSpec
    {
        public string Id { get; }
        public float CenterX { get; }
        public float CenterZ { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float Height { get; }
        public bool BlocksFairyFlight { get; }

        public FlowerHouseObstacleSpec(
            string id,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float height,
            bool blocksFairyFlight = false)
        {
            Id = id;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Height = height;
            BlocksFairyFlight = blocksFairyFlight;
        }
    }
}
