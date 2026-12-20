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

        /// <summary>
        /// Limite anti-mato (2026-12-20): obstáculo de vegetação
        /// pintada (canteiro, sebe, vaso, planta de móvel). O AABB já
        /// nasce expandido +0,5 m além da folhagem pintada (margem
        /// assada nos números do layout, medida na arte), de modo que
        /// o centro da Yuna — mantido a um raio sólido da borda — nunca
        /// coloca o sprite sobre folhagem. A marca existe para os
        /// testes de varredura provarem o limite só sobre vegetação.
        /// </summary>
        public bool IsVegetation { get; }

        public FlowerHouseObstacleSpec(
            string id,
            float centerX,
            float centerZ,
            float halfWidth,
            float halfDepth,
            float height,
            bool blocksFairyFlight = false,
            bool isVegetation = false)
        {
            Id = id;
            CenterX = centerX;
            CenterZ = centerZ;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Height = height;
            BlocksFairyFlight = blocksFairyFlight;
            IsVegetation = isVegetation;
        }
    }
}
