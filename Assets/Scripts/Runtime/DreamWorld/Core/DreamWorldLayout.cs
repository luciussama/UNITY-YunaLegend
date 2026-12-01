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

        private static readonly ThornProfile[] ThornProfiles =
        {
            new ThornProfile(29228f, 500f, 320f, 950f, 650f, 26f, 34f),
            new ThornProfile(30428f, -650f, 280f, 650f, 1250f, 36f, 24f),
            new ThornProfile(31628f, 650f, 320f, 1250f, 720f, 24f, 40f),
            new ThornProfile(32828f, -700f, 270f, 720f, 1400f, 40f, 22f),
            new ThornProfile(34028f, 700f, 330f, 1400f, 700f, 22f, 36f),
            new ThornProfile(35228f, -650f, 280f, 760f, 1300f, 38f, 24f),
            new ThornProfile(36428f, 650f, 320f, 1300f, 720f, 23f, 41f),
            new ThornProfile(37628f, -700f, 280f, 700f, 1450f, 36f, 23f),
            new ThornProfile(38828f, 500f, 300f, 950f, 800f, 24f, 32f)
        };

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
            AddWebs(layout);
            AddThorns(layout, easyMode);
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
        }

        private static void AddPlatforms(DreamWorldLayoutSpec layout)
        {
            layout.Platforms.Add(new DreamWorldPlatformSpec("clearing", DreamWorldPlatformKind.Ground, -260f, 660f, 600f, -1));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-0", DreamWorldPlatformKind.RestLeaf, 6820f, 380f, 580f, 0));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-1", DreamWorldPlatformKind.RestLeaf, 13664f, 380f, 560f, 1));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-2", DreamWorldPlatformKind.RestLeaf, 23064f, 380f, 530f, 2));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-3", DreamWorldPlatformKind.RestLeaf, 25960f, 380f, 510f, 3));
            layout.Platforms.Add(new DreamWorldPlatformSpec("rest-4", DreamWorldPlatformKind.TakeoffBranch, 27850f, 380f, 510f, 4));
            layout.Platforms.Add(new DreamWorldPlatformSpec("dream-finish", DreamWorldPlatformKind.Finish, DreamWorldConfig.GlideFinishX - 120f, 360f, 510f, -1));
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
            // Os 320u entre centros deixam um vão entre os limites do dorso pintado.
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-0", 14264f, 590f, 16124f, 450f, 12f, -170f, 65f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-1", 16444f, 470f, 18444f, 580f, 14f, 140f, -70f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-2", 18764f, 590f, 20764f, 430f, 13f, -190f, 75f));
            layout.Beetles.Add(new DreamWorldBeetleSpec("beetle-3", 21084f, 450f, 22844f, 520f, 14f, 100f, -65f));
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

        private static void AddWebs(DreamWorldLayoutSpec layout)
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
                layout.Spiders.Add(new DreamWorldSpiderSpec("spider-" + i, layout.Climbers.Count - 1, DreamWorldConfig.SpiderPhaseStep * i));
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
    }
}
