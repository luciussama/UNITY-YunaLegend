using System.Collections.Generic;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Full spatial layout of "A Casa de Flores": the hand-painted 2D
    /// conservatory map (Z 1.2–28.15) plus the Rodada B garden panel
    /// (flower_house_garden_2d.png, arte aprovada por Sérgio em
    /// 2026-12-20) extending north to the trellis gate. Obstacles and
    /// flower POIs are aligned 1:1 with the painted maps.
    /// </summary>
    public sealed class FlowerHouseLayout
    {
        public const float DefaultMinX = -12.6f;
        public const float DefaultMaxX = 12.6f;
        public const float DefaultMinZ = 1.2f;
        public const float DefaultMaxZ = 72.5f;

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

                // North Back-Wall benches flanking the real painted double door (X in [+-2.6, +-11.8], Z in [27.0, 31.4]).
                // Rodada B: the old door is now the passage into the garden — the gap between the benches stays open.
                new FlowerHouseObstacleSpec("back_bench_w", -7.2f, 29.2f, 4.6f, 2.2f, 1.25f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("back_bench_e",  7.2f, 29.2f, 4.6f, 2.2f, 1.25f, blocksFairyFlight: false),

                // Rodada B garden (flower_house_garden_2d.png, painel Z 28–75):
                // central fountain with water lilies — low obstacle, Nanda
                // glides over it while Yuna walks around the stone ring.
                new FlowerHouseObstacleSpec("garden_fountain", 0.0f, 50.6f, 3.8f, 3.8f, 0.85f, blocksFairyFlight: false),

                // Orchid benches of the mirante, flanking the trellis path
                new FlowerHouseObstacleSpec("garden_bench_w", -9.4f, 60.0f, 2.6f, 1.6f, 1.10f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_bench_e",  9.4f, 60.0f, 2.6f, 1.6f, 1.10f, blocksFairyFlight: false),

                // Low stone side walls with vines closing the garden sides
                new FlowerHouseObstacleSpec("garden_wall_w", -13.5f, 49.0f, 1.2f, 21.0f, 2.6f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("garden_wall_e",  13.5f, 49.0f, 1.2f, 21.0f, 2.6f, blocksFairyFlight: true)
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
                // Rodada B: as raras da galeria guardam insetinhos cômicos
                // (o "meio para o fim" da fase), junto com as raras do jardim.
                new FlowerPoiSpec("poi_gallery_rare_w",    -3.2f, 23.9f, FlowerRarity.Rare,   standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_gallery_rare_e",     3.2f, 23.9f, FlowerRarity.Rare,   standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),

                // Fragrant flower shelves flanking the real painted double door
                // (now the passage into the garden)
                new FlowerPoiSpec("poi_exit_shelf_w",      -3.2f, 26.5f, FlowerRarity.Exotic, standRadius: 1.25f),
                new FlowerPoiSpec("poi_exit_shelf_e",       3.2f, 26.5f, FlowerRarity.Exotic, standRadius: 1.25f),

                // Rodada B garden — Terrace planters just past the old door
                new FlowerPoiSpec("poi_garden_terrace_w", -10.9f, 37.4f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_garden_terrace_e",  10.9f, 37.4f, FlowerRarity.Common, standRadius: 1.25f),

                // Curved beds around the fountain (south arc)
                new FlowerPoiSpec("poi_garden_arc_south_w", -6.2f, 45.9f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_garden_arc_south_e",  6.2f, 45.9f, FlowerRarity.Exotic, standRadius: 1.30f),

                // Curved beds around the fountain (north arc) — rare
                // orchids with comic insect residents
                new FlowerPoiSpec("poi_garden_arc_north_w", -6.2f, 54.3f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.4f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_arc_north_e",  6.2f, 54.3f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.4f, hasInsects: true),

                // Mirante orchid benches before the trellis gate — rare,
                // with comic insect residents
                new FlowerPoiSpec("poi_garden_bench_w", -7.5f, 58.5f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_bench_e",  7.5f, 58.5f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true)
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
                // Rodada B: saída definitiva no portão de treliça do
                // jardim; o portão de flores (2/3 do total) vira 14/20.
                exitX: 0.0f,
                exitZ: 70.0f,
                exitRadius: 1.65f,
                flowerPois: pois,
                obstacles: obstacles);
        }
    }
}
