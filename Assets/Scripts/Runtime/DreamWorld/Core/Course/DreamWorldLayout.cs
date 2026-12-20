namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Fabrica unica (data-driven) do layout do Jardim dos Sonhos a partir das medidas do Documento 06.
    /// Coordenadas no espaco do roteiro: X para a direita, Y para baixo.
    /// </summary>
    public static class DreamWorldLayout
    {
        public const int BeeSectionSupportCount = 10;
        private const float FirstGrassX = 510f;
        public const float BeeSectionSpacing = 250f;

        private readonly struct ThornProfile
        {
            public ThornProfile(
                float x,
                float centerY,
                float gap,
                float upperLength,
                float lowerLength,
                float upperHalfThickness,
                float lowerHalfThickness)
            {
                X = x;
                CenterY = centerY;
                Gap = gap;
                UpperLength = upperLength;
                LowerLength = lowerLength;
                UpperHalfThickness = upperHalfThickness;
                LowerHalfThickness = lowerHalfThickness;
            }

            public float X { get; }
            public float CenterY { get; }
            public float Gap { get; }
            public float UpperLength { get; }
            public float LowerLength { get; }
            public float UpperHalfThickness { get; }
            public float LowerHalfThickness { get; }
        }

        // Onda de montanha-russa aerea do Documento 06 §6.3, suavizada no balanceamento de 2026-12-20:
        // 21 pares espacados a cada 480u (X = 29228..38828), centros com teto |Δ| <= 260u entre pares
        // consecutivos (a manobra bang-bang cai para ~63% do intervalo) e gaps 360/400 no Normal.
        // Galhos longos (1400u) estendem-se alem da tela para paridade 1:1 geometria/colisao.
        private static readonly float[] BalancedThornCenters =
        {
            420f, 385f, 350f,
            180f, -80f, -340f, -600f,
            -340f, -80f, 180f, 440f, 700f,
            440f, 180f, -80f, -340f, -600f,
            -340f, -80f, 180f, 440f
        };

        private const float ThornStartX = 29228f;
        private const float ThornSpacingX = 480f;
        private const float ThornFullBranchLength = 1400f;

        private static readonly ThornProfile[] ThornProfiles = BuildBalancedThornProfiles();

        private static ThornProfile[] BuildBalancedThornProfiles()
        {
            var profiles = new ThornProfile[BalancedThornCenters.Length];
            for (int i = 0; i < BalancedThornCenters.Length; i++)
            {
                float gap = i < 8 ? 360f : 400f;
                float upperHalf = 26f + ((i % 3) * 2f);
                float lowerHalf = 26f + (((i + 1) % 3) * 2f);
                profiles[i] = new ThornProfile(
                    ThornStartX + (i * ThornSpacingX),
                    BalancedThornCenters[i],
                    gap,
                    ThornFullBranchLength,
                    ThornFullBranchLength,
                    upperHalf,
                    lowerHalf);
            }

            return profiles;
        }

        public static DreamWorldLayoutSpec Build(bool easyMode = false)
        {
            var layout = new DreamWorldLayoutSpec();
            AddSections(layout);
            AddPlatforms(layout);
            AddGrassRow(layout, 1, "grass-0", 430f, 270f, 12, 180f, 270f, 44f, 8.5f);
            AddBreakingGrass(layout);
            AddGrassRow(layout, 2, "grass-1", 7250f, 266f, 25, 150f, 270f, 75f, 6.2f);
            AddBeetles(layout);
            AddBeeSection(layout);
            AddWebs(layout, easyMode);
            AddThorns(layout, easyMode);
            AddMudEscape(layout);
            return layout;
        }

        public static int ThornCount => ThornProfiles.Length;

        private static void AddSections(DreamWorldLayoutSpec layout)
        {
            layout.Sections.Add(new DreamWorldSectionSpec("clearing", "A clareira fria", DreamWorldSectionKind.Clearing, 0f, 400f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-1", "Onde a grama toca a lua", DreamWorldSectionKind.Grass, 430f, 6910f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-2", "O sopro entre as folhas", DreamWorldSectionKind.Wind, 7250f, 13754f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-3", "Carapacas a deriva", DreamWorldSectionKind.Beetle, 14094f, 23114f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-4", "Asas sobre o abismo", DreamWorldSectionKind.Bee, 23494f, 26050f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-5", "Fios entre as nuvens", DreamWorldSectionKind.Web, 26390f, 27850f));
            layout.Sections.Add(new DreamWorldSectionSpec("section-6", "Os galhos que o vento embala", DreamWorldSectionKind.Branch, 27850f, DreamWorldConfig.GlideStartX));
            layout.Sections.Add(new DreamWorldSectionSpec("glide", "Voo na folha", DreamWorldSectionKind.Glide, DreamWorldConfig.GlideStartX, DreamWorldConfig.GlideFinishX));
            layout.Sections.Add(new DreamWorldSectionSpec("cockroach-escape", "Sob os olhos na lama", DreamWorldSectionKind.CockroachEscape, DreamWorldConfig.MudEscapeStartX, DreamWorldConfig.MudEscapeFinishX));
        }

        private static void AddPlatforms(DreamWorldLayoutSpec layout)
        {
            layout.Platforms.Add(new DreamWorldPlatformSpec("clearing", DreamWorldPlatformKind.Ground, -260f, 660f, 600f, -1));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-0", DreamWorldPlatformKind.RestLeaf, 6820f, 380f, 580f, 0));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-1", DreamWorldPlatformKind.RestLeaf, 13664f, 380f, 560f, 1));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-2", DreamWorldPlatformKind.RestLeaf, 23064f, 380f, 530f, 2));
            // Folha de pouso entre a ultima abelha (25744) e a primeira teia (26390): o vao
            // direto (~478u) excede o alcance do salto (~237u), entao a geometria fica;
            // o checkpoint sai (checkpoints so nas partes vitais).
            layout.Platforms.Add(new DreamWorldPlatformSpec(DreamWorldConfig.BeeWebRestPlatformId, DreamWorldPlatformKind.RestLeaf, 25960f, 380f, 510f, -1));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-4", DreamWorldPlatformKind.TakeoffBranch, 27850f, 380f, 510f, DreamWorldConfig.GlideCheckpointIndex));
            layout.Platforms.Add(new DreamWorldPlatformSpec(
                "mud-start",
                DreamWorldPlatformKind.MudGround,
                DreamWorldConfig.MudEscapeStartX,
                DreamWorldConfig.MudEscapeFinishX - DreamWorldConfig.MudEscapeStartX + 40f,
                DreamWorldConfig.MudEscapeGroundTop,
                DreamWorldConfig.MudEscapeCheckpointIndex));
            layout.Platforms.Add(new DreamWorldPlatformSpec(
                "dream-finish",
                DreamWorldPlatformKind.Finish,
                DreamWorldConfig.MudEscapeFinishX,
                460f,
                DreamWorldConfig.MudEscapeGroundTop,
                -1));
        }

        private static void AddGrassRow(
            DreamWorldLayoutSpec layout,
            int sectionIndex,
            string prefix,
            float startX,
            float spacing,
            int count,
            float minTop,
            float maxTop,
            float amplitude,
            float period)
        {
            for (int i = 0; i < count; i++)
            {
                float rhythm = 0.5f + (0.5f * (float)System.Math.Sin(i * 1.3f));
                float top = minTop + ((maxTop - minTop) * rhythm);
                float x = sectionIndex == 1 && i == 0 ? FirstGrassX : startX + (i * spacing);
                layout.Climbers.Add(new DreamWorldClimberSpec(
                    prefix + "-" + i,
                    DreamWorldClimberKind.Grass,
                    sectionIndex,
                    x,
                    top,
                    980f,
                    amplitude,
                    period,
                    -0.45f * i));
            }
        }

        private static void AddBreakingGrass(DreamWorldLayoutSpec layout)
        {
            for (int i = 0; i < 9; i++)
            {
                layout.Climbers.Add(new DreamWorldClimberSpec(
                    "grass-0-" + (12 + i),
                    DreamWorldClimberKind.Grass,
                    1,
                    3740f + (350f * i),
                    180f + (45f * (1f + (float)System.Math.Sin((12 + i) * 1.3f))),
                    980f,
                    18f,
                    8.5f,
                    -0.45f * i,
                    breaksOnGrab: true));
            }
        }

        private static void AddBeetles(DreamWorldLayoutSpec layout)
        {
            // Os 340u entre centros mantem vao limpo (>= 100u) com o apoio estendido ate a extremidade da cabeca.
            // Balanceamento 2026-12-20: travessia mais rapida (12-14s -> 9-10s por besouro, menos tedio).
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-0", 14264f, 590f, 16104f, 450f, 9f, -170f, 65f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-1", 16444f, 470f, 18424f, 580f, 10.5f, 140f, -70f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-2", 18764f, 590f, 20744f, 430f, 9.75f, -190f, 75f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-3", 21084f, 450f, 22844f, 520f, 10.5f, 100f, -65f));
        }

        private static void AddBeeSection(DreamWorldLayoutSpec layout)
        {
            for (int i = 0; i < BeeSectionSupportCount; i++)
            {
                float x = 23494f + (i * BeeSectionSpacing);
                if (i % 3 == 0)
                {
                    layout.Bees.Add(new DreamWorldBeeSpec("bee-" + i, x, DreamWorldConfig.BeeBaseY, 0.9f * i));
                    continue;
                }

                layout.Climbers.Add(new DreamWorldClimberSpec(
                    "bee-grass-" + i,
                    DreamWorldClimberKind.Grass,
                    4,
                    x,
                    260f + (40f * (i % 2)),
                    980f,
                    44f,
                    8.5f,
                    -0.45f * i));
            }
        }

        private static void AddWebs(DreamWorldLayoutSpec layout, bool easyMode)
        {
            for (int i = 0; i < 6; i++)
            {
                layout.Climbers.Add(new DreamWorldClimberSpec(
                    "web-" + i,
                    DreamWorldClimberKind.Web,
                    5,
                    26390f + (i * 260f),
                    DreamWorldConfig.SpiderClimbTopY,
                    DreamWorldConfig.SpiderLowY,
                    0f,
                    9f,
                    -0.3f * i));
                layout.Spiders.Add(new DreamWorldSpiderSpec("spider-" + i, layout.Climbers.Count - 1, DreamWorldConfig.SpiderPhaseStep * i, easyMode));
            }
        }

        private static void AddThorns(DreamWorldLayoutSpec layout, bool easyMode)
        {
            for (int i = 0; i < ThornProfiles.Length; i++)
            {
                ThornProfile profile = ThornProfiles[i];
                float gap = profile.Gap;
                if (easyMode)
                {
                    gap += DreamWorldConfig.EasyThornGapBonus;
                }

                layout.Thorns.Add(new DreamWorldThornPairSpec(
                    "thorn-" + i,
                    profile.X,
                    profile.CenterY,
                    gap,
                    profile.UpperLength,
                    profile.LowerLength,
                    profile.UpperHalfThickness,
                    profile.LowerHalfThickness));
            }
        }

        /// <summary>
        /// Perfil 3D organico e assimetrico do terreno do pesadelo (Y para baixo, 12.5m abaixo dos espinhos):
        /// desniveis constantes, bacias escavadas de tamanhos irregulares para as pocas de lama,
        /// ilha de troncos/pedras no meio e um relevo bem alto (+1.45m) com 3 pedras antes da lama final.
        /// </summary>
        public static float MudTerrainTopAt(float x)
        {
            float baseTop = DreamWorldConfig.MudEscapeGroundTop;
            if (x <= DreamWorldConfig.MudEscapeStartX + 30f || x >= DreamWorldConfig.MudEscapeFinishX - 20f)
            {
                return baseTop;
            }

            float localX = x - DreamWorldConfig.MudEscapeStartX;
            float entryBlend = DreamWorldMath.Clamp01((x - (DreamWorldConfig.MudEscapeStartX + 30f)) / 140f);
            float exitBlend = DreamWorldMath.Clamp01(((DreamWorldConfig.MudEscapeFinishX - 20f) - x) / 140f);
            float envelope = entryBlend * exitBlend;

            // Ondulacao organica continua (nunca plana)
            float undulation =
                (17f * (float)System.Math.Sin(localX * 0.0085f))
                + (11f * (float)System.Math.Cos(localX * 0.0195f + 0.5f));

            // Relevos naturais (Y-down: negativo sobe o terreno):
            // 1) Pequena elevacao na entrada, 2) Ilha elevada no meio das lamas, 3) RELEVO BEM ALTO (+1.45m) com 3 pedras!
            float hills = 0f;
            hills -= MudHill(x, 40120f, 340f, 115f);
            hills -= MudHill(x, 42220f, 520f, 130f);
            hills -= MudHill(x, 44020f, 640f, 170f);

            // 4 bacias de lama de larguras irregulares (bem comprida 560u, menor 250u, media 340u, final 410u)
            float basins = 0f;
            basins += MudDepression(x, 40820f, 290f, 48f);
            basins += MudDepression(x, 41395f, 135f, 38f);
            basins += MudDepression(x, 43080f, 180f, 44f);
            basins += MudDepression(x, 44925f, 215f, 48f);

            return baseTop + ((undulation + hills + basins) * envelope);
        }

        private static float MudHill(float x, float centerX, float halfWidth, float height)
        {
            float dist = System.Math.Abs(x - centerX);
            if (dist >= halfWidth)
            {
                return 0f;
            }

            float t = 1f - (dist / halfWidth);
            return height * t * t * (3f - (2f * t));
        }

        private static float MudDepression(float x, float centerX, float halfWidth, float depth)
        {
            float dist = System.Math.Abs(x - centerX);
            if (dist >= halfWidth)
            {
                return 0f;
            }

            float t = 1f - (dist / halfWidth);
            return depth * t * t * (3f - (2f * t));
        }

        private static void AddMudEscape(DreamWorldLayoutSpec layout)
        {
            // 1. Entrada: 2 coberturas (pedra + tronco morto)
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("rock-0", 39720f, 200f, 260f, MudTerrainTopAt(39820f)));
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("trunk-1", 40180f, 200f, 270f, MudTerrainTopAt(40280f)));

            // 2. Poca 1 BEM COMPRIDA (560u) + Poca 2 MENOR (250u)
            layout.MudPools.Add(new DreamWorldMudPoolSpec("mud-0", 40540f, 560f, MudTerrainTopAt(40820f)));
            layout.MudPools.Add(new DreamWorldMudPoolSpec("mud-1", 41270f, 250f, MudTerrainTopAt(41395f)));

            // 3. No meio das lamas: 3 troncos mortos e pedras para se esconder
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("trunk-2", 41700f, 200f, 270f, MudTerrainTopAt(41800f)));
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("rock-3", 42120f, 210f, 265f, MudTerrainTopAt(42225f)));
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("trunk-4", 42540f, 200f, 280f, MudTerrainTopAt(42640f)));

            // 4. Mais uma poca de lama (media, 340u)
            layout.MudPools.Add(new DreamWorldMudPoolSpec("mud-2", 42910f, 340f, MudTerrainTopAt(43080f)));

            // 5. Relevo BEM ALTO (+1.45m) com 3 pedras grandes irregulares
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("rock-5", 43500f, 210f, 270f, MudTerrainTopAt(43605f)));
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("rock-6", 43930f, 220f, 290f, MudTerrainTopAt(44040f)));
            layout.CoverRocks.Add(new DreamWorldCoverRockSpec("rock-7", 44360f, 210f, 275f, MudTerrainTopAt(44465f)));

            // 6. Ultima poca de lama (410u) descendo do relevo alto
            layout.MudPools.Add(new DreamWorldMudPoolSpec("mud-3", 44720f, 410f, MudTerrainTopAt(44925f)));
        }
    }
}
