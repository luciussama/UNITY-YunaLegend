using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    public sealed class CityMazeCatalog
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }
        public float StartX { get; }
        public float StartZ { get; }
        public float GoalX { get; }
        public float GoalZ { get; }
        public float GoalRadius { get; }
        public float NandaPlazaX { get; }
        public float NandaPlazaZ { get; }
        public float RoundaboutX { get; }
        public float RoundaboutZ { get; }
        public float Casa1X { get; }
        public float Casa1Z { get; }
        public float Casa2X { get; }
        public float Casa2Z { get; }

        /// <summary>Raised elevation of brick sidewalks, city blocks & plaza above the cobblestone street (Y = 0).</summary>
        public const float SidewalkElevation = 0.26f;

        public IReadOnlyList<CityBuildingPlacement> Buildings { get; }
        public IReadOnlyList<CityPedestrianSpec> Pedestrians { get; }
        public IReadOnlyList<CityWaypoint> GoldenPath { get; }
        public IReadOnlyList<CityWaypoint> StreetLanterns { get; }
        public IReadOnlyList<CitySidewalkSegment> Sidewalks { get; }
        public IReadOnlyList<CityStreetPropPlacement> StreetProps { get; }
        public IReadOnlyList<CityStreetBlocker> StreetBlockers { get; }

        private CityMazeCatalog(
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float startX,
            float startZ,
            float goalX,
            float goalZ,
            float goalRadius,
            float nandaPlazaX,
            float nandaPlazaZ,
            float roundaboutX,
            float roundaboutZ,
            float casa1X,
            float casa1Z,
            float casa2X,
            float casa2Z,
            IReadOnlyList<CityBuildingPlacement> buildings,
            IReadOnlyList<CityPedestrianSpec> pedestrians,
            IReadOnlyList<CityWaypoint> goldenPath,
            IReadOnlyList<CityWaypoint> streetLanterns,
            IReadOnlyList<CitySidewalkSegment> sidewalks,
            IReadOnlyList<CityStreetPropPlacement> streetProps,
            IReadOnlyList<CityStreetBlocker> streetBlockers)
        {
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            StartX = startX;
            StartZ = startZ;
            GoalX = goalX;
            GoalZ = goalZ;
            GoalRadius = goalRadius;
            NandaPlazaX = nandaPlazaX;
            NandaPlazaZ = nandaPlazaZ;
            RoundaboutX = roundaboutX;
            RoundaboutZ = roundaboutZ;
            Casa1X = casa1X;
            Casa1Z = casa1Z;
            Casa2X = casa2X;
            Casa2Z = casa2Z;
            Buildings = buildings;
            Pedestrians = pedestrians;
            GoldenPath = goldenPath;
            StreetLanterns = streetLanterns;
            Sidewalks = sidewalks;
            StreetProps = streetProps;
            StreetBlockers = streetBlockers;
        }

        public static string GetResourceSlug(CityBuildingKind kind)
        {
            switch (kind)
            {
                case CityBuildingKind.PoorHouse:
                    return "city_poor_house";
                case CityBuildingKind.PoorHouse2:
                    return "city_poor_house2";
                case CityBuildingKind.LowHouse:
                    return "city_low_house";
                case CityBuildingKind.LowHouse2:
                    return "city_low_house2";
                case CityBuildingKind.House:
                    return "city_house";
                case CityBuildingKind.House2:
                    return "city_house2";
                case CityBuildingKind.House22:
                    return "city_house22";
                case CityBuildingKind.Building:
                    return "city_building";
                case CityBuildingKind.ApartmentBuilding:
                    return "city_apartment_building";
                case CityBuildingKind.CityHall:
                default:
                    return "city_hall";
            }
        }

        public CityDistrict ResolveDistrict(float z)
        {
            if (z < 15f)
            {
                return CityDistrict.HumbleAlley;
            }

            if (z < 40f)
            {
                return CityDistrict.ResidentialQuarter;
            }

            return CityDistrict.TownHallPlaza;
        }

        public bool IsOnSidewalkOrPlaza(float x, float z)
        {
            return GetGroundElevation(x, z) > 0.01f;
        }

        /// <summary>
        /// Returns SidewalkElevation (+0.26m) on raised city blocks, central median islands,
        /// outer perimeter promenade & the PREFEITURA plaza, and 0.0m on the sunken cobblestone boulevards.
        /// </summary>
        public float GetGroundElevation(float x, float z)
        {
            return ResolveGroundSurface(x, z) == CityGroundSurface.CobblestoneStreet
                ? 0f
                : SidewalkElevation;
        }

        /// <summary>
        /// Identifies the exact ground surface material beneath (x, z) for both elevation and footstep acoustics.
        /// </summary>
        public CityGroundSurface ResolveGroundSurface(float x, float z)
        {
            if (x >= -6.4f && x <= 6.4f && z >= 44.0f && z <= 55.2f)
            {
                return CityGroundSurface.OrnamentalPlaza;
            }

            for (int i = 0; i < Sidewalks.Count; i++)
            {
                if (Sidewalks[i].Contains(x, z))
                {
                    return CityGroundSurface.BrickSidewalk;
                }
            }

            return CityGroundSurface.CobblestoneStreet;
        }

        /// <summary>
        /// Returns true ONLY when (x, z) lies inside the mapped GoldenPath street corridor
        /// or the PREFEITURA sanctuary plaza. Used by CityRun to guarantee Yuna can NEVER wander
        /// into unmapped streets or bypass diegetic blockers.
        /// </summary>
        public bool IsInsideMappedWalkableRoute(float x, float z, float corridorHalfWidth = 2.15f)
        {
            // PREFEITURA sanctuary square is always walkable once reached
            if (x >= -5.6f && x <= 5.6f && z >= 42.6f && z <= 49.5f)
            {
                return true;
            }

            float hwSq = corridorHalfWidth * corridorHalfWidth;
            for (int i = 0; i < GoldenPath.Count - 1; i++)
            {
                CityWaypoint a = GoldenPath[i];
                CityWaypoint b = GoldenPath[i + 1];
                if (DistanceSqToSegment(x, z, a.X, a.Z, b.X, b.Z) <= hwSq)
                {
                    return true;
                }
            }

            return false;
        }

        private static float DistanceSqToSegment(float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax;
            float abz = bz - az;
            float lenSq = abx * abx + abz * abz;
            if (lenSq <= 1e-6f)
            {
                float dx0 = px - ax;
                float dz0 = pz - az;
                return dx0 * dx0 + dz0 * dz0;
            }

            float t = ((px - ax) * abx + (pz - az) * abz) / lenSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;

            float cx = ax + abx * t;
            float cz = az + abz * t;
            float dx = px - cx;
            float dz = pz - cz;
            return dx * dx + dz * dz;
        }

        public int FindNearestWaypointIndex(float x, float z)
        {
            int bestIndex = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < GoldenPath.Count; i++)
            {
                float dx = GoldenPath[i].X - x;
                float dz = GoldenPath[i].Z - z;
                float distSq = dx * dx + dz * dz;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        /// <summary>
        /// Faithfully implements the user's approved aerial concept map (Assets/Art/City/References/city-aerial-concept.jpg):
        /// - Outer perimeter raised promenade with alternating storybook trees & warm street lanterns
        /// - 10 unified raised side city blocks (5 West + 5 East) packed with all 10 reused 3D buildings
        /// - Two grand sunken cobblestone boulevards + 4 cross-avenues flanking a 4-island central median spine
        /// - Carved cobblestone compass-rose roundabout leading to the elevated PREFEITURA square
        /// </summary>
        public static CityMazeCatalog CreateDefault()
        {
            // Exact 3-act hand-drawn blue route from Assets/Art/City/References/city-route-blueprint.jpg:
            // Act 1: Casa da Yuna (-15.4, 12.6) -> West Blvd South -> around Island 1 -> East Blvd North -> Casa 1 (10.4, 12.6)
            // Act 2: Casa 1 (10.4, 12.6) -> Cross-Ave 2 West -> Outer West Street North -> Cross-Ave 3 East -> Casa 2 (-10.8, 35.8)
            // Act 3: Casa 2 (-10.8, 35.8) -> West Blvd South -> under Island 4 -> East Blvd North -> Roundabout -> Casa 3 Teatro (0.0, 46.8)
            var goldenPath = new List<CityWaypoint>
            {
                // Leg 1: Casa da Yuna -> Casa 1 (Sala de Brinquedo dos Gatos)
                new CityWaypoint(-15.4f, 12.6f, CityDistrict.HumbleAlley),
                new CityWaypoint( -6.2f, 12.6f, CityDistrict.HumbleAlley),
                new CityWaypoint( -6.2f, -0.1f, CityDistrict.HumbleAlley),
                new CityWaypoint(  6.2f, -0.1f, CityDistrict.HumbleAlley),
                new CityWaypoint(  6.2f, 12.6f, CityDistrict.HumbleAlley),
                new CityWaypoint( 10.4f, 12.6f, CityDistrict.HumbleAlley),

                // Leg 2: Casa 1 -> Casa 2 (A Casa das Flores)
                new CityWaypoint(  6.2f, 12.6f, CityDistrict.HumbleAlley),
                new CityWaypoint(  6.2f, 22.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-20.2f, 22.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-20.2f, 35.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-10.8f, 35.8f, CityDistrict.ResidentialQuarter),

                // Leg 3: Casa 2 -> Casa 3 (O Teatro / PREFEITURA)
                new CityWaypoint( -6.2f, 35.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( -6.2f, 30.2f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(  6.2f, 30.2f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(  6.2f, 40.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(  0.0f, 40.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(  0.0f, 46.8f, CityDistrict.TownHallPlaza)
            };

            // 1. Unified Raised City Blocks (+0.26m): 4 outer promenade edges + 10 side housing blocks + 4 central median islands
            var sidewalks = new List<CitySidewalkSegment>
            {
                // Outer Perimeter Promenade (frames the entire nocturnal city cleanly)
                new CitySidewalkSegment("sw_perim_south",   0.0f, -2.6f, 48.0f,  2.8f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_perim_north",   0.0f, 56.6f, 48.0f,  2.8f, CityDistrict.TownHallPlaza),
                new CitySidewalkSegment("sw_perim_west",  -22.6f, 27.0f,  2.8f, 62.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_perim_east",   22.6f, 27.0f,  2.8f, 62.0f, CityDistrict.ResidentialQuarter),

                // 5 West Raised Housing Blocks (X: -19.2 .. -8.0)
                new CitySidewalkSegment("sw_w1_humble",   -13.6f,  6.0f, 11.2f, 10.4f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_w2_cottage",  -13.6f, 17.8f, 11.2f,  7.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_w3_midtown",  -13.6f, 29.4f, 11.2f, 10.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_w4_upper",    -13.6f, 40.8f, 11.2f,  7.2f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_w5_north",    -13.6f, 51.1f, 11.2f,  8.2f, CityDistrict.TownHallPlaza),

                // 5 East Raised Housing Blocks (X: +8.0 .. +19.2)
                new CitySidewalkSegment("sw_e1_humble",    13.6f,  6.0f, 11.2f, 10.4f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_e2_cottage",   13.6f, 17.8f, 11.2f,  7.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_e3_midtown",   13.6f, 29.4f, 11.2f, 10.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_e4_upper",     13.6f, 40.8f, 11.2f,  7.2f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_e5_north",     13.6f, 51.1f, 11.2f,  8.2f, CityDistrict.TownHallPlaza),

                // 4 Central Median Spine Islands (X: -3.8 .. +3.8)
                new CitySidewalkSegment("sw_c1_park",       0.0f,  4.2f,  7.6f,  6.8f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_c2_cottage",    0.0f, 16.8f,  7.6f,  5.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_c3_tower",      0.0f, 26.8f,  7.6f,  5.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_c4_apartment",  0.0f, 34.0f,  7.6f,  5.6f, CityDistrict.ResidentialQuarter)
            };

            // 2. Buildings packed cleanly onto the 10 raised side blocks + 3 central islands + PREFEITURA crown
            // Reuses all 10 existing .glb/.obj building models with varied rotations & proportions
            var buildings = new List<CityBuildingPlacement>
            {
                // --- Row 1 West (South-West Humble Block: X -19.2..-8.0, Z 0.8..11.2) ---
                Place("w1_poor_nw",   CityBuildingKind.PoorHouse,  -16.8f,  8.4f, 1.5f, 1.5f, 2.2f, 4.4f,   0f, CityDistrict.HumbleAlley),
                Place("w1_low_n",     CityBuildingKind.LowHouse,   -13.5f,  8.4f, 1.6f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.HumbleAlley),
                Place("w1_poor2_ne",  CityBuildingKind.PoorHouse2, -10.2f,  8.4f, 1.5f, 1.5f, 2.2f, 4.4f, 180f, CityDistrict.HumbleAlley),
                Place("w1_low2_sw",   CityBuildingKind.LowHouse2,  -16.8f,  3.6f, 1.6f, 1.4f, 2.1f, 3.4f,   0f, CityDistrict.HumbleAlley),
                Place("w1_poor_s",    CityBuildingKind.PoorHouse,  -13.5f,  3.6f, 1.5f, 1.5f, 2.1f, 4.2f, 180f, CityDistrict.HumbleAlley),

                // --- Row 1 East (South-East Humble Block: X 8.0..19.2, Z 0.8..11.2) ---
                Place("e1_low_nw",    CityBuildingKind.LowHouse,    10.4f,  8.4f, 1.6f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.HumbleAlley),
                Place("e1_low2_n",    CityBuildingKind.LowHouse2,   13.8f,  8.4f, 1.6f, 1.4f, 2.2f, 3.6f, 180f, CityDistrict.HumbleAlley),
                Place("e1_poor_ne",   CityBuildingKind.PoorHouse,   17.0f,  8.4f, 1.5f, 1.5f, 2.2f, 4.4f, 180f, CityDistrict.HumbleAlley),
                Place("e1_poor2_sw",  CityBuildingKind.PoorHouse2,  10.4f,  3.6f, 1.5f, 1.5f, 2.2f, 4.4f, 180f, CityDistrict.HumbleAlley),
                Place("e1_low_s",     CityBuildingKind.LowHouse,    13.8f,  3.6f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.HumbleAlley),
                Place("e1_poor_se",   CityBuildingKind.PoorHouse2,  17.0f,  3.6f, 1.5f, 1.5f, 2.1f, 4.2f,   0f, CityDistrict.HumbleAlley),

                // --- Row 2 West (Lower-Mid Cottage Block: Z 14.0..21.6) ---
                Place("w2_house_w",   CityBuildingKind.House,      -16.6f, 17.8f, 1.5f, 1.5f, 2.2f, 4.6f, 180f, CityDistrict.HumbleAlley),
                Place("w2_low_m",     CityBuildingKind.LowHouse,   -13.4f, 17.8f, 1.6f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.HumbleAlley),
                Place("w2_low2_e",    CityBuildingKind.LowHouse2,  -10.2f, 17.8f, 1.6f, 1.4f, 2.3f, 3.8f, 180f, CityDistrict.HumbleAlley),

                // --- Row 2 East (Lower-Mid Cottage Block: Z 14.0..21.6) ---
                Place("e2_low2_w",    CityBuildingKind.LowHouse2,   10.4f, 17.8f, 1.6f, 1.4f, 2.3f, 3.8f, 180f, CityDistrict.HumbleAlley),
                Place("e2_house_m",   CityBuildingKind.House,       13.8f, 17.8f, 1.5f, 1.5f, 2.2f, 4.5f, 180f, CityDistrict.HumbleAlley),
                Place("e2_poor2_e",   CityBuildingKind.PoorHouse2,  17.0f, 17.8f, 1.5f, 1.5f, 2.3f, 4.6f, 180f, CityDistrict.HumbleAlley),

                // --- Row 3 West (Center Dense Residential Block: Z 24.4..34.4) ---
                Place("w3_h22_nw",    CityBuildingKind.House22,    -16.8f, 31.8f, 1.6f, 1.4f, 2.3f, 4.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_low_n",     CityBuildingKind.LowHouse,   -13.5f, 31.8f, 1.6f, 1.4f, 2.2f, 3.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_house_ne",  CityBuildingKind.House,      -10.2f, 31.8f, 1.5f, 1.5f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_house_sw",  CityBuildingKind.House,      -16.8f, 27.0f, 1.5f, 1.5f, 2.3f, 4.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_h22_s",     CityBuildingKind.House22,    -13.5f, 27.0f, 1.6f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_low2_se",   CityBuildingKind.LowHouse2,  -10.2f, 27.0f, 1.6f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 3 East (Center Dense Commercial/Tower Block: Z 24.4..34.4) ---
                Place("e3_bldg_nw",   CityBuildingKind.Building,    10.4f, 31.4f, 1.4f, 1.4f, 2.5f, 5.4f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_h22_n",     CityBuildingKind.House22,     13.8f, 31.6f, 1.6f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_house_ne",  CityBuildingKind.House,       17.0f, 31.6f, 1.5f, 1.5f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_low_sw",    CityBuildingKind.LowHouse,    10.4f, 27.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_house2_s",  CityBuildingKind.House2,      13.8f, 27.0f, 1.5f, 1.5f, 2.5f, 5.2f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_h22_se",    CityBuildingKind.House22,     17.0f, 27.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 4 West (Upper-Mid Grand Block: Z 37.2..44.4) ---
                Place("w4_house_nw",  CityBuildingKind.House,      -16.4f, 41.4f, 1.5f, 1.5f, 2.3f, 4.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w4_low2_ne",   CityBuildingKind.LowHouse2,  -11.2f, 41.4f, 1.7f, 1.5f, 2.3f, 3.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w4_h22_sw",    CityBuildingKind.House22,    -16.4f, 38.4f, 1.5f, 1.3f, 2.1f, 4.4f, 180f, CityDistrict.ResidentialQuarter),
                Place("w4_h22_se",    CityBuildingKind.House22,    -10.8f, 38.4f, 1.5f, 1.3f, 2.1f, 4.4f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 4 East (Upper-Mid Grand Block: Z 37.2..44.4) ---
                Place("e4_bldg_w",    CityBuildingKind.Building,    10.4f, 41.2f, 1.4f, 1.4f, 2.6f, 5.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("e4_h22_m",     CityBuildingKind.House22,     13.8f, 40.6f, 1.5f, 1.4f, 2.4f, 5.0f, 180f, CityDistrict.ResidentialQuarter),
                Place("e4_house2_e",  CityBuildingKind.House2,      17.0f, 41.2f, 1.5f, 1.5f, 2.5f, 5.4f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 5 West (North Flanking PREFEITURA Block: Z 47.0..55.2) ---
                Place("w5_low_nw",    CityBuildingKind.LowHouse,   -16.8f, 53.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_n",     CityBuildingKind.House22,    -13.5f, 53.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_house_ne",  CityBuildingKind.House,      -10.2f, 53.0f, 1.5f, 1.5f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_sw",    CityBuildingKind.House22,    -16.8f, 49.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_low2_s",    CityBuildingKind.LowHouse2,  -13.5f, 49.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_se",    CityBuildingKind.House22,    -10.2f, 49.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),

                // --- Row 5 East (North Flanking PREFEITURA Block: Z 47.0..55.2) ---
                Place("e5_bldg_w",    CityBuildingKind.Building,    10.2f, 51.0f, 1.5f, 1.6f, 2.9f, 6.2f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_low_n",     CityBuildingKind.LowHouse,    13.8f, 53.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_h22_ne",    CityBuildingKind.House22,     17.0f, 53.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_h22_s",     CityBuildingKind.House22,     13.8f, 49.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_house_se",  CityBuildingKind.House,       17.0f, 49.0f, 1.5f, 1.5f, 2.3f, 4.8f, 180f, CityDistrict.TownHallPlaza),

                // --- Central Median Spine Showcase Buildings (matching concept image 1:1!) ---
                Place("c2_cottage",   CityBuildingKind.House22,      0.0f, 16.5f, 1.6f, 1.4f, 2.4f, 4.8f, 180f, CityDistrict.HumbleAlley),
                Place("c3_building",  CityBuildingKind.Building,     0.0f, 26.8f, 1.6f, 1.5f, 2.8f, 5.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("c4_apartment", CityBuildingKind.ApartmentBuilding, 0.0f, 34.0f, 2.6f, 1.6f, 2.8f, 3.8f, 180f, CityDistrict.ResidentialQuarter),

                // --- Top Crown: PREFEITURA (City Hall) ---
                Place("c5_city_hall", CityBuildingKind.CityHall,     0.0f, 51.4f, 4.0f, 3.6f, 4.5f, 9.0f, 180f, CityDistrict.TownHallPlaza)
            };

            // 3. Patrolling nocturnal crowds along the two grand boulevards & cross-avenues
            var pedestrians = new List<CityPedestrianSpec>
            {
                new CityPedestrianSpec("ped_01", -6.2f,  4.8f, -6.2f, 10.5f, 1.60f, 4.2f, 0.36f, 0.0f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_02",  6.2f,  4.0f,  6.2f, 11.0f, 1.75f, 4.4f, 0.36f, 1.2f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_03", -5.2f, 12.6f,  5.2f, 12.6f, 1.95f, 4.6f, 0.38f, 0.4f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_04",  6.2f, 15.0f,  6.2f, 22.5f, 2.05f, 4.8f, 0.40f, 1.9f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_05",  5.2f, 23.0f, -5.2f, 23.0f, 2.15f, 4.8f, 0.40f, 0.7f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_06", -6.2f, 25.0f, -6.2f, 34.5f, 2.10f, 4.8f, 0.40f, 2.4f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_07",  6.2f, 26.0f,  6.2f, 35.0f, 2.05f, 4.6f, 0.38f, 1.1f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_08", -5.0f, 38.8f,  5.0f, 38.8f, 1.90f, 4.6f, 0.36f, 0.2f, CityDistrict.TownHallPlaza)
            };

            // 4. Warm street lanterns lining the outer perimeter, grand boulevards & PREFEITURA square
            var lanterns = new List<CityWaypoint>
            {
                // Grand Boulevards & Central Spine (tucked cleanly onto raised island/block corners, never obstructing the road!)
                new CityWaypoint(-3.5f,  2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 3.5f,  2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 0.0f,  7.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-3.4f, 14.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 3.4f, 14.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-3.4f, 24.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 3.4f, 24.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-3.4f, 36.2f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 3.4f, 36.2f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-7.4f, 40.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 7.4f, 40.4f, CityDistrict.TownHallPlaza),

                // PREFEITURA Plaza (cerulean-white lanterns)
                new CityWaypoint(-4.2f, 45.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 4.2f, 45.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-5.0f, 49.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 5.0f, 49.4f, CityDistrict.TownHallPlaza),

                // Outer Perimeter Promenade Lanterns (North, South, West, East)
                new CityWaypoint(-16.0f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( -6.2f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(  6.2f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 16.0f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-16.0f, 56.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 16.0f, 56.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-22.4f,  6.0f, CityDistrict.HumbleAlley),
                new CityWaypoint(-22.4f, 17.8f, CityDistrict.HumbleAlley),
                new CityWaypoint(-22.4f, 29.4f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-22.4f, 40.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-22.4f, 51.1f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 22.4f,  6.0f, CityDistrict.HumbleAlley),
                new CityWaypoint( 22.4f, 17.8f, CityDistrict.HumbleAlley),
                new CityWaypoint( 22.4f, 29.4f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 22.4f, 40.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 22.4f, 51.1f, CityDistrict.TownHallPlaza)
            };

            // 5. Diegetic Street Blockers (cars, flower carts, crowds, crates):
            // - TRUE-ROUTE blockers (ClearsWithEarmuffs = true) yield/slide aside smoothly when Yuna wears "Fome de ouvido"
            // - DECOY-ROUTE blockers (ClearsWithEarmuffs = false) STAY closed so the player reads open vs. blocked streets naturally!
            var streetBlockers = new List<CityStreetBlocker>
            {
                // --- TRUE ROUTE BLOCKERS (open with "Fome de ouvido") ---
                new CityStreetBlocker("blk_route_01_car",    CityBlockerKind.VintageCar,   -6.2f,  6.2f, 1.85f, 0.95f,  90f, true,  -2.2f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_route_02_cart",   CityBlockerKind.FlowerCart,    6.2f,  6.8f, 1.85f, 0.90f,  90f, true,   2.2f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_route_03_crowd",  CityBlockerKind.CrowdCluster,  6.2f, 18.2f, 1.85f, 0.85f,   0f, true,   2.2f,  0.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_route_04_car",    CityBlockerKind.VintageCar,  -12.5f, 22.8f, 0.95f, 1.60f,   0f, true,   0.0f, -2.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_route_05_cart",   CityBlockerKind.FlowerCart,    0.0f, 30.2f, 0.95f, 1.55f,   0f, true,   0.0f, -1.9f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_route_06_crowd",  CityBlockerKind.CrowdCluster,  0.0f, 43.2f, 2.20f, 0.85f,   0f, true,   3.0f,  0.0f, CityDistrict.TownHallPlaza),

                // --- DECOY ROUTE BLOCKERS (seal every unmapped junction visually with city objects!) ---
                new CityStreetBlocker("blk_decoy_01_crates", CityBlockerKind.StreetCrates,  0.0f, 12.6f, 0.90f, 1.55f,   0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_02_car",    CityBlockerKind.VintageCar,   -6.2f, 18.0f, 1.85f, 0.95f,  90f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_03_cart",   CityBlockerKind.FlowerCart,   14.2f, 22.8f, 0.95f, 1.55f,   0f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_decoy_04_car",    CityBlockerKind.VintageCar,    6.2f, 26.5f, 1.85f, 0.95f,  90f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_decoy_05_crates", CityBlockerKind.StreetCrates, -6.2f, 40.2f, 1.85f, 0.95f,   0f, false,  0.0f,  0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_decoy_06_cart",   CityBlockerKind.FlowerCart,   20.2f, 17.5f, 1.20f, 0.95f,  90f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_decoy_07_car",    CityBlockerKind.VintageCar,  -20.2f, 12.6f, 1.15f, 0.95f,  90f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_08_crates", CityBlockerKind.StreetCrates, 14.5f, -0.1f, 0.90f, 1.45f,   0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_09_crowd",  CityBlockerKind.CrowdCluster,-14.5f, -0.1f, 0.90f, 1.45f,  90f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_10_car",    CityBlockerKind.VintageCar,  -20.2f, 41.5f, 1.15f, 0.95f,  90f, false,  0.0f,  0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_decoy_11_cart",   CityBlockerKind.FlowerCart,   14.2f, 35.8f, 0.95f, 1.55f,   0f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter),
                new CityStreetBlocker("blk_decoy_12_crates", CityBlockerKind.StreetCrates, 14.2f, 45.7f, 0.90f, 1.45f,   0f, false,  0.0f,  0.0f, CityDistrict.TownHallPlaza)
            };

            // 6. Storybook Street Trees, Benches, Flower Planters, Bollards & Crates matching the concept map
            var streetProps = new List<CityStreetPropPlacement>
            {
                // Central Pocket Park (Island 1: benches, twin trees & planters)
                new CityStreetPropPlacement("park_tree_s",     CityStreetPropKind.StreetTree,    0.0f,  3.2f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_tree_n",     CityStreetPropKind.StreetTree,    0.0f,  5.2f,  45f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_bench_w",    CityStreetPropKind.StoneBench,   -2.1f,  4.2f,  90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_bench_e",    CityStreetPropKind.StoneBench,    2.1f,  4.2f, -90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_planter_n",  CityStreetPropKind.FlowerPlanter, 0.0f,  6.9f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_planter_s",  CityStreetPropKind.FlowerPlanter, 0.0f,  1.4f,   0f, CityDistrict.HumbleAlley),

                // Island 2, 3, 4 Planters & Benches
                new CityStreetPropPlacement("c2_planter_w",    CityStreetPropKind.FlowerPlanter,-2.4f, 18.8f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c2_planter_e",    CityStreetPropKind.FlowerPlanter, 2.4f, 18.8f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c3_planter_nw",   CityStreetPropKind.FlowerPlanter,-2.6f, 28.6f,   0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("c3_planter_ne",   CityStreetPropKind.FlowerPlanter, 2.6f, 28.6f,   0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("c4_planter_nw",   CityStreetPropKind.FlowerPlanter,-2.4f, 36.2f,   0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("c4_planter_ne",   CityStreetPropKind.FlowerPlanter, 2.4f, 36.2f,   0f, CityDistrict.ResidentialQuarter),

                // PREFEITURA Plaza Benches & Front Planters
                new CityStreetPropPlacement("plaza_bench_w",   CityStreetPropKind.StoneBench,   -5.2f, 47.4f,  90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_bench_e",   CityStreetPropKind.StoneBench,    5.2f, 47.4f, -90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_planter_w", CityStreetPropKind.FlowerPlanter,-2.4f, 44.8f,   0f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_planter_e", CityStreetPropKind.FlowerPlanter, 2.4f, 44.8f,   0f, CityDistrict.TownHallPlaza),

                // Block Corner Accents (crates, bollards, low stone walls)
                new CityStreetPropPlacement("w1_crates",       CityStreetPropKind.WoodenCrateCluster, -9.4f,  3.2f, 15f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("w2_wall",         CityStreetPropKind.LowStoneWall,      -13.6f, 21.0f,  0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("e2_wall",         CityStreetPropKind.LowStoneWall,       13.6f, 21.0f,  0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c1_bollard_w",    CityStreetPropKind.MossyBollard,       -3.4f,  7.2f,  0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c1_bollard_e",    CityStreetPropKind.MossyBollard,        3.4f,  7.2f,  0f, CityDistrict.HumbleAlley),

                // Outer Perimeter Promenade Storybook Trees (matching the lush tree-lined rim in the concept!)
                new CityStreetPropPlacement("tree_s_1",  CityStreetPropKind.StreetTree, -22.2f, -2.2f,  0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_s_2",  CityStreetPropKind.StreetTree, -11.2f, -2.2f, 30f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_s_3",  CityStreetPropKind.StreetTree,  11.2f, -2.2f, 60f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_s_4",  CityStreetPropKind.StreetTree,  22.2f, -2.2f, 90f, CityDistrict.HumbleAlley),

                new CityStreetPropPlacement("tree_n_1",  CityStreetPropKind.StreetTree, -22.2f, 56.4f, 15f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_2",  CityStreetPropKind.StreetTree, -11.2f, 56.4f, 45f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_3",  CityStreetPropKind.StreetTree,  11.2f, 56.4f, 75f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_4",  CityStreetPropKind.StreetTree,  22.2f, 56.4f, 20f, CityDistrict.TownHallPlaza),

                new CityStreetPropPlacement("tree_w_1",  CityStreetPropKind.StreetTree, -22.4f, 12.6f, 10f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_w_2",  CityStreetPropKind.StreetTree, -22.4f, 23.0f, 50f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_w_3",  CityStreetPropKind.StreetTree, -22.4f, 35.8f, 80f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_w_4",  CityStreetPropKind.StreetTree, -22.4f, 45.7f, 25f, CityDistrict.TownHallPlaza),

                new CityStreetPropPlacement("tree_e_1",  CityStreetPropKind.StreetTree,  22.4f, 12.6f, 35f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_e_2",  CityStreetPropKind.StreetTree,  22.4f, 23.0f, 65f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_e_3",  CityStreetPropKind.StreetTree,  22.4f, 35.8f, 95f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_e_4",  CityStreetPropKind.StreetTree,  22.4f, 45.7f, 40f, CityDistrict.TownHallPlaza),

                // Block Pocket Trees (tucked between the side blocks just like the concept image!)
                new CityStreetPropPlacement("tree_blk_w1", CityStreetPropKind.StreetTree, -13.6f, 10.6f, 15f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_e1", CityStreetPropKind.StreetTree,  13.6f, 10.6f, 45f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_w2", CityStreetPropKind.StreetTree, -13.6f, 21.0f, 70f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_e2", CityStreetPropKind.StreetTree,  13.6f, 21.0f, 20f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_w3", CityStreetPropKind.StreetTree, -13.6f, 33.8f, 55f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_blk_e3", CityStreetPropKind.StreetTree,  13.6f, 33.8f, 85f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_blk_w4", CityStreetPropKind.StreetTree, -13.6f, 43.8f, 30f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_blk_e4", CityStreetPropKind.StreetTree,  13.6f, 43.8f, 60f, CityDistrict.ResidentialQuarter)
            };

            return new CityMazeCatalog(
                minX: -21.0f,
                maxX:  21.0f,
                minZ:  -1.0f,
                maxZ:  55.0f,
                startX: -15.4f,
                startZ:  12.6f,
                goalX:    0.0f,
                goalZ:   46.8f,
                goalRadius: 3.4f,
                nandaPlazaX: 1.5f,
                nandaPlazaZ: 48.0f,
                roundaboutX: 0.0f,
                roundaboutZ: 40.4f,
                casa1X:  10.4f,
                casa1Z:  12.6f,
                casa2X: -10.8f,
                casa2Z:  35.8f,
                buildings: buildings,
                pedestrians: pedestrians,
                goldenPath: goldenPath,
                streetLanterns: lanterns,
                sidewalks: sidewalks,
                streetProps: streetProps,
                streetBlockers: streetBlockers);
        }

        private static CityBuildingPlacement Place(
            string id,
            CityBuildingKind kind,
            float x,
            float z,
            float halfW,
            float halfD,
            float scale,
            float height,
            float yawDegrees,
            CityDistrict district)
        {
            return new CityBuildingPlacement(
                id,
                kind,
                GetResourceSlug(kind),
                x,
                z,
                halfW,
                halfD,
                scale,
                height,
                yawDegrees,
                district);
        }
    }
}
