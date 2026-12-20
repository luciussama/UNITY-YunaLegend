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

                // Rodada B garden (flower_house_garden_2d.png, painel Z 28–75).
                // Correção de colisão (playtest 2026-12-20): a Yuna andava
                // sobre os canteiros pintados; os AABBs abaixo foram
                // medidos na arte (X=(fx-0.5)*31.2, Z=28+(1-fy)*47) e
                // cobrem fonte, canteiros em arco, bancadas, canteiros do
                // portão, vasos do terraço e postes de lanterna. Os
                // corredores que sobram são o caminho central (X 0), o
                // vão sul entre terraço e arco (Z 43.3) e os corredores
                // externos (X ±11.7) entre móveis e muros.
                // Central fountain with water lilies — AABB na borda
                // pintada da bacia (raio horizontal medido 4.31 m; com o
                // raio da Yuna o empurrão cobre a borda).
                new FlowerHouseObstacleSpec("garden_fountain", 0.0f, 50.6f, 4.1f, 4.1f, 0.85f, blocksFairyFlight: false),

                // Curved beds wrapping the fountain, split south/north so
                // the AABBs follow the painted arc without closing the
                // outer corridors (X ±9.3) or the south gap (Z 43.3).
                // A borda interna fica em X ±5.4: cobre o miolo denso da
                // folhagem e deixa uma franja estreita junto à borda da
                // fonte transitável — sem ela, os AABBs expandidos de
                // fonte, canteiro e poste se sobrepunham e formavam um
                // bolso sem saída no movimento puro.
                new FlowerHouseObstacleSpec("garden_bed_south_w", -7.1f, 47.0f, 1.7f, 3.0f, 0.7f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_bed_south_e",  7.1f, 47.0f, 1.7f, 3.0f, 0.7f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_bed_north_w", -7.1f, 55.0f, 1.7f, 3.2f, 0.7f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_bed_north_e",  7.1f, 55.0f, 1.7f, 3.2f, 0.7f, blocksFairyFlight: false),

                // Painted lantern posts south of the fountain (measured
                // at fx 0.372/0.633, fy 0.600/0.602) and the small candle
                // stumps at the inner ends of the gate beds (fx
                // 0.406/0.591, fy 0.282/0.280).
                new FlowerHouseObstacleSpec("garden_lantern_south_w", -4.1f, 46.7f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_lantern_south_e",  4.1f, 46.7f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_candle_north_w", -2.9f, 61.8f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_candle_north_e",  2.9f, 61.8f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),

                // Orchid benches of the mirante at their painted size
                // (bbox fx 0.145–0.360 / 0.640–0.855), flanking the path
                new FlowerHouseObstacleSpec("garden_bench_w", -7.7f, 60.3f, 3.4f, 2.6f, 1.10f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_bench_e",  7.7f, 60.3f, 3.4f, 2.6f, 1.10f, blocksFairyFlight: false),

                // Semicircular flower beds behind the benches, closing
                // the sides of the trellis-gate path (central gap X ±1.6)
                new FlowerHouseObstacleSpec("garden_gate_bed_w", -5.9f, 63.2f, 4.3f, 2.4f, 0.7f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_gate_bed_e",  5.9f, 63.2f, 4.3f, 2.4f, 0.7f, blocksFairyFlight: false),

                // Terrace corner pots (bottom corners of the panel) and
                // the flower clusters flanking the central path
                new FlowerHouseObstacleSpec("garden_terrace_pots_w", -11.7f, 32.8f, 1.9f, 3.4f, 0.8f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_terrace_pots_e",  11.7f, 32.8f, 1.9f, 3.4f, 0.8f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_terrace_bed_w", -8.4f, 40.5f, 2.7f, 2.1f, 0.8f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_terrace_bed_e",  8.4f, 40.5f, 2.7f, 2.1f, 0.8f, blocksFairyFlight: false),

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

                // Rodada B garden — POIs na borda do caminho, ao lado dos
                // canteiros/móveis pintados (correção de colisão
                // 2026-12-20): o centro de cada POI fica fora de todo
                // AABB expandido pelo raio da Yuna e sempre existe um
                // ponto de stand alcançável no caminho.
                // Terrace flower clusters flanking the central path
                new FlowerPoiSpec("poi_garden_terrace_w", -7.8f, 37.6f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_garden_terrace_e",  7.8f, 37.6f, FlowerRarity.Common, standRadius: 1.25f),

                // Curved beds around the fountain (south arc) — stand on
                // the outer corridor beside the beds
                new FlowerPoiSpec("poi_garden_arc_south_w", -9.3f, 45.9f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_garden_arc_south_e",  9.3f, 45.9f, FlowerRarity.Exotic, standRadius: 1.30f),

                // Curved beds around the fountain (north arc) — rare
                // orchids with comic insect residents
                new FlowerPoiSpec("poi_garden_arc_north_w", -9.3f, 54.3f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.4f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_arc_north_e",  9.3f, 54.3f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.4f, hasInsects: true),

                // Mirante orchid benches before the trellis gate — rare,
                // with comic insect residents; stand at the south-east /
                // south-west corner of each bench, on the outer corridor
                // (o ponto (±6.2, 57.2) cairia sobre o canteiro norte).
                new FlowerPoiSpec("poi_garden_bench_w", -9.6f, 56.8f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_bench_e",  9.6f, 56.8f, FlowerRarity.Rare, standRadius: 1.30f, distractionRadius: 2.2f, hasInsects: true)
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
