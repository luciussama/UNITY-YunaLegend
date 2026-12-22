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
        public float FountainX => 0.0f;
        public float FountainZ => 40.5f;
        public float FountainRadius => 2.95f;
        public float WestStatueX => -14.6f;
        public float EastStatueX => 14.6f;
        public float StatueZ => 40.5f;
        public float StatueRadius => 1.30f;
        public float Casa1X { get; }
        public float Casa1Z { get; }
        public float Casa2X { get; }
        public float Casa2Z { get; }

        /// <summary>Raised elevation of brick sidewalks, city blocks & plaza above the cobblestone street (Y = 0).</summary>
        public const float SidewalkElevation = 0.26f;
        public const float TheaterGateZ = 49.2f;

        public IReadOnlyList<CityBuildingPlacement> Buildings { get; }
        public IReadOnlyList<CityPedestrianSpec> Pedestrians { get; }
        public IReadOnlyList<CityWaypoint> GoldenPath { get; }
        public IReadOnlyList<CityWaypoint> StreetLanterns { get; }
        public IReadOnlyList<CitySidewalkSegment> Sidewalks { get; }
        public IReadOnlyList<CityStreetPropPlacement> StreetProps { get; }
        public IReadOnlyList<CityStreetBlocker> StreetBlockers { get; }
        public IReadOnlyList<CityWaypoint> CheckpointLamps { get; }
        public IReadOnlyList<CityWaypoint> PlazaBanners { get; }
        public IReadOnlyList<CityCrowdVisitorSpec> PlazaEnclosure { get; }
        public IReadOnlyList<CityCordonSegment> PlazaCordons { get; }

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
            IReadOnlyList<CityStreetBlocker> streetBlockers,
            IReadOnlyList<CityWaypoint> checkpointLamps,
            IReadOnlyList<CityWaypoint> plazaBanners)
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
            CheckpointLamps = checkpointLamps;
            PlazaBanners = plazaBanners;
            PlazaEnclosure = CityPlazaEnclosure.Create(this);
            PlazaCordons = CityPlazaEnclosure.GetCordons(this);
            StreetBlockers = CityCrowdStaging.StageQueues(this);
            // Piloto estético (Sérgio, 2026-12-22): sem cordão do enclosure
            // duplicando a corda das filas na praça (ver CityCordonLayout).
            PlazaCordons = CityCordonLayout.RemoveQueueOverlaps(PlazaCordons, StreetBlockers);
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
        /// Gameplay rule: Yuna walks strictly on the cobblestone streets, stepping up onto raised surfaces
        /// ONLY at the front doorstep aprons of Casa 1 & Casa 2, inside the Grand Festival Plaza, and in the PREFEITURA Teatro plaza.
        /// </summary>
        public bool IsAllowedSidewalkStepUp(float x, float z)
        {
            // Expanded Grand Festival Fountain Plaza (41.6m x 17.0m) & PREFEITURA Teatro plaza
            if ((x >= -20.8f && x <= 20.8f && z >= 32.0f && z <= 49.0f) ||
                (x >= -6.4f && x <= 6.4f && z >= 49.0f && z <= 60.2f))
            {
                return true;
            }

            // Casa 1 (e2_low2_w) front doorstep apron (includes 0.5m curb-entry lip on west/south side)
            if (x >= 7.4f && x <= 11.8f && z >= 13.4f && z <= 16.6f)
            {
                return true;
            }

            // Casa 2 (w3_low2_se) front doorstep apron (includes 0.5m curb-entry lip on south side)
            if (x >= -12.0f && x <= -8.4f && z >= 23.8f && z <= 26.2f)
            {
                return true;
            }

            return false;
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
            if ((x >= -6.4f && x <= 6.4f && z >= 49.0f && z <= 60.2f) ||
                (x >= -20.8f && x <= 20.8f && z >= 32.0f && z <= 49.0f))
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
        public bool IsInsideMappedWalkableRoute(float x, float z, float corridorHalfWidth = 2.45f)
        {
            // PREFEITURA sanctuary square is always walkable once reached
            if (x >= -5.6f && x <= 5.6f && z >= 42.6f && z <= 49.5f)
            {
                return true;
            }

            return IsInsideWaypointRange(x, z, 0, GoldenPath.Count - 1, corridorHalfWidth);
        }

        /// <summary>
        /// Stage-progressive walkable route guard:
        /// - GoingToCasa1: ONLY Leg 1 (Casa da Yuna -> Casa 1 door) is open.
        /// - GoingToCasa2: ONLY Leg 2 (Casa 1 -> Casa 2 door) is open; Leg 1 becomes inaccessible.
        /// - GoingToTheater: ONLY Leg 3 (Casa 2 -> PREFEITURA Teatro) + plaza is open; Legs 1 & 2 become inaccessible.
        /// </summary>
        public bool IsInsideMappedWalkableRoute(
            float x,
            float z,
            CityStoryStage storyStage,
            float corridorHalfWidth = 2.45f)
        {
            switch (storyStage)
            {
                case CityStoryStage.GoingToCasa1:
                    // Act 1: waypoints 0..9 (Casa da Yuna -> Island 1/2 detour -> Casa 1 door)
                    return IsInsideWaypointRange(x, z, 0, 9, corridorHalfWidth);

                case CityStoryStage.GoingToCasa2:
                    // Act 2: waypoints 9..23 (Casa 1 -> SE outer loop -> Island 2/3 loops -> Casa 2 door)
                    return IsInsideWaypointRange(x, z, 9, 23, corridorHalfWidth);

                case CityStoryStage.GoingToTheater:
                default:
                    if ((x >= -20.8f && x <= 20.8f && z >= 32.0f && z <= 49.0f) ||
                        (x >= -6.4f && x <= 6.4f && z >= 49.0f && z <= 60.2f))
                    {
                        return true;
                    }

                    // Act 3 & 4: waypoints 23..Count-1 (Casa 2 -> Grand Plaza serpentine -> PREFEITURA Teatro)
                    return IsInsideWaypointRange(x, z, 23, GoldenPath.Count - 1, corridorHalfWidth);
            }
        }

        private bool IsInsideWaypointRange(
            float x,
            float z,
            int startIndex,
            int endIndex,
            float corridorHalfWidth)
        {
            int maxEnd = Math.Min(endIndex, GoldenPath.Count - 1);
            float hwSq = corridorHalfWidth * corridorHalfWidth;
            for (int i = Math.Max(0, startIndex); i < maxEnd; i++)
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
            // Exact 4-act hand-drawn labyrinth route approved by the user (streets + Grand Festival Plaza serpentine):
            // Act 1 (0..9):   Casa da Yuna -> West Blvd South -> under Island 1 -> East Blvd -> West detour over Island 1 -> East under Island 2 -> Casa 1 (Gatos)
            // Act 2 (10..23): Casa 1 -> South down East Blvd -> under SE block -> North up Outer East St -> West over Casa 1 -> South -> under Island 2 -> North up West Blvd -> over Island 2 -> around Island 3 -> Casa 2 (Vasos)
            // Act 3 (24..26): Casa 2 -> West to Outer West St -> North into Grand Festival Plaza SW Entrance
            // Act 4 (27..50): Full sweeping Grand Festival Plaza serpentine around Sakura SW, West Statue, Central Fountain & East Statue -> PREFEITURA Teatro
            var goldenPath = new List<CityWaypoint>
            {
                // Act 1: Casa da Yuna -> Casa 1 doorstep (e2_low2_w: 10.0, 15.9)
                new CityWaypoint(-15.4f, 12.6f, CityDistrict.HumbleAlley),   // 0  Casa da Yuna
                new CityWaypoint( -6.2f, 12.6f, CityDistrict.HumbleAlley),   // 1  West Blvd
                new CityWaypoint( -6.2f, -0.1f, CityDistrict.HumbleAlley),   // 2  SW corner
                new CityWaypoint(  6.2f, -0.1f, CityDistrict.HumbleAlley),   // 3  SE corner (under Island 1)
                new CityWaypoint(  6.2f,  9.4f, CityDistrict.HumbleAlley),   // 4  East Blvd above Island 1
                new CityWaypoint( -4.8f, 10.25f, CityDistrict.HumbleAlley),   // 5  West detour over Island 1
                new CityWaypoint( -4.8f, 12.6f, CityDistrict.HumbleAlley),   // 6  Step north to Cross-Ave 1
                new CityWaypoint(  6.2f, 12.6f, CityDistrict.HumbleAlley),   // 7  East under Island 2
                new CityWaypoint(  6.2f, 15.6f, CityDistrict.HumbleAlley),   // 8  East Blvd outside Casa 1
                new CityWaypoint( 10.0f, 15.9f, CityDistrict.HumbleAlley),   // 9  CASA 1 DOOR (Gatos)

                // Act 2: Casa 1 -> SE outer loop -> Island 2 figure-8 -> around Island 3 -> Casa 2 doorstep (-10.2, 25.1)
                new CityWaypoint(  6.2f, 15.6f, CityDistrict.HumbleAlley),        // 10 Exit Casa 1
                new CityWaypoint(  6.2f, -0.1f, CityDistrict.HumbleAlley),        // 11 South down East Blvd
                new CityWaypoint( 20.2f, -0.1f, CityDistrict.HumbleAlley),        // 12 East under SE block
                new CityWaypoint( 20.2f, 22.8f, CityDistrict.ResidentialQuarter), // 13 North up Outer East Street
                new CityWaypoint(  6.2f, 22.8f, CityDistrict.ResidentialQuarter), // 14 West over Casa 1
                new CityWaypoint(  6.2f, 12.6f, CityDistrict.HumbleAlley),        // 15 South down East Blvd
                new CityWaypoint( -6.2f, 12.6f, CityDistrict.HumbleAlley),        // 16 West under Island 2
                new CityWaypoint( -6.2f, 22.8f, CityDistrict.ResidentialQuarter), // 17 North up West Blvd
                new CityWaypoint(  6.2f, 22.8f, CityDistrict.ResidentialQuarter), // 18 East over Island 2
                new CityWaypoint(  6.2f, 31.15f, CityDistrict.ResidentialQuarter),// 19 North around Island 3 East
                new CityWaypoint( -6.2f, 31.15f, CityDistrict.ResidentialQuarter),// 20 West over Island 3
                new CityWaypoint( -6.2f, 22.8f, CityDistrict.ResidentialQuarter), // 21 South down West Blvd
                new CityWaypoint(-10.2f, 22.8f, CityDistrict.ResidentialQuarter), // 22 West to Casa 2 street
                new CityWaypoint(-10.2f, 25.1f, CityDistrict.ResidentialQuarter), // 23 CASA 2 DOOR (Vasos)

                // Act 3: Casa 2 -> Outer West Street -> Grand Festival Plaza SW Entrance
                new CityWaypoint(-10.2f, 22.8f, CityDistrict.ResidentialQuarter), // 24 Exit Casa 2
                new CityWaypoint(-20.2f, 22.8f, CityDistrict.ResidentialQuarter), // 25 West to Outer West Street
                new CityWaypoint(-20.2f, 32.8f, CityDistrict.TownHallPlaza),      // 26 Enter Grand Plaza (SW)

                // Act 4: Expanded Grand Festival Plaza Serpentine (41.6m x 17.0m) -> PREFEITURA Teatro
                new CityWaypoint(-20.0f, 36.2f, CityDistrict.TownHallPlaza),      // 27 Pass Sakura SW west
                new CityWaypoint(-17.4f, 36.2f, CityDistrict.TownHallPlaza),      // 28 Keep clearance from the later return leg.
                new CityWaypoint(-15.2f, 35.8f, CityDistrict.TownHallPlaza),      // 29 Drop into SW pocket
                new CityWaypoint(-15.0f, 33.4f, CityDistrict.TownHallPlaza),      // 30 SW pocket south turn
                new CityWaypoint(-11.4f, 33.4f, CityDistrict.TownHallPlaza),      // 31 SW pocket east turn
                new CityWaypoint(-10.8f, 37.8f, CityDistrict.TownHallPlaza),      // 32 Climb east of SW pocket
                new CityWaypoint(-17.4f, 38.4f, CityDistrict.TownHallPlaza),      // 33 Pass under West Statue
                new CityWaypoint(-17.6f, 42.6f, CityDistrict.TownHallPlaza),      // 34 Pass behind West Statue
                new CityWaypoint(-15.0f, 45.0f, CityDistrict.TownHallPlaza),      // 35 Pass over West Statue
                new CityWaypoint( -8.8f, 44.8f, CityDistrict.TownHallPlaza),      // 36 East toward West-Fountain corridor
                new CityWaypoint( -6.8f, 35.2f, CityDistrict.TownHallPlaza),      // 37 Drop south between West Statue & Fountain
                new CityWaypoint(  6.2f, 34.4f, CityDistrict.TownHallPlaza),      // 38 Cross under Central Fountain
                new CityWaypoint(  5.8f, 39.6f, CityDistrict.TownHallPlaza),      // 39 Climb east side of Fountain
                new CityWaypoint(  8.8f, 39.8f, CityDistrict.TownHallPlaza),      // 40 Step east
                new CityWaypoint(  9.2f, 34.0f, CityDistrict.TownHallPlaza),      // 41 Drop south again
                new CityWaypoint( 14.2f, 33.6f, CityDistrict.TownHallPlaza),      // 42 Cross east under East Statue
                new CityWaypoint( 18.0f, 39.0f, CityDistrict.TownHallPlaza),      // 43 Climb outer east of East Statue
                new CityWaypoint( 18.0f, 43.0f, CityDistrict.TownHallPlaza),      // 44 Pass behind East Statue
                new CityWaypoint( 14.2f, 44.8f, CityDistrict.TownHallPlaza),      // 45 Pass over East Statue
                new CityWaypoint(  9.2f, 43.4f, CityDistrict.TownHallPlaza),      // 46 Curve west toward Fountain north
                new CityWaypoint(  8.4f, 45.2f, CityDistrict.TownHallPlaza),      // 47 Step north of Fountain
                new CityWaypoint(  0.0f, 45.6f, CityDistrict.TownHallPlaza),      // 48 Cross over Central Fountain
                new CityWaypoint(  0.0f, 49.0f, CityDistrict.TownHallPlaza),      // 49 SAIDA -> TEATRO
                new CityWaypoint(  0.0f, 51.8f, CityDistrict.TownHallPlaza)       // 50 PREFEITURA / TEATRO GOAL
            };

            // 1. Unified Raised City Blocks (+0.26m): 4 outer promenade edges + 8 side housing blocks + 3 central islands
            //    Expanded Grand Festival Fountain Plaza occupies X:-20.8..+20.8, Z:32.0..49.0 (sealed flush against outer walls!)
            var sidewalks = new List<CitySidewalkSegment>
            {
                // Outer Perimeter Promenade
                new CitySidewalkSegment("sw_perim_south",   0.0f, -2.6f, 48.0f,  2.8f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_perim_north",   0.0f, 61.6f, 48.0f,  2.8f, CityDistrict.TownHallPlaza),
                new CitySidewalkSegment("sw_perim_west",  -22.6f, 29.5f,  2.8f, 67.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_perim_east",   22.6f, 29.5f,  2.8f, 67.0f, CityDistrict.ResidentialQuarter),

                // 4 West Raised Housing Blocks (X: -19.2 .. -8.0)
                new CitySidewalkSegment("sw_w1_humble",   -13.6f,  6.0f, 11.2f, 10.4f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_w2_cottage",  -13.6f, 17.8f, 11.2f,  7.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_w3_midtown",  -13.6f, 27.4f, 11.2f,  6.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_w5_north",    -13.6f, 56.1f, 11.2f,  8.2f, CityDistrict.TownHallPlaza),

                // 4 East Raised Housing Blocks (X: +8.0 .. +19.2)
                new CitySidewalkSegment("sw_e1_humble",    13.6f,  6.0f, 11.2f, 10.4f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_e2_cottage",   13.6f, 17.8f, 11.2f,  7.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_e3_midtown",   13.6f, 27.4f, 11.2f,  6.0f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_e5_north",     13.6f, 56.1f, 11.2f,  8.2f, CityDistrict.TownHallPlaza),

                // 3 Central Median Spine Islands (X: -3.8 .. +3.8)
                new CitySidewalkSegment("sw_c1_park",       0.0f,  4.2f,  7.6f,  6.8f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_c2_cottage",    0.0f, 16.8f,  7.6f,  5.6f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_c3_tower",      0.0f, 27.4f,  7.6f,  5.4f, CityDistrict.ResidentialQuarter)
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

                // --- Row 3 West (Single-row block directly south of the Grand Festival Plaza; w3_low2_se = CASA 2!) ---
                Place("w3_house_sw",  CityBuildingKind.House,      -16.8f, 27.4f, 1.5f, 1.5f, 2.3f, 4.8f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_h22_s",     CityBuildingKind.House22,    -13.5f, 27.4f, 1.6f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("w3_low2_se",   CityBuildingKind.LowHouse2,  -10.2f, 27.4f, 1.6f, 1.4f, 2.2f, 3.8f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 3 East (Single-row block directly south of the Grand Festival Plaza) ---
                Place("e3_low_sw",    CityBuildingKind.LowHouse,    10.4f, 27.4f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_house2_s",  CityBuildingKind.House2,      13.8f, 27.4f, 1.5f, 1.5f, 2.5f, 5.2f, 180f, CityDistrict.ResidentialQuarter),
                Place("e3_h22_se",    CityBuildingKind.House22,     17.0f, 27.4f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.ResidentialQuarter),

                // --- Row 5 West (North Flanking PREFEITURA Block: Z 52.0..60.2) ---
                Place("w5_low_nw",    CityBuildingKind.LowHouse,   -16.8f, 58.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_n",     CityBuildingKind.House22,    -13.5f, 58.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_house_ne",  CityBuildingKind.House,      -10.2f, 58.0f, 1.5f, 1.5f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_sw",    CityBuildingKind.House22,    -16.8f, 54.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_low2_s",    CityBuildingKind.LowHouse2,  -13.5f, 54.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("w5_h22_se",    CityBuildingKind.House22,    -10.2f, 54.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),

                // --- Row 5 East (North Flanking PREFEITURA Block: Z 52.0..60.2) ---
                Place("e5_bldg_w",    CityBuildingKind.Building,    10.2f, 56.0f, 1.5f, 1.6f, 2.9f, 6.2f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_low_n",     CityBuildingKind.LowHouse,    13.8f, 58.0f, 1.5f, 1.4f, 2.1f, 3.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_h22_ne",    CityBuildingKind.House22,     17.0f, 58.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_h22_s",     CityBuildingKind.House22,     13.8f, 54.0f, 1.5f, 1.4f, 2.2f, 4.6f, 180f, CityDistrict.TownHallPlaza),
                Place("e5_apt_se",    CityBuildingKind.ApartmentBuilding, 17.0f, 54.0f, 1.8f, 1.5f, 2.4f, 4.2f, 180f, CityDistrict.TownHallPlaza),

                // --- Central Median Spine Showcase Buildings ---
                Place("c2_cottage",   CityBuildingKind.House22,      0.0f, 16.5f, 1.6f, 1.4f, 2.4f, 4.8f, 180f, CityDistrict.HumbleAlley),
                Place("c3_building",  CityBuildingKind.Building,     0.0f, 27.4f, 1.6f, 1.5f, 2.8f, 5.8f, 180f, CityDistrict.ResidentialQuarter),

                // --- Top Crown: PREFEITURA (City Hall / Teatro) ---
                Place("c5_city_hall", CityBuildingKind.CityHall,     0.0f, 56.4f, 4.0f, 3.6f, 4.5f, 9.0f, 180f, CityDistrict.TownHallPlaza)
            };

            // 3. Autonomous roaming nocturnal crowds across the boulevards & bustling inside the Grand Festival Plaza
            var pedestrians = new List<CityPedestrianSpec>
            {
                new CityPedestrianSpec("ped_01", -6.2f,  4.8f, -6.2f, 10.5f, 1.60f, 4.2f, 0.36f, 0.0f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_02",  6.2f,  4.0f,  6.2f, 11.0f, 1.75f, 4.4f, 0.36f, 1.2f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_03", -5.2f, 12.6f,  5.2f, 12.6f, 1.95f, 4.6f, 0.38f, 0.4f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_04",  6.2f, 15.0f,  6.2f, 22.5f, 2.05f, 4.8f, 0.40f, 1.9f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_05",  5.2f, 22.8f, -5.2f, 22.8f, 2.15f, 4.8f, 0.40f, 0.7f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_06", -15.5f, 35.5f,-15.5f, 41.0f, 1.85f, 4.4f, 0.38f, 2.4f, CityDistrict.TownHallPlaza),
                new CityPedestrianSpec("ped_07",  15.5f, 35.5f, 15.5f, 41.0f, 1.85f, 4.4f, 0.38f, 1.1f, CityDistrict.TownHallPlaza),
                new CityPedestrianSpec("ped_08", -4.5f, 44.6f,  4.5f, 44.6f, 1.90f, 4.4f, 0.36f, 0.2f, CityDistrict.TownHallPlaza),
                new CityPedestrianSpec("ped_09", -6.0f, 34.4f,  6.0f, 34.4f, 1.80f, 4.2f, 0.36f, 1.6f, CityDistrict.TownHallPlaza),
                new CityPedestrianSpec("ped_10",  8.0f, 38.0f,  8.0f, 41.2f, 1.75f, 4.2f, 0.36f, 2.9f, CityDistrict.TownHallPlaza)
            };

            // 4. Warm street lanterns lining the outer perimeter, grand boulevards & PREFEITURA square
            var lanterns = new List<CityWaypoint>
            {
                // Grand Boulevards & Central Spine (tucked cleanly onto raised island/block corners, never obstructing the road!)
                new CityWaypoint(-8.35f, 5.8f, CityDistrict.HumbleAlley), // Near-side curb: car cue stays visible in portrait.
                new CityWaypoint( 3.5f,  2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 0.0f,  7.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-3.4f, 14.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 3.4f, 14.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-3.4f, 24.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 3.4f, 24.8f, CityDistrict.ResidentialQuarter),
                // 4 clean corner lanterns framing the expanded Grand Plaza Fountain (0, 40.5)
                new CityWaypoint(-3.4f, 37.2f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 3.4f, 37.2f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-3.4f, 43.8f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 3.4f, 43.8f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-10.0f, 40.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 10.0f, 40.5f, CityDistrict.TownHallPlaza),

                // PREFEITURA Plaza lanterns (shifted +5m north with expanded plaza)
                new CityWaypoint(-4.2f, 50.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 4.2f, 50.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-5.0f, 54.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 5.0f, 54.4f, CityDistrict.TownHallPlaza),

                // Outer Perimeter Promenade Lanterns (North, South, West, East)
                new CityWaypoint(-16.0f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( -6.2f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(  6.2f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint( 16.0f, -2.4f, CityDistrict.HumbleAlley),
                new CityWaypoint(-16.0f, 61.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 16.0f, 61.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-22.4f,  6.0f, CityDistrict.HumbleAlley),
                new CityWaypoint(-22.4f, 17.8f, CityDistrict.HumbleAlley),
                new CityWaypoint(-21.55f, 30.6f, CityDistrict.ResidentialQuarter), // Near-side promenade: plaza entry cue.
                new CityWaypoint(-22.4f, 40.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-22.4f, 56.1f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 22.4f,  6.0f, CityDistrict.HumbleAlley),
                new CityWaypoint( 22.4f, 17.8f, CityDistrict.HumbleAlley),
                new CityWaypoint( 22.4f, 29.4f, CityDistrict.ResidentialQuarter),
                new CityWaypoint( 22.4f, 40.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 22.4f, 56.1f, CityDistrict.TownHallPlaza)
            };

            // 5. Diegetic Street Blockers (cars, flower carts, crowds, crates):
            // - ZERO invisible walls anywhere! Every closed street or locked act is sealed by a REAL, approachable 3D object.
            // - Stage-progressive true-route blockers open with "Fome de ouvido" ONLY during their active act,
            // 5. Diegetic street and plaza blockers. Essential closures are already parked or gathered;
            //    progress must never be required for an obstacle sealing a shortcut to exist.
            var streetBlockers = new List<CityStreetBlocker>
            {
                // --- ACT 1: CASA DA YUNA -> CASA 1 (with Island 1/2 detour) ---
                new CityStreetBlocker("blk_route_01_car",    CityBlockerKind.VintageCar,   -5.9f,  6.8f, 1.90f, 0.76f,  90f, true,   3.2f,  0.0f, CityDistrict.HumbleAlley, CityStoryStage.GoingToCasa1),
                // Stationary pedestrian huddle + divider seal going straight north at Z=11.0 during Act 1, forcing the Island 1 West detour!
                new CityStreetBlocker("blk_act1_detour_huddle", CityBlockerKind.CrowdCluster, 6.2f, 11.0f, 2.15f, 0.52f,  0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley, null, CityStoryStage.GoingToCasa1, isDynamic: false, triggerMinProgress: 3, stagingOffsetX: -2.8f, stagingOffsetZ: 0.0f, visibleUntilStage: CityStoryStage.GoingToCasa1),
                new CityStreetBlocker("blk_act1_detour_divider", CityBlockerKind.CrowdCluster, 2.25f, 11.0f, 1.85f, 0.52f,  0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley, null, CityStoryStage.GoingToCasa1, isDynamic: false, triggerMinProgress: 3, stagingOffsetX: 0.0f, stagingOffsetZ: 0.0f, visibleUntilStage: CityStoryStage.GoingToCasa1),
                // Flower cart on the Island 2 south crossing opens for 2s with "Fome de ouvido" in Act 1 & Act 2
                new CityStreetBlocker("blk_route_02_cart",   CityBlockerKind.FlowerCart,    0.0f, 12.6f, 0.72f, 1.85f,   0f, true,   0.0f, -2.5f, CityDistrict.HumbleAlley, null, earmuffClearUntilStage: CityStoryStage.GoingToCasa2, minOpenProgress: 5),

                // --- ACT 2: CASA 1 -> OUTER EAST -> ISLAND 2 FIGURE-8 -> ISLAND 3 -> CASA 2 ---
                // Parked car seals the north shortcut from the start; only Act 2 can open it (forces the SE loop in Act 1).
                new CityStreetBlocker("blk_act2_casa1_north_car", CityBlockerKind.VintageCar, 5.9f, 18.8f, 1.90f, 0.76f, 90f, true,  -3.6f,  0.0f, CityDistrict.ResidentialQuarter, CityStoryStage.GoingToCasa2, null, isDynamic: false, triggerMinProgress: 10, stagingOffsetX: -4.0f, stagingOffsetZ: 0.0f, minOpenProgress: 14),
                // Festival cart seals Outer East Street during Act 2 between sw_e1_humble and sw_perim_east (opens for 2s with earmuffs)
                new CityStreetBlocker("blk_act2_east_cart",  CityBlockerKind.FlowerCart,   20.2f, 10.2f, 1.00f, 0.72f,  90f, true,  -2.6f,  0.0f, CityDistrict.HumbleAlley, CityStoryStage.GoingToCasa2, null, isDynamic: false, triggerMinProgress: 12, stagingOffsetX: -3.2f, stagingOffsetZ: 0.0f),
                // Pedestrian huddle on West Blvd west of Island 2 (closed in Act 1, parts for 2s with earmuffs in Act 2!)
                new CityStreetBlocker("blk_route_03_crowd",  CityBlockerKind.CrowdCluster, -6.2f, 17.5f, 2.20f, 0.52f,   0f, true,  -2.6f,  0.0f, CityDistrict.ResidentialQuarter, CityStoryStage.GoingToCasa2, minOpenProgress: 16),
                // Vintage car + south curb barricade seal Cross-Ave 2 over Island 2 (Z: 19.6..24.7) with zero flank gap!
                new CityStreetBlocker("blk_route_04_car",    CityBlockerKind.VintageCar,   -3.80f, 23.10f, 0.76f, 1.62f,  0f, true,   0.0f,  4.2f, CityDistrict.ResidentialQuarter, CityStoryStage.GoingToCasa2, null, isDynamic: false, triggerMinProgress: 15, stagingOffsetX: 0.0f, stagingOffsetZ: 5.0f, visibleUntilStage: CityStoryStage.GoingToCasa2, minOpenProgress: 17),
                // Piloto A (Sérgio, 2026-12-22): a barricada de caixas/barris
                // virou pedestres passeando — patrulha curta em X sobre a
                // mesma pegada em Z (a cobertura do flanco não muda).
                new CityStreetBlocker("blk_route_04_south_flank", CityBlockerKind.CrowdCluster, -3.80f, 20.40f, 0.54f, 1.05f, 90f, false, 0.0f, 0.0f, CityDistrict.ResidentialQuarter, null, null, visibleUntilStage: CityStoryStage.GoingToCasa2, patrolAmplitudeX: 0.9f, patrolPeriodSeconds: 7f),
                // Pedestrian huddle above Island 3 (parts for 2s with earmuffs in Act 2)
                new CityStreetBlocker("blk_act2_isl3_huddle", CityBlockerKind.CrowdCluster, 0.0f, 31.15f, 0.52f, 1.05f, 90f, true,   0.0f, -1.6f, CityDistrict.ResidentialQuarter, CityStoryStage.GoingToCasa2, null, isDynamic: false, triggerMinProgress: 18, stagingOffsetX: 2.6f, stagingOffsetZ: 0.0f, minOpenProgress: 19),

                // --- ACT 3: REAR SEAL AFTER EXITING CASA 2 (anchored cleanly between sw_w2_cottage Z=21.6 and sw_w3_midtown Z=24.4) ---
                new CityStreetBlocker("blk_seal_casa2_east", CityBlockerKind.VintageCar,   -8.40f, 23.00f, 0.76f, 1.60f,   0f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter, null, CityStoryStage.GoingToTheater, isDynamic: false, triggerMinProgress: 23, stagingOffsetX: 0.0f, stagingOffsetZ: 5.5f),

                // --- ACT 4: GRAND FESTIVAL PLAZA DYNAMIC BOTTLENECKS (4 dynamic obstacles opening 2s with "Fome de ouvido"!) ---
                new CityStreetBlocker("blk_plaza_01_cart",   CityBlockerKind.FlowerCart,  -13.2f, 33.4f, 0.72f, 1.25f,   0f, true,   0.0f,  1.80f, CityDistrict.TownHallPlaza, CityStoryStage.GoingToTheater, CityStoryStage.GoingToTheater, isDynamic: false, triggerMinProgress: 26, stagingOffsetX: 0.0f, stagingOffsetZ: 1.50f),
                new CityStreetBlocker("blk_plaza_02_crowd",  CityBlockerKind.CrowdCluster, -6.8f, 39.8f, 1.65f, 0.52f,   0f, true,   2.2f,  0.0f, CityDistrict.TownHallPlaza, CityStoryStage.GoingToTheater, CityStoryStage.GoingToTheater, isDynamic: false, triggerMinProgress: 33, stagingOffsetX: 0.0f, stagingOffsetZ: -2.4f),
                new CityStreetBlocker("blk_plaza_03_cart",   CityBlockerKind.FlowerCart,   11.8f, 33.6f, 0.72f, 1.25f,   0f, true,   0.0f,  1.9f, CityDistrict.TownHallPlaza, CityStoryStage.GoingToTheater, CityStoryStage.GoingToTheater, isDynamic: false, triggerMinProgress: 38, stagingOffsetX: 0.0f, stagingOffsetZ: 1.8f),
                new CityStreetBlocker("blk_route_06_crowd",  CityBlockerKind.CrowdCluster,  0.0f, TheaterGateZ, 2.40f, 0.54f,   0f, true,   3.0f,  0.0f, CityDistrict.TownHallPlaza, CityStoryStage.GoingToTheater, CityStoryStage.GoingToTheater, isDynamic: false, triggerMinProgress: 44, stagingOffsetX: 0.0f, stagingOffsetZ: -2.2f),

                // --- FIXED GRAND PLAZA FESTIVAL SERPENTINE WALLS (sculpt the exact user-drawn labyrinth channels!) ---
                new CityStreetBlocker("blk_plaza_wall_sw_pocket", CityBlockerKind.StreetCrates, -13.2f, 36.95f, 0.48f, 0.70f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_west_sep",  CityBlockerKind.StreetCrates,  -9.0f, 39.2f, 0.48f, 2.75f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_sw_cut",    CityBlockerKind.StreetCrates,  -9.0f, 34.4f, 0.48f, 1.75f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_nw_cut",    CityBlockerKind.StreetCrates,  -4.8f, 46.8f, 0.48f, 2.05f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_east_pin",  CityBlockerKind.StreetCrates,   7.4f, 36.8f, 0.44f, 2.10f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_east_sep",  CityBlockerKind.StreetCrates,  11.8f, 38.6f, 0.48f, 1.80f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_east_bar",  CityBlockerKind.StreetCrates,   8.2f, 41.6f, 2.35f, 0.44f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_plaza_wall_ne_cut",    CityBlockerKind.StreetCrates,   5.2f, 47.4f, 0.48f, 1.45f, 0f, false, 0.0f, 0.0f, CityDistrict.TownHallPlaza),

                // --- DECOY ROUTE BLOCKERS (seal ONLY truly unmapped outer/cross junctions — zero blocking of active labyrinth streets!) ---
                new CityStreetBlocker("blk_decoy_01_crates", CityBlockerKind.StreetCrates, 14.2f, 12.6f, 0.54f, 2.05f,   0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_07_car",    CityBlockerKind.VintageCar,  -19.20f, 12.6f, 0.76f, 1.60f,  0f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_09_crowd",  CityBlockerKind.CrowdCluster,-14.5f, -0.1f, 0.52f, 1.05f,  90f, false,  0.0f,  0.0f, CityDistrict.HumbleAlley),
                new CityStreetBlocker("blk_decoy_10_car",    CityBlockerKind.VintageCar,  -19.75f, 50.6f, 1.45f, 0.76f, 90f, false,  0.0f,  0.0f, CityDistrict.TownHallPlaza),
                new CityStreetBlocker("blk_decoy_12_crates", CityBlockerKind.StreetCrates, 14.2f, 50.6f, 0.54f, 1.85f,   0f, false,  0.0f,  0.0f, CityDistrict.TownHallPlaza),
                // Piloto A (Sérgio, 2026-12-22): a barricada do canto oeste
                // da entrada da praça virou um carro atravessando em
                // patrulha — quem entra pela beirada oeste espera ele ir.
                new CityStreetBlocker("blk_plaza_entry_west_car",CityBlockerKind.VintageCar,-14.2f, 31.15f,1.90f, 0.76f,  90f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter, patrolAmplitudeX: 3.0f, patrolPeriodSeconds: 12f),
                new CityStreetBlocker("blk_decoy_16_plaza_e",CityBlockerKind.FloristStall, 14.3f, 31.6f, 1.05f, 0.85f,   0f, false,  0.0f,  0.0f, CityDistrict.ResidentialQuarter)
            };

            CityStreetGateCatalog.AddStreetPortals(streetBlockers);
            CityTheaterQueueCatalog.ReplacePlazaBarriers(streetBlockers);
            CityBlockerGeometry.NormalizeModelFootprints(streetBlockers);

            // 6. Storybook Street Trees, Benches, Flower Planters, Bollards & Crates matching the concept map
            var streetProps = new List<CityStreetPropPlacement>
            {
                // Former redundant gates remain as sidewalk scenery, clear of the street passage.
                new CityStreetPropPlacement("outer_east_south_crates", CityStreetPropKind.WoodenCrateCluster, 22.4f, 6.0f, 15f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("outer_east_north_crates", CityStreetPropKind.WoodenCrateCluster, 22.4f, 17.5f, 30f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("outer_west_north_crates", CityStreetPropKind.WoodenCrateCluster, -22.4f, 27.0f, -15f, CityDistrict.ResidentialQuarter),
                // Central Pocket Park (Island 1: benches, twin trees & planters)
                new CityStreetPropPlacement("park_tree_s",     CityStreetPropKind.StreetTree,    0.0f,  3.2f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_tree_n",     CityStreetPropKind.StreetTree,    0.0f,  5.2f,  45f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_bench_w",    CityStreetPropKind.StoneBench,   -2.1f,  4.2f,  90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_bench_e",    CityStreetPropKind.StoneBench,    2.1f,  4.2f, -90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_planter_n",  CityStreetPropKind.FlowerPlanter, 0.0f,  6.6f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("park_planter_s",  CityStreetPropKind.FlowerPlanter, 0.0f,  1.4f,   0f, CityDistrict.HumbleAlley),

                // Island 2, 3, 4 Planters & Benches
                new CityStreetPropPlacement("c2_planter_w",    CityStreetPropKind.FlowerPlanter,-2.4f, 18.8f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c2_planter_e",    CityStreetPropKind.FlowerPlanter, 2.4f, 18.8f,   0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("c3_planter_nw",   CityStreetPropKind.FlowerPlanter,-2.6f, 28.6f,   0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("c3_planter_ne",   CityStreetPropKind.FlowerPlanter, 2.6f, 28.6f,   0f, CityDistrict.ResidentialQuarter),

                // Expanded Grand Festival Plaza 4 Cherry Blossom Corners + Benches
                new CityStreetPropPlacement("plaza_sakura_sw", CityStreetPropKind.StreetTree,    -18.6f, 33.8f,  15f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_sakura_nw", CityStreetPropKind.StreetTree,    -18.6f, 47.2f,  50f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_sakura_se", CityStreetPropKind.StreetTree,     18.6f, 33.8f,  85f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_sakura_ne", CityStreetPropKind.StreetTree,     18.6f, 47.2f, 120f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_fbench_sw", CityStreetPropKind.StoneBench,    -19.8f, 44.6f,  90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_fbench_se", CityStreetPropKind.StoneBench,     19.8f, 44.6f, -90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_fbench_s",  CityStreetPropKind.StoneBench,     -2.0f, 32.5f,   0f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_fbench_se2",CityStreetPropKind.StoneBench,      2.0f, 32.5f,   0f, CityDistrict.TownHallPlaza),

                // PREFEITURA Plaza Benches & Front Planters (shifted +5m north)
                new CityStreetPropPlacement("plaza_bench_w",   CityStreetPropKind.StoneBench,   -5.2f, 52.4f,  90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_bench_e",   CityStreetPropKind.StoneBench,    5.2f, 52.4f, -90f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_planter_w", CityStreetPropKind.FlowerPlanter,-2.4f, 49.8f,   0f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("plaza_planter_e", CityStreetPropKind.FlowerPlanter, 2.4f, 49.8f,   0f, CityDistrict.TownHallPlaza),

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

                new CityStreetPropPlacement("tree_n_1",  CityStreetPropKind.StreetTree, -22.2f, 61.4f, 15f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_2",  CityStreetPropKind.StreetTree, -11.2f, 61.4f, 45f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_3",  CityStreetPropKind.StreetTree,  11.2f, 61.4f, 75f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_n_4",  CityStreetPropKind.StreetTree,  22.2f, 61.4f, 20f, CityDistrict.TownHallPlaza),

                new CityStreetPropPlacement("tree_w_1",  CityStreetPropKind.StreetTree, -22.4f, 12.6f, 10f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_w_2",  CityStreetPropKind.StreetTree, -22.4f, 23.0f, 50f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_w_3",  CityStreetPropKind.StreetTree, -22.4f, 37.5f, 80f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_w_4",  CityStreetPropKind.StreetTree, -22.4f, 50.7f, 25f, CityDistrict.TownHallPlaza),

                new CityStreetPropPlacement("tree_e_1",  CityStreetPropKind.StreetTree,  22.4f, 12.6f, 35f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_e_2",  CityStreetPropKind.StreetTree,  22.4f, 23.0f, 65f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("tree_e_3",  CityStreetPropKind.StreetTree,  22.4f, 37.5f, 95f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("tree_e_4",  CityStreetPropKind.StreetTree,  22.4f, 50.7f, 40f, CityDistrict.TownHallPlaza),

                // Block Pocket Trees (kept outside the Grand Plaza)
                new CityStreetPropPlacement("tree_blk_w1", CityStreetPropKind.StreetTree, -13.6f, 10.6f, 15f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_e1", CityStreetPropKind.StreetTree,  13.6f, 10.6f, 45f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_w2", CityStreetPropKind.StreetTree, -18.2f, 21.0f, 70f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("tree_blk_e2", CityStreetPropKind.StreetTree,  18.2f, 21.0f, 20f, CityDistrict.HumbleAlley)
            };

            const float goalX = 0.0f;
            const float goalZ = 51.8f;
            const float casa1X = 10.0f;
            const float casa1Z = 15.9f;
            const float casa2X = -10.2f;
            const float casa2Z = 25.1f;

            var checkpointLamps = new List<CityWaypoint>
            {
                new CityWaypoint(casa1X + 1.35f, casa1Z + 0.15f, CityDistrict.HumbleAlley),
                new CityWaypoint(casa2X + 1.35f, casa2Z + 0.15f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(goalX - 2.6f,   goalZ + 0.4f,   CityDistrict.TownHallPlaza),
                new CityWaypoint(goalX + 2.6f,   goalZ + 0.4f,   CityDistrict.TownHallPlaza)
            };

            var plazaBanners = new List<CityWaypoint>
            {
                new CityWaypoint(-3.4f,  48.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 3.4f,  48.4f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-3.4f,  32.6f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 3.4f,  32.6f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-20.0f, 40.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint( 20.0f, 40.5f, CityDistrict.TownHallPlaza)
            };

            return new CityMazeCatalog(
                minX: -21.0f,
                maxX:  21.0f,
                minZ:  -1.0f,
                maxZ:  60.0f,
                startX: -15.4f,
                startZ:  12.6f,
                goalX:   goalX,
                goalZ:   goalZ,
                goalRadius: 3.4f,
                nandaPlazaX: 1.5f,
                nandaPlazaZ: 53.0f,
                roundaboutX: 0.0f,
                roundaboutZ: 40.5f,
                casa1X:  casa1X,
                casa1Z:  casa1Z,
                casa2X:  casa2X,
                casa2Z:  casa2Z,
                buildings: buildings,
                pedestrians: pedestrians,
                goldenPath: goldenPath,
                streetLanterns: lanterns,
                sidewalks: sidewalks,
                streetProps: streetProps,
                streetBlockers: streetBlockers,
                checkpointLamps: checkpointLamps,
                plazaBanners: plazaBanners);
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
