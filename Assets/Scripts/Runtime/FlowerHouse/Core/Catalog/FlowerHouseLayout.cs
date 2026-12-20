using System.Collections.Generic;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Full spatial layout of "A Casa de Flores" (~60% of the City stage footprint: 26m x 36m).
    /// Obstacles and flower POIs are aligned 1:1 with the integrated hand-painted 2D conservatory map
    /// (extending casa2_flower_house.png) with baked directional lantern shadows.
    /// </summary>
    public sealed class FlowerHouseLayout
    {
        public const float DefaultMinX = -12.6f;
        public const float DefaultMaxX = 12.6f;
        public const float DefaultMinZ = 1.2f;
        public const float DefaultMaxZ = 28.15f;

        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }

        public float GirlStartX { get; }
        public float GirlStartZ { get; }
        public float FairyStartX { get; }
        public float FairyStartZ { get; }
        public float FairyStartY { get; }

        public float ExitX { get; }
        public float ExitZ { get; }
        public float ExitRadius { get; }

        public IReadOnlyList<FlowerPoiSpec> FlowerPois { get; }
        public IReadOnlyList<FlowerHouseObstacleSpec> Obstacles { get; }

        public FlowerHouseLayout(
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float girlStartX,
            float girlStartZ,
            float fairyStartX,
            float fairyStartZ,
            float fairyStartY,
            float exitX,
            float exitZ,
            float exitRadius,
            IReadOnlyList<FlowerPoiSpec> flowerPois,
            IReadOnlyList<FlowerHouseObstacleSpec> obstacles)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            GirlStartX = girlStartX;
            GirlStartZ = girlStartZ;
            FairyStartX = fairyStartX;
            FairyStartZ = fairyStartZ;
            FairyStartY = fairyStartY;
            ExitX = exitX;
            ExitZ = exitZ;
            ExitRadius = exitRadius;
            FlowerPois = flowerPois;
            Obstacles = obstacles;
        }

        public static FlowerHouseLayout CreateDefault()
        {
            // Furniture & planter colliders measured pixel-exact on flower_house_map_2d.png
            // (mapped onto world X in [-15.6, +15.6], Z in [-3.0, +39.4]).
            // Low tables/planters (BlocksFairyFlight = false) let Nanda glide freely over them while Yuna walks around!
            var obstacles = new List<FlowerHouseObstacleSpec>
            {
                // South Wing — Left & Right potting benches + terraced flower stands
                new FlowerHouseObstacleSpec("bench_south_w", -11.4f,  5.7f, 2.7f, 5.7f, 1.15f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("bench_south_e",  11.4f,  5.7f, 2.7f, 5.7f, 1.15f, blocksFairyFlight: false),

                // Side wall pilasters & side flowerbeds framing the conservatory walls
                new FlowerHouseObstacleSpec("pilaster_mid_w",    -13.8f, 15.8f, 1.8f, 4.4f, 3.2f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("pilaster_mid_e",     13.8f, 15.8f, 1.8f, 4.4f, 3.2f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("wall_beds_north_w", -12.6f, 24.4f, 2.5f, 4.3f, 1.4f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("wall_beds_north_e",  12.6f, 24.4f, 2.5f, 4.3f, 1.4f, blocksFairyFlight: false),

                // Central Atrium — Octagonal wooden planter island (trimmed slightly for beveled corners so aisles stay wide)
                new FlowerHouseObstacleSpec("central_octagonal_island", 0.0f, 16.45f, 4.95f, 3.55f, 1.10f, blocksFairyFlight: false),

                // North Gallery — Upper-Left & Upper-Right orchid tables (aligned to table legs with clear 2.2m aisle)
                new FlowerHouseObstacleSpec("orchid_table_w", -6.9f, 24.1f, 2.45f, 1.85f, 1.10f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("orchid_table_e",  6.9f, 24.1f, 2.45f, 1.85f, 1.10f, blocksFairyFlight: false),

                // North Back-Wall benches flanking the real painted double door (X in [+-2.6, +-11.8], Z in [27.0, 31.4])
                new FlowerHouseObstacleSpec("back_bench_w", -7.2f, 29.2f, 4.6f, 2.2f, 1.25f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("back_bench_e",  7.2f, 29.2f, 4.6f, 2.2f, 1.25f, blocksFairyFlight: false)
            };

            // Interactive flower POIs placed cleanly on the walkable wood/cobblestone floor just outside obstacle borders.
            var pois = new List<FlowerPoiSpec>
            {
                // South Entrance Wing (hydrangeas, marigolds, lavender along the lower benches)
                new FlowerPoiSpec("poi_entry_hydrangea_w", -7.8f,  5.0f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_marigold_e",   7.8f,  5.0f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_lavender_w",  -7.8f,  9.8f, FlowerRarity.Exotic, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_herb_e",       7.8f,  9.8f, FlowerRarity.Common, standRadius: 1.25f),

                // Central Atrium — Surrounding the octagonal planter island & its central Rare Lunar Orchid!
                new FlowerPoiSpec("poi_island_rare_south",  0.0f, 11.4f, FlowerRarity.Rare,   standRadius: 1.35f, distractionRadius: 2.4f),
                new FlowerPoiSpec("poi_island_fern_w",     -6.6f, 16.4f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_island_lily_e",      6.6f, 16.4f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_island_rare_north",  0.0f, 21.4f, FlowerRarity.Rare,   standRadius: 1.35f, distractionRadius: 2.4f),

                // North Orchid Gallery — The two glowing candlelit orchid tables.
                // Rodada B (temporário): as raras da galeria guardam os
                // insetinhos cômicos enquanto o jardim novo não chega — a
                // galeria é o "meio para o fim" do mapa atual. Com a arte
                // do jardim, os insetos migram para as raras dos canteiros
                // em arco e do mirante (desenho da Rodada B).
                new FlowerPoiSpec("poi_gallery_rare_w",    -3.2f, 23.9f, FlowerRarity.Rare,   standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_gallery_rare_e",     3.2f, 23.9f, FlowerRarity.Rare,   standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),

                // Near the Exit — Final fragrant flower shelves flanking the real painted double door
                new FlowerPoiSpec("poi_exit_shelf_w",      -3.2f, 26.5f, FlowerRarity.Exotic, standRadius: 1.25f),
                new FlowerPoiSpec("poi_exit_shelf_e",       3.2f, 26.5f, FlowerRarity.Exotic, standRadius: 1.25f)
            };

            return new FlowerHouseLayout(
                DefaultMinX,
                DefaultMaxX,
                DefaultMinZ,
                DefaultMaxZ,
                girlStartX: 0.0f,
                girlStartZ: 3.4f,
                fairyStartX: 0.0f,
                fairyStartZ: 6.2f,
                fairyStartY: 1.7f,
                exitX: 0.0f,
                exitZ: 27.9f,
                exitRadius: 1.65f,
                flowerPois: pois,
                obstacles: obstacles);
        }
    }
}
