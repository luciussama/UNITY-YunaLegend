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

        public IReadOnlyList<CityBuildingPlacement> Buildings { get; }
        public IReadOnlyList<CityPedestrianSpec> Pedestrians { get; }
        public IReadOnlyList<CityWaypoint> GoldenPath { get; }
        public IReadOnlyList<CityWaypoint> StreetLanterns { get; }
        public IReadOnlyList<CitySidewalkSegment> Sidewalks { get; }
        public IReadOnlyList<CityStreetPropPlacement> StreetProps { get; }
        public IReadOnlyList<CityNoiseBarrier> NoiseBarriers { get; }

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
            IReadOnlyList<CityBuildingPlacement> buildings,
            IReadOnlyList<CityPedestrianSpec> pedestrians,
            IReadOnlyList<CityWaypoint> goldenPath,
            IReadOnlyList<CityWaypoint> streetLanterns,
            IReadOnlyList<CitySidewalkSegment> sidewalks,
            IReadOnlyList<CityStreetPropPlacement> streetProps,
            IReadOnlyList<CityNoiseBarrier> noiseBarriers)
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
            Buildings = buildings;
            Pedestrians = pedestrians;
            GoldenPath = goldenPath;
            StreetLanterns = streetLanterns;
            Sidewalks = sidewalks;
            StreetProps = streetProps;
            NoiseBarriers = noiseBarriers;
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
            if (z < 14f)
            {
                return CityDistrict.HumbleAlley;
            }

            if (z < 36f)
            {
                return CityDistrict.ResidentialQuarter;
            }

            return CityDistrict.TownHallPlaza;
        }

        public bool IsOnSidewalkOrPlaza(float x, float z)
        {
            float dxPlaza = x - GoalX;
            float dzPlaza = z - (GoalZ + 1.0f);
            if ((dxPlaza * dxPlaza + dzPlaza * dzPlaza) <= 6.2f * 6.2f)
            {
                return true;
            }

            for (int i = 0; i < Sidewalks.Count; i++)
            {
                if (Sidewalks[i].Contains(x, z))
                {
                    return true;
                }
            }

            return false;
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

        public static CityMazeCatalog CreateDefault()
        {
            // Golden path winds through 3 distinct nocturnal districts:
            // 1) Beco Humilde (Z: 0 -> 14): gentle alley turn around humble houses
            // 2) Bairro Noturno (Z: 14 -> 36): Diablo-style 3D labyrinth where Yuna walks behind tall buildings
            // 3) Praca da PREFEITURA (Z: 36 -> 46): wide serene lantern-lit plaza
            var goldenPath = new List<CityWaypoint>
            {
                new CityWaypoint(-9.0f, 0.0f, CityDistrict.HumbleAlley),
                new CityWaypoint(-9.0f, 6.5f, CityDistrict.HumbleAlley),
                new CityWaypoint(-1.5f, 6.5f, CityDistrict.HumbleAlley),
                new CityWaypoint(-1.5f, 13.5f, CityDistrict.HumbleAlley),
                new CityWaypoint(7.5f, 13.5f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(7.5f, 22.0f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-5.5f, 22.0f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-5.5f, 30.5f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(2.0f, 30.5f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(2.0f, 37.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint(0.0f, 43.0f, CityDistrict.TownHallPlaza)
            };

            var buildings = new List<CityBuildingPlacement>
            {
                // --- District 1: Beco Humilde ---
                Place("b01_poor_left", CityBuildingKind.PoorHouse, -14.5f, 3.0f, 2.2f, 2.2f, 3.0f, 5.8f, 15f, CityDistrict.HumbleAlley),
                Place("b02_poor2_center", CityBuildingKind.PoorHouse2, -3.5f, 1.5f, 2.1f, 2.1f, 2.9f, 5.6f, -10f, CityDistrict.HumbleAlley),
                Place("b03_low_north", CityBuildingKind.LowHouse, -9.0f, 12.0f, 2.8f, 2.2f, 3.0f, 4.8f, 0f, CityDistrict.HumbleAlley),
                Place("b04_low2_east", CityBuildingKind.LowHouse2, 5.0f, 7.5f, 2.8f, 2.1f, 3.0f, 4.2f, -90f, CityDistrict.HumbleAlley),
                Place("b05_poor_border_e", CityBuildingKind.PoorHouse, 13.5f, 5.5f, 2.2f, 2.2f, 3.0f, 5.8f, 180f, CityDistrict.HumbleAlley),
                Place("b06_low_south", CityBuildingKind.LowHouse2, -14.5f, -3.5f, 2.6f, 2.0f, 2.8f, 4.0f, 90f, CityDistrict.HumbleAlley),

                // --- District 2: Bairro Noturno (Diablo-style 3D labyrinth & occlusion) ---
                Place("b07_house_west", CityBuildingKind.House, -14.5f, 18.0f, 2.2f, 2.2f, 3.1f, 6.2f, 90f, CityDistrict.ResidentialQuarter),
                Place("b08_building_mid_s", CityBuildingKind.Building, 1.5f, 17.8f, 1.8f, 1.6f, 3.4f, 6.8f, 0f, CityDistrict.ResidentialQuarter),
                Place("b09_house2_east", CityBuildingKind.House2, 13.5f, 18.0f, 1.8f, 1.9f, 3.3f, 6.5f, -90f, CityDistrict.ResidentialQuarter),
                Place("b10_apt_center", CityBuildingKind.ApartmentBuilding, 1.5f, 26.2f, 3.1f, 1.9f, 3.2f, 4.0f, 0f, CityDistrict.ResidentialQuarter),
                Place("b11_house22_west", CityBuildingKind.House22, -12.0f, 27.5f, 2.3f, 1.8f, 3.2f, 6.4f, 90f, CityDistrict.ResidentialQuarter),
                Place("b12_building_east_n", CityBuildingKind.Building, 12.5f, 28.0f, 1.9f, 1.6f, 3.5f, 7.0f, 180f, CityDistrict.ResidentialQuarter),
                Place("b13_house_nw", CityBuildingKind.House, -11.5f, 36.0f, 2.2f, 2.2f, 3.1f, 6.2f, 0f, CityDistrict.ResidentialQuarter),
                Place("b14_house2_ne", CityBuildingKind.House2, 8.8f, 35.5f, 1.8f, 1.9f, 3.2f, 6.4f, -15f, CityDistrict.ResidentialQuarter),

                // --- District 3: Praca da PREFEITURA ---
                Place("b15_city_hall", CityBuildingKind.CityHall, 0.0f, 50.5f, 4.2f, 4.0f, 4.8f, 9.6f, 180f, CityDistrict.TownHallPlaza),
                Place("b16_plaza_apt_w", CityBuildingKind.ApartmentBuilding, -13.5f, 45.5f, 3.0f, 1.9f, 3.1f, 3.9f, 75f, CityDistrict.TownHallPlaza),
                Place("b17_plaza_house22_e", CityBuildingKind.House22, 13.5f, 45.0f, 2.3f, 1.8f, 3.1f, 6.2f, -75f, CityDistrict.TownHallPlaza)
            };

            var pedestrians = new List<CityPedestrianSpec>
            {
                // District 1: gentle introduction to noisy crowd
                new CityPedestrianSpec("ped_01", -6.5f, 6.5f, 1.2f, 6.5f, 1.75f, 4.2f, 0.32f, 0.0f, CityDistrict.HumbleAlley),
                new CityPedestrianSpec("ped_02", -1.5f, 9.5f, -1.5f, 14.5f, 1.85f, 4.4f, 0.34f, 1.4f, CityDistrict.HumbleAlley),

                // District 2: denser nocturnal city streets
                new CityPedestrianSpec("ped_03", 3.0f, 13.5f, 10.0f, 13.5f, 2.10f, 4.8f, 0.38f, 0.5f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_04", 7.5f, 15.5f, 7.5f, 23.0f, 2.15f, 4.8f, 0.40f, 2.1f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_05", 5.5f, 22.0f, -6.0f, 22.0f, 2.20f, 5.0f, 0.42f, 0.8f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_06", -5.5f, 24.0f, -5.5f, 31.5f, 2.05f, 4.8f, 0.40f, 2.8f, CityDistrict.ResidentialQuarter),
                new CityPedestrianSpec("ped_07", -3.0f, 30.5f, 6.0f, 30.5f, 2.15f, 5.0f, 0.40f, 1.1f, CityDistrict.ResidentialQuarter),

                // District 3 entrance: last noisy crossing before the quiet square
                new CityPedestrianSpec("ped_08", -4.5f, 36.2f, 5.0f, 36.2f, 1.95f, 4.6f, 0.36f, 0.3f, CityDistrict.TownHallPlaza)
            };

            var lanterns = new List<CityWaypoint>
            {
                new CityWaypoint(-11.2f, 0.5f, CityDistrict.HumbleAlley),
                new CityWaypoint(-6.5f, 8.8f, CityDistrict.HumbleAlley),
                new CityWaypoint(1.2f, 11.2f, CityDistrict.HumbleAlley),
                new CityWaypoint(9.8f, 15.5f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(5.0f, 23.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-7.8f, 24.0f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-2.5f, 32.8f, CityDistrict.ResidentialQuarter),
                new CityWaypoint(-4.8f, 41.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint(4.8f, 41.5f, CityDistrict.TownHallPlaza),
                new CityWaypoint(-4.2f, 46.2f, CityDistrict.TownHallPlaza),
                new CityWaypoint(4.2f, 46.2f, CityDistrict.TownHallPlaza)
            };

            // Build raised warm brick/flagstone sidewalk corridors tracing Yuna's walkable route
            const float sidewalkWidth = 3.0f;
            var sidewalks = new List<CitySidewalkSegment>();
            for (int i = 0; i < goldenPath.Count - 1; i++)
            {
                CityWaypoint a = goldenPath[i];
                CityWaypoint b = goldenPath[i + 1];
                float midX = (a.X + b.X) * 0.5f;
                float midZ = (a.Z + b.Z) * 0.5f;
                float spanX = Math.Abs(b.X - a.X);
                float spanZ = Math.Abs(b.Z - a.Z);
                float segW = spanX >= spanZ ? (spanX + sidewalkWidth) : sidewalkWidth;
                float segD = spanZ > spanX ? (spanZ + sidewalkWidth) : sidewalkWidth;
                sidewalks.Add(new CitySidewalkSegment(
                    "sw_" + i,
                    midX,
                    midZ,
                    segW,
                    segD,
                    a.District));
            }

            // Additional branching urban alleys, cross-streets, and tempting side walkways between ALL houses
            // so the entire nocturnal neighborhood feels densely interconnected and the true route is NOT obvious
            var decoySidewalks = new[]
            {
                // District 1 branching alleys & south-east cross street
                new CitySidewalkSegment("sw_branch_01", 3.5f, 1.5f, 13.0f, 3.0f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_branch_02", 9.5f, 7.0f, 3.0f, 13.5f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_branch_03", -13.5f, 7.5f, 6.5f, 2.8f, CityDistrict.HumbleAlley),
                new CitySidewalkSegment("sw_branch_04", -4.5f, 16.0f, 3.0f, 8.0f, CityDistrict.HumbleAlley),

                // District 2 interconnected city blocks & decoy alleys between houses
                new CitySidewalkSegment("sw_branch_05", -9.5f, 17.5f, 8.5f, 2.9f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_06", -9.5f, 21.5f, 3.0f, 10.5f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_07", 12.5f, 13.5f, 7.5f, 2.9f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_08", 7.5f, 27.5f, 3.0f, 12.5f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_09", 9.0f, 22.5f, 8.0f, 2.9f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_10", 5.5f, 30.5f, 9.5f, 2.9f, CityDistrict.ResidentialQuarter),
                new CitySidewalkSegment("sw_branch_11", -11.5f, 31.5f, 7.5f, 2.9f, CityDistrict.ResidentialQuarter),

                // District 3 flanking plaza promenades
                new CitySidewalkSegment("sw_branch_12", -6.5f, 37.5f, 10.0f, 3.0f, CityDistrict.TownHallPlaza),
                new CitySidewalkSegment("sw_branch_13", 7.0f, 39.5f, 8.0f, 3.0f, CityDistrict.TownHallPlaza)
            };
            sidewalks.AddRange(decoySidewalks);

            // Sensory noise walls that physically block key passages when Yuna is WITHOUT "Fome de ouvido",
            // and dissolve/open when she activates her earmuffs
            var noiseBarriers = new List<CityNoiseBarrier>
            {
                new CityNoiseBarrier("barrier_01_alley",   -5.2f,  6.5f, 0.45f, 2.0f, 3.2f, CityDistrict.HumbleAlley),
                new CityNoiseBarrier("barrier_02_quarter",  2.8f, 13.5f, 0.45f, 2.1f, 3.4f, CityDistrict.ResidentialQuarter),
                new CityNoiseBarrier("barrier_03_midway",   1.5f, 22.0f, 0.45f, 2.1f, 3.4f, CityDistrict.ResidentialQuarter),
                new CityNoiseBarrier("barrier_04_upper",   -1.8f, 30.5f, 0.45f, 2.1f, 3.4f, CityDistrict.ResidentialQuarter),
                new CityNoiseBarrier("barrier_05_plaza",    2.0f, 35.8f, 2.20f, 0.45f, 3.4f, CityDistrict.TownHallPlaza)
            };

            // Handcrafted European sidewalk edge ornaments (flower planters, benches, mossy bollards, low stone walls, crates)
            var streetProps = new List<CityStreetPropPlacement>
            {
                // District 1: Beco Humilde
                new CityStreetPropPlacement("prop_d1_crates_01", CityStreetPropKind.WoodenCrateCluster, -11.4f, 1.8f, 12f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("prop_d1_planter_01", CityStreetPropKind.FlowerPlanter, -6.9f, 3.8f, 90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("prop_d1_bollard_01", CityStreetPropKind.MossyBollard, -10.8f, 8.2f, 0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("prop_d1_wall_01", CityStreetPropKind.LowStoneWall, -5.2f, 8.4f, 0f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("prop_d1_planter_02", CityStreetPropKind.FlowerPlanter, 0.5f, 8.6f, 90f, CityDistrict.HumbleAlley),
                new CityStreetPropPlacement("prop_d1_crates_02", CityStreetPropKind.WoodenCrateCluster, -3.5f, 11.8f, -18f, CityDistrict.HumbleAlley),

                // District 2: Bairro Noturno
                new CityStreetPropPlacement("prop_d2_bench_01", CityStreetPropKind.StoneBench, 3.2f, 11.6f, 0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_planter_01", CityStreetPropKind.FlowerPlanter, 9.5f, 13.0f, 90f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_bollard_01", CityStreetPropKind.MossyBollard, 9.4f, 19.2f, 0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_wall_01", CityStreetPropKind.LowStoneWall, 4.6f, 23.9f, 0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_planter_02", CityStreetPropKind.FlowerPlanter, -1.5f, 23.9f, 0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_bench_02", CityStreetPropKind.StoneBench, -7.6f, 26.5f, 90f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_bollard_02", CityStreetPropKind.MossyBollard, -7.4f, 32.2f, 0f, CityDistrict.ResidentialQuarter),
                new CityStreetPropPlacement("prop_d2_planter_03", CityStreetPropKind.FlowerPlanter, -1.8f, 32.4f, 0f, CityDistrict.ResidentialQuarter),

                // District 3: Praca da PREFEITURA
                new CityStreetPropPlacement("prop_d3_planter_w", CityStreetPropKind.FlowerPlanter, -5.4f, 40.6f, 25f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("prop_d3_planter_e", CityStreetPropKind.FlowerPlanter, 5.4f, 40.6f, -25f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("prop_d3_bench_w", CityStreetPropKind.StoneBench, -5.8f, 44.2f, 75f, CityDistrict.TownHallPlaza),
                new CityStreetPropPlacement("prop_d3_bench_e", CityStreetPropKind.StoneBench, 5.8f, 44.2f, -75f, CityDistrict.TownHallPlaza)
            };

            return new CityMazeCatalog(
                minX: -18.5f,
                maxX: 18.5f,
                minZ: -3.5f,
                maxZ: 55.5f,
                startX: -9.0f,
                startZ: 0.0f,
                goalX: 0.0f,
                goalZ: 43.0f,
                goalRadius: 3.4f,
                nandaPlazaX: 1.4f,
                nandaPlazaZ: 44.6f,
                buildings: buildings,
                pedestrians: pedestrians,
                goldenPath: goldenPath,
                streetLanterns: lanterns,
                sidewalks: sidewalks,
                streetProps: streetProps,
                noiseBarriers: noiseBarriers);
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
