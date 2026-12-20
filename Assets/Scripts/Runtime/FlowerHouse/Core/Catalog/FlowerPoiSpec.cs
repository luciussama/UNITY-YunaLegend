namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Pure data descriptor for a flower pot or botanical bed that fascinates Yuna.
    /// </summary>
    public readonly struct FlowerPoiSpec
    {
        public string Id { get; }
        public float X { get; }
        public float Z { get; }
        public float StandRadius { get; }
        public float DistractionRadius { get; }
        public FlowerRarity Rarity { get; }

        // Rodada B (insetinhos cômicos): flores com moradores que saem
        // zumbindo atrás da Yuna se ela admirar por tempo demais. No Easy
        // a marcação é ignorada (insetos nunca saem).
        public bool HasInsects { get; }

        public FlowerPoiSpec(
            string id,
            float x,
            float z,
            FlowerRarity rarity,
            float standRadius = 1.05f,
            float distractionRadius = 0f,
            bool hasInsects = false)
        {
            Id = id;
            X = x;
            Z = z;
            Rarity = rarity;
            HasInsects = hasInsects;
            StandRadius = standRadius;
            DistractionRadius = distractionRadius > 0f
                ? distractionRadius
                : (rarity == FlowerRarity.Rare ? 2.65f : (rarity == FlowerRarity.Exotic ? 1.85f : 1.35f));
        }
    }
}
