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

        // Selo norte dos corredores laterais (decisão de Sérgio,
        // 2026-12-21): corte MEDIDO na máscara da auditoria
        // (mask_mundo_classes.npy, grade 0,05 m), por componente,
        // no canal livre de cada slot — o último trecho contínuo
        // de CHÃO atravessando o canal some em Z 65,0 nos DOIS
        // lados. Ao norte do corte o slot é sebe/grama sem caminho
        // (e, de Z 68,6, o fundo ilustrado da treliça, cuja face
        // sul é SlotNorthSealMaxZ): inalcançável, sem exceção —
        // não há escada nem estrutura que justifique a subida.
        public const float SlotNorthSealCutZ = 65.0f;
        public const float SlotNorthSealMaxZ = 68.6f;

        // Passarelas horizontais do portão (aprovadas por Sérgio
        // em 2026-12-21 16:14; regra canônica 23): o par cruza o
        // canteiro do portão atrás dos bancos, do slot lateral à
        // espinha central de pedra. Geometria MEDIDA na máscara
        // da auditoria (mask_mundo_classes.npy, grade 0,05 m):
        //   - eixo Z = 64,6: é o mínimo que encosta (sem sobrepor)
        //     na face norte pintada dos bancos (Z 63,4) somado à
        //     meia-profundidade do tabuleiro (1,2); fica dentro da
        //     faixa de aterrissagem do relatório do selo
        //     ([63,5, 65,0], recomendada ≈64,0–64,5 para o eixo) e
        //     a faixa do tabuleiro [63,4, 65,8] cobre a faixa de
        //     pedra medida que atravessa o canal do slot
        //     (Z 64,25–64,75, 1,25–1,30 m contínuos; 86% CHÃO no
        //     oeste e 99,6% no leste na caixa da faixa);
        //   - extensão X: da face do muro (∓12,3) à praça da
        //     espinha (∓2,5) — a extremidade interna pousa sobre
        //     CHÃO medido da praça (fração de CHÃO 86% oeste /
        //     78% leste na caixa X ±[2,5, 3,35] × faixa do
        //     tabuleiro; o restante é respingo de OBJETO — pedras
        //     e base das velas —, não vegetação de canteiro);
        //   - vão sobre o canteiro do portão: 8,52 m (obstáculo
        //     X ±[2,68, 11,20]; folhagem pintada ±[3,03, 11,46]).
        // Com o tabuleiro no lugar, o selo norte dos slots passa
        // a começar na borda norte do tabuleiro (65,8): ao norte
        // da estrutura, a sebe segue selada até o backdrop.
        public const float GateWalkwayCenterZ = 64.6f;
        public const float GateWalkwayDeckHalfDepth = 1.2f;
        public const float GateWalkwayDeckOuterX = 12.3f;
        public const float GateWalkwayDeckInnerX = 2.5f;
        public const float GateWalkwayNorthEdgeZ = GateWalkwayCenterZ + GateWalkwayDeckHalfDepth;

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

        // Revisão chão-somente (2026-12-21): extensões PINTADAS de
        // não-chão (solo/grama de canteiro, terra, cenário da treliça)
        // medidas nas artes que a lista de obstáculos antiga NÃO
        // cobria. Cada região está contida num obstáculo de
        // `Obstacles` (a varredura de chão prova: ponto alcançável
        // nunca cai dentro de uma região). Layouts sintéticos de
        // teste podem omitir (null = sem regiões).
        public IReadOnlyList<FlowerHouseObstacleSpec> NonFloorRegions { get; }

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
            IReadOnlyList<FlowerHouseObstacleSpec> obstacles,
            IReadOnlyList<FlowerHouseObstacleSpec> nonFloorRegions = null)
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
            NonFloorRegions = nonFloorRegions;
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
            // pedra sem vegetação e não mudaram. Adendo 2026-12-21:
            // o slot ao lado dos bancos é passagem só até Z 65,0 —
            // o fim norte dele é sebe sem caminho e está SELADO
            // (garden_slot_seal_north_w/e; ver o comentário do selo
            // e a regra canônica 16). Adendo 2026-12-21 16:14: as
            // passarelas horizontais aprovadas cruzam o slot e o
            // canteiro do portão na faixa Z [63.4, 65.8] (eixo
            // 64,6, constantes GateWalkway*) e o selo recuou para
            // a borda norte do tabuleiro (65,8).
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
                // borda externa sem margem pelo slot do banco).
                //
                // Passarelas horizontais (aprovadas por Sérgio em
                // 2026-12-21 16:14, regra canônica 23): o canteiro
                // é partido na faixa do tabuleiro (Z [63.4, 65.8],
                // eixo 64,6 — ver as constantes GateWalkway*): as
                // duas peças de cada lado são o canteiro fora da
                // faixa, com a mesma extensão pintada (união das
                // peças = canteiro antigo menos a faixa). Os
                // corrimãos são obstáculos finos (0,10 m) sobre as
                // bordas longitudinais do tabuleiro, deslocados
                // 0,02 m para fora da faixa: faces internas a
                // ±1,17 m do eixo (vão de 2,34 m; 1,46 m livres
                // para o centro dela após o raio sólido de 0,44),
                // cobrindo o vão do canteiro em X ±[2.68, 11.20].
                // As pontas (degraus) ficam livres: a oeste o
                // tabuleiro pousa na faixa de pedra do slot e a
                // leste na praça da espinha central.
                new FlowerHouseObstacleSpec("garden_gate_bed_w_south", -6.94f, 61.535f, 4.26f, 1.865f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_gate_bed_e_south",  6.94f, 61.535f, 4.26f, 1.865f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_gate_bed_w_north", -6.94f, 67.16f, 4.26f, 1.36f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_gate_bed_e_north",  6.94f, 67.16f, 4.26f, 1.36f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_gate_walkway_rail_w_south", -6.94f, 63.38f, 4.26f, 0.05f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_gate_walkway_rail_e_south",  6.94f, 63.38f, 4.26f, 0.05f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_gate_walkway_rail_w_north", -6.94f, 65.82f, 4.26f, 0.05f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_gate_walkway_rail_e_north",  6.94f, 65.82f, 4.26f, 0.05f, 0.6f, blocksFairyFlight: false),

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
                // Passarela elevada (2026-12-21): o bojo h5 é
                // partido na faixa do tabuleiro (X ±[9.6, 12.0]) —
                // a passarela cruza SOBRE o bojo; fora da faixa, a
                // sebe segue bloqueando exatamente como antes
                // (a união das duas peças = h5 antigo menos a faixa).
                new FlowerHouseObstacleSpec("garden_hedge_e_h5_outer", 14.04f, 54.1f, 2.04f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h5_inner",  9.5f, 54.1f, 0.1f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_e_h6", 14.28f, 55.6f, 1.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h1", -11.99f, 42.4f, 4.09f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h2", -12.44f, 45.05f, 3.64f, 1.25f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h3", -13.19f, 47.3f, 2.89f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h4", -13.94f, 51.15f, 2.14f, 2.85f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h5_outer", -14.04f, 54.1f, 2.04f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h5_inner",  -9.5f, 54.1f, 0.1f, 0.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_hedge_w_h6", -14.28f, 55.6f, 1.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Revisão chão-somente (2026-12-21, ordem de Sérgio:
                // "ela tem que andar nessa fase inteira só onde
                // realmente tem chão"). Medição nas duas artes por
                // máscara HSV em grade de 0,25 m (chão = madeira/
                // pedra; não-chão = matiz verde 50–170, água
                // 185–235, florações 235–345, solo escuro) +
                // inspeção visual de recortes. O anti-mato anterior
                // só cobria FOLHAGEM; a varredura de lacunas achou
                // 1.221 células de 0,25 m alcançáveis sobre não-chão.
                // Os bloqueadores abaixo cobrem essas regiões na
                // extensão pintada (regiões em NonFloorRegions).
                //
                // Franja de cobertura do solo ao norte do vão sul:
                // cunhas de plantas rasteiras que avançam sobre a
                // pedra dos dois lados do vão (pintadas X ±[1.33,
                // 4.44], Z [43.9, 47.4]). A ponta junto ao stand do
                // arco sul é borda de pedra/solo do canteiro (sem
                // massa de folhagem): obstáculo comum, fora da regra
                // de 1,3 m dos stands para vegetação.
                new FlowerHouseObstacleSpec("garden_fringe_south_e_low",  3.485f, 45.275f, 0.955f, 0.675f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_fringe_south_w_low", -3.485f, 45.275f, 0.955f, 0.675f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_fringe_south_e_high",  2.885f, 46.675f, 1.555f, 0.725f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_fringe_south_w_high", -2.885f, 46.675f, 1.555f, 0.725f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_fringe_tip_e",  3.97f, 44.25f, 0.47f, 0.35f, 0.7f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_fringe_tip_w", -3.97f, 44.25f, 0.47f, 0.35f, 0.7f, blocksFairyFlight: false),

                // Canteiros de lírios ao norte da fonte (pintados
                // X ±[1.45, 4.45], Z [54.5, 56.7]): os stands do
                // arco norte ficavam DENTRO deste canteiro — movidos
                // para o avental de pedra ao norte (ver POIs).
                new FlowerHouseObstacleSpec("garden_lily_bed_e",  2.95f, 55.6f, 1.5f, 1.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_lily_bed_w", -2.95f, 55.6f, 1.5f, 1.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Bojo de plantas ao redor dos tocos de vela do
                // caminho do portão (base pintada ~1,9 m de largura;
                // o obstáculo antigo da vela tinha half 0,45 e a
                // Yuna pisava nas plantas da base).
                new FlowerHouseObstacleSpec("garden_candle_bulge_e",  2.9f, 61.8f, 1.0f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_candle_bulge_w", -2.9f, 61.8f, 1.0f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),

                // Volta do canteiro de hortênsias ao sul dos bancos
                // do mirante (pintada X ±[9.25, 12.35], Z [54.5,
                // 57.3], encostando no muro): era a "entrada sul"
                // dos slots dos bancos — é canteiro, não pedra.
                //
                // Passarelas elevadas (desenho aprovado por Sérgio
                // em 2026-12-21, regra canônica 23): a travessia da
                // volta se faz por uma estrutura que É chão — duas
                // passarelas de madeira com corrimão, tabuleiro de
                // 2,4 m × 4,6 m (eixo N-S) centrado em (±10.8, 55.9),
                // degraus nas pontas sobre os caminhos de pedra. O
                // canteiro é partido na faixa do tabuleiro (X ±[9.6,
                // 12.0]): as duas peças de cada lado são o canteiro
                // fora da faixa, com a mesma extensão pintada. Os
                // corrimãos são obstáculos finos (0,10 m) sobre as
                // bordas longitudinais do tabuleiro, deslocados
                // 0,02 m para fora da faixa: faces internas a
                // ±1,17 m do centro do tabuleiro (vão de 2,34 m;
                // 1,62 m livres após a erosão do bake de 0,36) e
                // extensão Z [54.4, 57.3] — cobrem toda a volta do
                // canteiro (54.5–57.3) com margem ao sul; ao norte
                // de 57.3 não há canteiro ao lado do tabuleiro (a
                // oeste é o slot de pedra, chão; a leste, o banco e
                // o arco s8 já bloqueiam). As pontas (degraus)
                // ficam livres. No trecho norte do tabuleiro a
                // folhagem do arco s7/s8 avança sobre a faixa leste
                // (medido: faces expandidas em X ∓10.86/∓11.46) e o
                // canal do centro da Yuna aperta para o lado oeste
                // do tabuleiro (0,75 m em Z 55.9) até a emenda com o
                // slot do banco — ela cruza SOBRE a passarela,
                // encostada no corrimão oeste, sem pisar no canteiro.
                new FlowerHouseObstacleSpec("garden_bed_wrap_e_outer",  12.175f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_bed_wrap_e_inner",   9.425f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_bed_wrap_w_outer", -12.175f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_bed_wrap_w_inner",  -9.425f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_walkway_rail_e_outer",  12.02f, 55.85f, 0.05f, 1.45f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_walkway_rail_e_inner",   9.58f, 55.85f, 0.05f, 1.45f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_walkway_rail_w_outer", -12.02f, 55.85f, 0.05f, 1.45f, 0.6f, blocksFairyFlight: false),
                new FlowerHouseObstacleSpec("garden_walkway_rail_w_inner",  -9.58f, 55.85f, 0.05f, 1.45f, 0.6f, blocksFairyFlight: false),

                // Fundo ilustrado da treliça ao norte dos canteiros
                // do portão (X ±[2.15, 12.6], Z [68.6, 72.5]): é
                // cenário vertical pintado (treliça e roseiras), sem
                // chão — a travessia antiga do piloto cruzava por
                // cima da ilustração. Só o vão central do portão
                // (|X| < 2.15) é caminho de pedra.
                new FlowerHouseObstacleSpec("garden_gate_backdrop_e",  7.375f, 70.55f, 5.225f, 1.95f, 3.0f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("garden_gate_backdrop_w", -7.375f, 70.55f, 5.225f, 1.95f, 3.0f, blocksFairyFlight: true),

                // Selo norte dos slots (decisão de Sérgio,
                // 2026-12-21, fechando as dúvidas D1/G1 da
                // auditoria): o corredor lateral ao lado dos bancos
                // só é caminho até o corte medido na máscara
                // (SlotNorthSealCutZ = 65,0): o último trecho
                // contínuo de pedra atravessando o canal mede
                // 1,25–1,30 m em Z 64,25–64,75; de 65,0 em diante
                // o maior trecho contínuo de chão no canal é
                // <= 0,30 m (respingos da borda de pedra do
                // canteiro do portão e da base do muro — menos que
                // o diâmetro dela) e some de vez em 66,5; o resto
                // é sebe/grama de clareira e, de 68,6, o fundo
                // ilustrado. Acima do corte não há escada nem
                // estrutura que justifique a subida: é sebe, e
                // sebe é inalcançável (regra canônica 16). O selo
                // cobre o canal inteiro, do corte até encostar na
                // face sul do backdrop (68,6), entre o muro (face
                // leste ∓12,3) e o canteiro do portão (face oeste
                // ±11,2), com folga sobre os dois vizinhos — a
                // Yuna para no corte, nunca mais encostada na
                // treliça como na captura refO.
                //
                // Adendo das passarelas horizontais (2026-12-21
                // 16:14, regra 23): a estrutura aprovada cruza o
                // canal na faixa do tabuleiro (Z [63.4, 65.8]) —
                // é ela que justifica a presença dela ali, sobre
                // a estrutura, nunca sobre a sebe. O selo passa a
                // começar na borda norte do tabuleiro
                // (GateWalkwayNorthEdgeZ = 65,8) e segue até o
                // backdrop: ao norte da passarela, a sebe continua
                // inalcançável exatamente como decidido.
                new FlowerHouseObstacleSpec("garden_slot_seal_north_w", -11.8f, 67.2f, 0.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("garden_slot_seal_north_e",  11.8f, 67.2f, 0.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true)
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

                // Arco norte da fonte: stands no avental de pedra ao
                // norte dos canteiros de lírios, de frente para as
                // orquídeas raras (insetinhos). Revisão chão-somente
                // (2026-12-21): os stands antigos (±2,9, 55,8) caíam
                // DENTRO do canteiro de lírios pintado (X ±[1.45,
                // 4.45], Z [54.5, 56.7]) — a Yuna admirava parada no
                // meio do canteiro. Novos stands (±2,6, 58,15):
                // 1,40 m ao norte da borda pintada do canteiro e
                // 1,30 m da borda leste dos bancos do mirante
                // (regra dos stands: centro >= 1,3 m de vegetação).
                new FlowerPoiSpec("poi_garden_arc_north_w", -2.6f, 58.15f, FlowerRarity.Rare, standRadius: 0.85f, distractionRadius: 2.4f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_arc_north_e",  2.6f, 58.15f, FlowerRarity.Rare, standRadius: 0.85f, distractionRadius: 2.4f, hasInsects: true),

                // Bancadas do mirante: stands na pedra central antes
                // do portão, de frente para as orquídeas (insetinhos)
                new FlowerPoiSpec("poi_garden_bench_w", -1.9f, 58.2f, FlowerRarity.Rare, standRadius: 1.05f, distractionRadius: 2.2f, hasInsects: true),
                new FlowerPoiSpec("poi_garden_bench_e",  1.9f, 58.2f, FlowerRarity.Rare, standRadius: 1.05f, distractionRadius: 2.2f, hasInsects: true)
            };

            // Regiões pintadas de não-chão da revisão chão-somente
            // (extensões medidas nas artes, sem margem): a prova de
            // chão varre a grade e garante que nenhum ponto
            // alcançável cai dentro delas. Cada região tem um
            // obstáculo correspondente em `obstacles` cobrindo-a.
            var nonFloorRegions = new List<FlowerHouseObstacleSpec>
            {
                new FlowerHouseObstacleSpec("nonfloor_fringe_south_e_low",  3.485f, 45.275f, 0.955f, 0.675f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_fringe_south_w_low", -3.485f, 45.275f, 0.955f, 0.675f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_fringe_south_e_high",  2.885f, 46.675f, 1.555f, 0.725f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_fringe_south_w_high", -2.885f, 46.675f, 1.555f, 0.725f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_fringe_tip_e",  3.97f, 44.25f, 0.47f, 0.35f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_fringe_tip_w", -3.97f, 44.25f, 0.47f, 0.35f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_lily_bed_e",  2.95f, 55.6f, 1.5f, 1.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_lily_bed_w", -2.95f, 55.6f, 1.5f, 1.1f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_candle_bulge_e",  2.9f, 61.8f, 1.0f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_candle_bulge_w", -2.9f, 61.8f, 1.0f, 1.0f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                // Volta do canteiro partida na faixa das
                // passarelas (2026-12-21): a faixa do tabuleiro
                // (X ±[9.6, 12.0]) NÃO é região de não-chão — é a
                // estrutura-chão da regra canônica 23. Restam as
                // duas peças do canteiro fora da faixa, idênticas
                // aos obstáculos que as cobrem.
                new FlowerHouseObstacleSpec("nonfloor_bed_wrap_e_outer",  12.175f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_bed_wrap_e_inner",   9.425f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_bed_wrap_w_outer", -12.175f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_bed_wrap_w_inner",  -9.425f, 55.9f, 0.175f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_gate_backdrop_e",  7.375f, 70.55f, 5.225f, 1.95f, 3.0f, blocksFairyFlight: true),
                new FlowerHouseObstacleSpec("nonfloor_gate_backdrop_w", -7.375f, 70.55f, 5.225f, 1.95f, 3.0f, blocksFairyFlight: true),
                // Fim norte dos slots além do corte medido:
                // sebe/clareira sem caminho na arte — região
                // gêmea dos obstáculos garden_slot_seal_north_w/e
                // acima (decisão de Sérgio, 2026-12-21; dúvidas
                // D1/G1). Desde as passarelas horizontais
                // (2026-12-21 16:14) a região começa na borda
                // norte do tabuleiro (Z 65,8), não mais no corte
                // (65,0): a faixa do tabuleiro é a estrutura-chão
                // da regra 23, e a sebe ao norte dela segue
                // região de não-chão até o backdrop (68,6).
                new FlowerHouseObstacleSpec("nonfloor_slot_north_w", -11.8f, 67.2f, 0.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true),
                new FlowerHouseObstacleSpec("nonfloor_slot_north_e",  11.8f, 67.2f, 0.8f, 1.4f, 0.7f, blocksFairyFlight: false, isVegetation: true)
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
                obstacles: obstacles,
                nonFloorRegions: nonFloorRegions);
        }
    }
}
