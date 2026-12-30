using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Visual-only support layering and surface landing alignment contract (v4.16 Frentes A + B).
    /// Keeps route 0-71 colliders, positions, beat grid, checkpoints, rhythm windows, and curtain untouched.
    /// Every support renders its base structure/deck behind Yuna (order 9, above StageDarkness=6 and StageLight=7);
    /// supports with a guardrail render their railing as a foreground layer in front of Yuna (order 12).
    /// Route spotlights align the top surface of their tilted/scaled v4.13 housing directly under Yuna's feet.
    /// </summary>
    public readonly struct TheatreSupportVisualSpec
    {
        public const int YunaStandingRigSortingOrder = 10;
        public const int BackgroundDeckSortingOrder = 9;
        public const int ForegroundRailingSortingOrder = 12;

        public const float ScaffoldDeckTopInset = 120f / 371f;
        public const float LanternBeamTopInset = 323f / 757f;
        public const float LightBoxLidTopInset = 52f / 566f;
        public const float SceneryBarTopInset = 313f / 736f;
        public const float SpotlightUnrotatedTopInset = 0.43f;
        public const float GridWalkwayDeckTopInset = 489f / 611f;
        public const float GridDeckBeamTopInset = 284f / 749f;
        public const float RopeBarCenterTopInset = 92f / 559f;
        public const float DrumRimTopInset = 196f / 823f;
        public const float RoofBeamTopInset = 15f / 506f;
        public const float TrussTopInset = 22f / 312f;

        // Measured at 240 PPU on support_spotlight.png (1.15 x 1.50 world units at scale=1.0)
        // for integer tilt angles [-35..+35]: offset from rotated sprite center to the top
        // contact surface of the tilted lamp housing across Yuna's shoe footprint.
        private static readonly float[] SpotlightContactDxAtUnitScale =
        {
            -0.14167f, -0.13333f, -0.13333f, -0.12917f, -0.12083f, -0.11667f, -0.11667f, -0.10833f,
            -0.10417f, -0.10417f, -0.09583f, -0.09167f, -0.09167f, -0.08333f, -0.08333f, -0.07500f,
            -0.07500f, -0.07083f, -0.06250f, -0.06250f, -0.05833f, -0.05000f, -0.05000f, -0.04583f,
            -0.04167f, -0.03333f, -0.02917f, -0.02500f, -0.02083f, -0.01250f, -0.00833f, -0.00417f,
             0.00000f,  0.00417f,  0.00833f,  0.01667f,  0.01667f,  0.02083f,  0.02500f,  0.02917f,
             0.03333f,  0.03750f,  0.04167f,  0.04583f,  0.04583f,  0.05000f,  0.05833f,  0.06250f,
             0.06250f,  0.06667f,  0.07500f,  0.07500f,  0.07917f,  0.08750f,  0.09167f,  0.09167f,
             0.09583f,  0.10000f,  0.10417f,  0.10833f,  0.10833f,  0.11250f,  0.12083f,  0.12083f,
             0.12500f,  0.12917f,  0.13333f,  0.13750f,  0.14167f,  0.14167f,  0.14583f
        };

        private static readonly float[] SpotlightContactDyAtUnitScale =
        {
            0.06667f, 0.06250f, 0.06250f, 0.05833f, 0.05833f, 0.05417f, 0.05000f, 0.05000f,
            0.04583f, 0.04583f, 0.04167f, 0.03750f, 0.03750f, 0.02917f, 0.02917f, 0.02500f,
            0.02083f, 0.02083f, 0.01667f, 0.01667f, 0.01250f, 0.01250f, 0.01250f, 0.01667f,
            0.01667f, 0.01667f, 0.01667f, 0.01667f, 0.02083f, 0.02083f, 0.02083f, 0.02083f,
            0.02083f, 0.02083f, 0.02083f, 0.02083f, 0.02083f, 0.02083f, 0.02500f, 0.02500f,
            0.02500f, 0.02500f, 0.02500f, 0.02500f, 0.02917f, 0.02917f, 0.02917f, 0.02917f,
            0.02917f, 0.02917f, 0.03333f, 0.03333f, 0.03333f, 0.03333f, 0.03333f, 0.03333f,
            0.03333f, 0.03333f, 0.03333f, 0.03333f, 0.03750f, 0.03750f, 0.03750f, 0.03750f,
            0.04167f, 0.04167f, 0.04583f, 0.04583f, 0.05000f, 0.05000f, 0.05417f
        };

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
            BaseSortingOrder = BackgroundDeckSortingOrder;
            RailingSortingOrder = hasRailing ? ForegroundRailingSortingOrder : 0;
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
                        topInset: LanternBeamTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_lantern.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.LightBox:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.55f,
                        topInset: LightBoxLidTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_lightbox.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.SceneryBar:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.95f,
                        topInset: SceneryBarTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_scenerybar.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.Spotlight:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.50f,
                        topInset: SpotlightUnrotatedTopInset,
                        widthCap: 1.15f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_spotlight.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.GridDeck:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.20f,
                        topInset: GridDeckBeamTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_griddeck.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.RopeBar:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.42f,
                        topInset: RopeBarCenterTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_ropebar.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.Drum:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 1.85f,
                        topInset: DrumRimTopInset,
                        widthCap: 1.48f,
                        ropeSpread: 0.24f,
                        hasRailing: false,
                        baseSpriteFileName: "support_drum.png",
                        railingSpriteFileName: string.Empty);

                case TheatreSupportKind.RoofBeam:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.90f,
                        topInset: RoofBeamTopInset,
                        widthCap: 3.4f,
                        ropeSpread: 0.42f,
                        hasRailing: false,
                        baseSpriteFileName: "support_roofbeam.png",
                        railingSpriteFileName: string.Empty);

                default:
                    return new TheatreSupportVisualSpec(
                        kind,
                        height: 0.55f,
                        topInset: TrussTopInset,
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

        public static void GetSpotlightRotatedContactOffset(
            float angleDegrees,
            float housingScale,
            out float offsetX,
            out float offsetY)
        {
            float clamped = Math.Max(-35f, Math.Min(35f, angleDegrees));
            int index = (int)Math.Round(clamped) + 35;
            if (index < 0)
            {
                index = 0;
            }
            else if (index >= SpotlightContactDxAtUnitScale.Length)
            {
                index = SpotlightContactDxAtUnitScale.Length - 1;
            }

            offsetX = SpotlightContactDxAtUnitScale[index] * housingScale;
            offsetY = SpotlightContactDyAtUnitScale[index] * housingScale;
        }

        public static void ResolveRouteSpotlightVisualCenter(
            int supportIndex,
            out float centerX,
            out float centerY)
        {
            TheatreStageLightSpec lightSpec = TheatreStageLightSpec.ForSupport(supportIndex);
            TheatreSpotlightHousingSpec housingSpec = TheatreSpotlightHousingSpec.ForSupport(supportIndex);
            GetSpotlightRotatedContactOffset(lightSpec.Angle, housingSpec.Scale, out float dx, out float dy);
            centerX = TheatreRhythmRoute.X(supportIndex) - dx;
            centerY = TheatreRhythmRoute.Top(supportIndex) - dy;
        }

        public static void ResolveRouteSpotlightSuspensionAnchor(
            int supportIndex,
            out float anchorX,
            out float anchorY)
        {
            ResolveRouteSpotlightVisualCenter(supportIndex, out float cx, out float cy);
            TheatreStageLightSpec lightSpec = TheatreStageLightSpec.ForSupport(supportIndex);
            TheatreSpotlightHousingSpec housingSpec = TheatreSpotlightHousingSpec.ForSupport(supportIndex);
            double rad = lightSpec.Angle * Math.PI / 180.0;
            float halfHeight = 0.75f * housingSpec.Scale;
            anchorX = cx - (float)(halfHeight * Math.Sin(rad));
            anchorY = cy + (float)(halfHeight * Math.Cos(rad));
        }
    }
}
