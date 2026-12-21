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
            // Limite anti-mato (playtest 2026-12-20: "a Yuna está
            // entrando dentro de plantas, sumindo dentro das plantas").
            // Todo AABB de vegetação = caixa da folhagem pintada
            // (medida nas artes por máscara de cor: verde + flores
            // roxas/rosas/azuis) expandida +0,5 m em todos os lados;
            // com o raio sólido da Yuna (0,44) o sprite fica sempre
            // >= 0,5 m fora da folhagem — ela anda só sobre pedra/
            // madeira. A franja transitável entre fonte e canteiros
            // fechou: a borda interna dos arcos encosta na bacia
            // (X ±4.35 vs bacia ±4.31). A travessia norte-sul do
            // jardim é pelo anel de pedra ao redor dos canteiros
            // (segmentos por banda de Z seguindo a borda pintada, com
            // transições escalonadas para não selar os cantos) e pelos
            // slots ao lado dos bancos do mirante (pedra pintada de
            // ~1,1 m: ali a margem é a do raio, sem os +0,5, senão o
            // slot fecha e o norte fica inalcançável). Stands dos POIs
            // 100% sobre pedra: centro >= 1,3 m de qualquer borda de
            // vegetação e disco de stand fora dos AABBs expandidos
            // pelo raio sólido (provado em teste). Casa: mesma margem
            // onde a arte mostra folhagem além dos AABBs antigos
            // (ilha, mesas de orquídea, bancadas sul, canteiros de
            // parede norte, prateleiras da porta); pilastras são
            // pedra sem vegetação e não mudaram.
            var obstacles = new List<FlowerHouseObstacleSpec>
            {
                // South Wing — potting benches com plantas (folhagem
                // pintada X ±[10.7, 14.5] dentro do móvel; AABB =
                // móvel + 0,5)
                new FlowerHouseObstacleSpec("bench_south_w", -11.65f, 5.7f, 2.95f, 6.2f, 1.15f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("bench_south_e",  11.65f, 5.7f, 2.95f, 6.2f, 1.15f, blocksFairyFlight: false, isVegetation: true),

                // Side wall pilasters (pedra, sem vegetação) & side flowerbeds
                new FlowerHouseObstacleSpec("pilaster_mid_w",    -13.8f, 15.8f, 1.8f, 4.4f, 3.2f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("pilaster_mid_e",     13.8f, 15.8f, 1.8f, 4.4f, 3.2f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("wall_beds_north_w", -12.6f, 23.85f, 2.5f, 4.85f, 1.4f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("wall_beds_north_e",  12.6f, 23.85f, 2.5f, 4.85f, 1.4f, blocksFairyFlight: false, isVegetation: true),

                // Central Atrium — ilha octogonal: folhagem pintada
                // X ±5.17, Z [13.38, 20.02] + 0,5
                new FlowerHouseObstacleSpec("central_octagonal_island", 0.0f, 16.7f, 5.67f, 3.82f, 1.10f, blocksFairyFlight: false, isVegetation: true),

                // North Gallery — mesas de orquídea: móvel + plantas
                // com margem (a borda sul é a do móvel: a folhagem
                // começa 2,3 m ao norte dela e o vão ilha↔mesas
                // pintado é de 1,23 m)
                new FlowerHouseObstacleSpec("orchid_table_w", -7.15f, 24.35f, 2.7f, 2.1f, 1.10f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("orchid_table_e",  7.15f, 24.35f, 2.7f, 2.1f, 1.10f, blocksFairyFlight: false, isVegetation: true),

                // Bancadas/prateleiras da porta antiga (passagem ao
                // jardim): folhagem das prateleiras pintada a partir
                // de Z 25.9; ao norte de Z 28.5 o painel do jardim
                // cobre a pintura da casa e quem manda é a arte nova
                new FlowerHouseObstacleSpec("back_bench_w", -7.2f, 27.2f, 4.6f, 1.3f, 1.25f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("back_bench_e",  7.2f, 27.2f, 4.6f, 1.3f, 1.25f, blocksFairyFlight: false, isVegetation: true),

                // Postes do arco de transição casa/jardim (arte
                // aprovada por Sérgio em 2026-12-20): o billboard do
                // pórtico tem 8,0 m de largura em (0, 29.3) e os
                // postes pintados medem, na textura 2096x1152,
                // centros em ~27,5% e ~70,5% da largura (núcleos de
                // madeira medidos por máscara de cor) — daí os
                // centros em ±1,75 e half 0,42 (largura pintada do
                // poste ~0,8 m). A passagem central entre as faces
                // internas fica com ~2,66 m livres (1,94 m após a
                // erosão do bake): a rota da porta (0,31) e os stands
                // das prateleiras (±1,2, 27.8) não são bloqueados.
                // Madeira/pedra, sem vegetação: fora do limite
                // anti-mato. A fada passa por cima/entre as vigas.
                new FlowerHouseObstacleSpec("arch_post_w", -1.75f, 29.3f, 0.42f, 0.45f, 2.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("arch_post_e",  1.75f, 29.3f, 0.42f, 0.45f, 2.6f, blocksFairyFlight: false),

                // Jardim (flower_house_garden_2d.png, painel Z 28–75)
                // Fonte central: bacia pintada é um círculo de raio
                // 4,31 — AABB assimétrico em 3 caixas que cobrem o
                // círculo inteiro (caixa central de borda a borda do
                // círculo; caixas laterais recuadas para Z >= 47,3).
                // O quadrado único anterior (half 4,1) fechava os
                // cantos SW/SE da bacia sobre a pedra pintada e
                // formava, com os postes e os arcos s3/s2, o bolso
                // onde a navegação runtime prendia a Yuna no vão sul
                // (playtest 2026-12-20). A união das 3 caixas cobre o
                // círculo inteiro (provado em teste), então ela nunca
                // pisa na bacia; os cantos de pedra ao redor ficam
                // livres.
                new FlowerHouseObstacleSpec("garden_fountain",   0.0f, 50.6f, 2.6f, 4.31f, 0.85f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_fountain_e", 3.45f, 50.6f, 0.86f, 3.3f, 0.85f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_fountain_w", -3.45f, 50.6f, 0.86f, 3.3f, 0.85f, blocksFairyFlight: false),

                // Muros laterais de pedra com trepadeiras (a folhagem
                // da parede fica dentro do AABB do muro)
                new FlowerHouseObstacleSpec("garden_wall_w", -13.5f, 49.0f, 1.2f, 21.0f, 2.6f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("garden_wall_e",  13.5f, 49.0f, 1.2f, 21.0f, 2.6f, blocksFairyFlight: true),

                // Postes de lanterna ao sul da fonte e velas ao norte.
                // A base pintada do poste mede ~0,64 m: half 0,32 (o
                // 0,45 anterior inflava o poste até quase encostar na
                // bacia e no arco, fechando o canto do vão sul).
                new FlowerHouseObstacleSpec("garden_lantern_south_w", -4.1f, 46.7f, 0.32f, 0.32f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_lantern_south_e",  4.1f, 46.7f, 0.32f, 0.32f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_candle_north_w", -2.9f, 61.8f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_candle_north_e",  2.9f, 61.8f, 0.45f, 0.45f, 1.3f, blocksFairyFlight: false),

                // Bancadas de orquídeas do mirante (móvel + plantas;
                // a borda externa é a pintada, sem +0,5: é o slot de
                // pedra ao lado do banco, ver nota do limite)
                new FlowerHouseObstacleSpec("garden_bench_w", -7.45f, 60.3f, 3.55f, 3.1f, 1.10f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_bench_e",  7.45f, 60.3f, 3.55f, 3.1f, 1.10f, blocksFairyFlight: false, isVegetation: true),

                // Canteiros semicirculares do portão (folhagem
                // pintada X ±[3.03, 11.46], Z [60.05, 68.02] + 0,5;
                // borda externa sem margem pelo slot do banco)
                new FlowerHouseObstacleSpec("garden_gate_bed_w", -6.94f, 64.095f, 4.26f, 4.425f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_gate_bed_e",  6.94f, 64.095f, 4.26f, 4.425f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Sebes junto aos muros ao norte (folhagem pintada a
                // partir de X ±12.48; borda interna sem margem pelo
                // slot do banco)
                new FlowerHouseObstacleSpec("garden_hedge_north_w", -14.28f, 65.25f, 1.8f, 8.25f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_north_e",  14.28f, 65.25f, 1.8f, 8.25f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Postes da treliça do portão (as vinhas pendem acima
                // da Yuna; no chão só os postes colidem)
                new FlowerHouseObstacleSpec("garden_gate_post_w", -2.65f, 69.5f, 0.5f, 1.0f, 2.2f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("garden_gate_post_e",  2.65f, 69.5f, 0.5f, 1.0f, 2.2f, blocksFairyFlight: true),

                // Terraço: aglomerados de flores flanqueando o caminho
                // central (folhagem pintada X ±[2.77, 11.46],
                // Z [33.92, 40.28] + 0,5) e o lóbulo norte junto ao
                // arco (pintada X ±[8.43, 11.96], Z [41.65, 44.52] + 0,5)
                new FlowerHouseObstacleSpec("garden_terrace_cluster_w", -7.115f, 37.1f, 4.845f, 3.68f, 0.8f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_terrace_cluster_e",  7.115f, 37.1f, 4.845f, 3.68f, 0.8f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_terrace_lobe_w", -10.195f, 43.085f, 2.265f, 1.935f, 0.8f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_terrace_lobe_e",  10.195f, 43.085f, 2.265f, 1.935f, 0.8f, blocksFairyFlight: false, isVegetation: true),

                // Vasos dos cantos do terraço (pintada X ±[10.5, 15.58],
                // Z [31.49, 37.17] + 0,5)
                new FlowerHouseObstacleSpec("garden_terrace_pots_w", -13.04f, 34.33f, 3.04f, 3.34f, 0.8f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_terrace_pots_e",  13.04f, 34.33f, 3.04f, 3.34f, 0.8f, blocksFairyFlight: false, isVegetation: true),

                // Canteiros em arco ao redor da fonte, em segmentos por
                // banda de Z: borda interna ±4.35 (franja fechada,
                // encostando na bacia) e borda externa = folhagem
                // pintada da banda + 0,5. As transições de banda são
                // escalonadas contra as das sebes para o anel de pedra
                // entre canteiro e sebe nunca selar nos cantos.
                new FlowerHouseObstacleSpec("garden_arc_e_s1", 4.825f, 42.04f, 0.475f, 0.96f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s2", 5.475f, 44.6f, 1.125f, 1.6f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s3", 6.025f, 46.95f, 1.675f, 0.75f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s4", 6.775f, 48.7f, 2.425f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s5", 6.925f, 50.55f, 2.575f, 0.85f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s6", 6.625f, 52.0f, 2.275f, 0.6f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s7", 6.325f, 54.1f, 1.975f, 1.5f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s8", 7.425f, 56.6f, 3.075f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_e_s9", 7.725f, 58.55f, 3.375f, 0.95f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s1", -5.475f, 44.485f, 1.125f, 1.715f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s2", -6.025f, 46.95f, 1.675f, 0.75f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s3", -6.775f, 48.7f, 2.425f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s4", -6.925f, 50.55f, 2.575f, 0.85f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s5", -6.625f, 52.0f, 2.275f, 0.6f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s6", -6.325f, 54.1f, 1.975f, 1.5f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s7", -7.425f, 56.6f, 3.075f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_arc_w_s8", -7.725f, 58.55f, 3.375f, 0.95f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Sebes junto aos muros do jardim, em segmentos: borda
                // interna = folhagem pintada da banda − 0,5 (o segmento
                // h5 é o bojo da sebe em Z 53–55, o pinch do anel)
                new FlowerHouseObstacleSpec("garden_hedge_e_h1", 11.99f, 42.4f, 4.09f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h2", 12.44f, 45.05f, 3.64f, 1.25f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h3", 13.19f, 47.3f, 2.89f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h4", 13.94f, 51.15f, 2.14f, 2.85f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h5", 12.74f, 54.1f, 3.34f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h6", 14.28f, 55.6f, 1.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h1", -11.99f, 42.4f, 4.09f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h2", -12.44f, 45.05f, 3.64f, 1.25f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h3", -13.19f, 47.3f, 2.89f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h4", -13.94f, 51.15f, 2.14f, 2.85f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h5", -12.74f, 54.1f, 3.34f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h6", -14.28f, 55.6f, 1.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true)
            };

            // POIs de flores com stands 100% sobre pedra/madeira
            // (limite anti-mato): centro >= 1,3 m de qualquer borda de
            // vegetação e disco de stand fora dos AABBs expandidos
            // pelo raio sólido — a Yuna admira ao lado das flores,
            // sempre visível, nunca dentro do mato.
            var pois = new List<FlowerPoiSpec>
            {
                // South Entrance Wing (hydrangeas, marigolds, lavender)
                new FlowerPoiSpec("poi_entry_hydrangea_w", -6.8f,  5.0f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_marigold_e",   6.8f,  5.0f, FlowerRarity.Common, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_lavender_w",  -6.8f,  9.8f, FlowerRarity.Exotic, standRadius: 1.25f),
                new FlowerPoiSpec("poi_entry_herb_e",       6.8f,  9.8f, FlowerRarity.Common, standRadius: 1.25f),

                // Central Atrium — ilha octogonal e sua Orquídea Lunar
                new FlowerPoiSpec("poi_island_rare_south",  0.0f, 10.4f, FlowerRarity.Rare,   standRadius: 1.35f, distractionRadius: 2.4f),
                new FlowerPoiSpec("poi_island_fern_w",     -7.6f, 16.4f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_island_lily_e",      7.6f, 16.4f, FlowerRarity.Exotic, standRadius: 1.30f),
                new FlowerPoiSpec("poi_island_rare_north",  0.0f, 22.5f, FlowerRarity.Rare,   standRadius: 1.35f, distractionRadius: 2.4f),

                // North Orchid Gallery — raras com insetinhos cômicos
                new FlowerPoiSpec("poi_gallery_rare_w",    -2.9f, 23.9f, FlowerRarity.Rare,   standRadius: 0.95f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_gallery_rare_e",     2.9f, 23.9f, FlowerRarity.Rare,   standRadius: 0.95f, distractionRadius: 2.2f, hasInsects: true),

                // Prateleiras da porta antiga (passagem ao jardim):
                // stands na soleira de pedra entre as prateleiras
                new FlowerPoiSpec("poi_exit_shelf_w",      -1.2f, 27.8f, FlowerRarity.Exotic, standRadius: 0.80f),
                new FlowerPoiSpec("poi_exit_shelf_e",       1.2f, 27.8f, FlowerRarity.Exotic, standRadius: 0.80f),

                // Jardim — terraço: stands na pedra ao sul dos
                // aglomerados
                new FlowerPoiSpec("poi_garden_terrace_w", -7.8f, 31.9f, FlowerRarity.Common, standRadius: 0.90f),
                new FlowerPoiSpec("poi_garden_terrace_e",  7.8f, 31.9f, FlowerRarity.Common, standRadius: 0.90f),

                // Arco sul da fonte: stands no vão sul de pedra, de
                // frente para os canteiros. Z 43,2 fica ao sul do
                // trajeto de travessia (Z 45,3): cruzando o vão ela
                // não cai no raio de admiração nem pula de volta
                // (o piso de progresso já passou de 43,2).
                new FlowerPoiSpec("poi_garden_arc_south_w", -2.6f, 43.2f, FlowerRarity.Exotic, standRadius: 0.85f),
                new FlowerPoiSpec("poi_garden_arc_south_e",  2.6f, 43.2f, FlowerRarity.Exotic, standRadius: 0.85f),

                // Arco norte da fonte: stands na pedra ao norte da
                // bacia, de frente para as orquídeas raras (insetinhos)
                new FlowerPoiSpec("poi_garden_arc_north_w", -2.9f, 55.8f, FlowerRarity.Rare, standRadius: 0.85f, distractionRadius: 2.4f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_arc_north_e",  2.9f, 55.8f, FlowerRarity.Rare, standRadius: 0.85f, distractionRadius: 2.4f, hasInsects: true),

                // Bancadas do mirante: stands na pedra central antes
                // do portão, de frente para as orquídeas (insetinhos)
                new FlowerPoiSpec("poi_garden_bench_w", -1.9f, 58.2f, FlowerRarity.Rare, standRadius: 1.05f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_bench_e",  1.9f, 58.2f, FlowerRarity.Rare, standRadius: 1.05f, distractionRadius: 2.2f, hasInsects: true)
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
