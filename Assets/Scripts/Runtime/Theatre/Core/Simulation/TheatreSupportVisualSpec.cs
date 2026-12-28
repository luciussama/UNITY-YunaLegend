namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Visual-only support layering and deck alignment contract (v4.16).
    /// Keeps route 0-71 colliders, positions, beat grid, and curtain physics untouched.
    /// Supports with a railing render their structure+deck behind Yuna (order 9)
    /// and their railing as a separate foreground layer in front of Yuna (order 12).
    /// </summary>
    public readonly struct TheatreSupportVisualSpec
    {
        public const int YunaStandingRigSortingOrder = 10;
        public const int BackgroundDeckSortingOrder = 9;
        public const int ForegroundSupportSortingOrder = 12;

        public const float ScaffoldDeckTopInset = 120f / 371f;
        public const float GridWalkwayDeckTopInset = 489f / 611f;

        public readonly TheatreSupportKind Kind;
        public readonly float Height;
        public readonly float TopInset;
        public readonly float WidthCap;
        public readonly float RopeSpread;
        public readonly bool HasRailing;
        public readonly int BaseSortingOrder;
        public readonly int RailingSortingOrder;
        public readonly string BaseSpriteFileName;
        public readonly string RailingSpriteFileName;

        private TheatreSupportVisualSpec(
            TheatreSupportKind kind,
            float height,
            float topInset,
            float widthCap,
            float ropeSpread,
            bool hasRailing,
            string baseSpriteFileName,
            string railingSpriteFileName)
        {
            Kind = kind;
            Height = height;
            TopInset = topInset;
            WidthCap = widthCap;
            RopeSpread = ropeSpread;
            HasRailing = hasRailing;
            BaseSortingOrder = hasRailing ? BackgroundDeckSortingOrder : ForegroundSupportSortingOrder;
            RailingSortingOrder = hasRailing ? ForegroundSupportSortingOrder : 0;
            BaseSpriteFileName = baseSpriteFileName;
            RailingSpriteFileName = hasRailing ? railingSpriteFileName : string.Empty;
        }

        public static TheatreSupportVisualSpec ForKind(TheatreSupportKind kind)
        {
            switch (kind)
            {
                case TheatreSupportKind.Scaffold:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.20f,
                        topInset: ScaffoldDeckTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: true,
                        baseSpriteFileName: "support_scaffold_base.png",
                        railingSpriteFileName: "support_scaffold_railing.png");

                case TheatreSupportKind.GridWalkway:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.80f,
                        topInset: GridWalkwayDeckTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: true,
                        baseSpriteFileName: "support_gridwalkway_base.png",
                        railingSpriteFileName: "support_gridwalkway_railing.png");

                case TheatreSupportKind.Lantern:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.05f,
                        topInset: 0.42f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_lantern.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.LightBox:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.55f,
                        topInset: 0.00f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_lightbox.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.SceneryBar:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.95f,
                        topInset: 0.42f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_scenerybar.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.Spotlight:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.50f,
                        topInset: 0.43f,
                        widthCap: 1.15f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_spotlight.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.GridDeck:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.20f,
                        topInset: 0.37f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_griddeck.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.RopeBar:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.42f,
                        topInset: 0.10f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_ropebar.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.Drum:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.85f,
                        topInset: 0.247f,
                        widthCap: 1.48f,
                        ropeSpread: 0.24f,
                        hasRailing: false,
                        baseSpriteFileName: "support_drum.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.RoofBeam:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.90f,
                        topInset: 0.10f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_roofbeam.png",
                        railingSpriteFileName: string.Empty);

                default:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.55f,
                        topInset: 0.10f,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_truss.png",
                        railingSpriteFileName: string.Empty);
            }
        }

        public float ResolveVisualCenterY(float routeTopY)
        {
            return routeTopY + ((TopInset - 0.5f) * Height);
        }
    }
}
