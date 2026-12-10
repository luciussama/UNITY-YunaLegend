using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Visible festival barriers seal street mouths; no virtual route restriction.</summary>
    public static class CityStreetGateCatalog
    {
        public static void AddStreetPortals(List<CityStreetBlocker> blockers)
        {
            AddGate(blockers, "blk_portal_home_east", -10.6f, 12.6f, 0.48f, 1.40f, CityStoryStage.GoingToCasa1);
            AddGate(blockers, "blk_portal_south_crossing", 0f, -0.1f, 0.48f, 0.92f, CityStoryStage.GoingToCasa1);
            AddGate(blockers, "blk_portal_east_boulevard_south", 6.2f, 4.5f, 2.15f, 0.48f, null, CityStoryStage.GoingToCasa2);
            AddGate(blockers, "blk_portal_park_north", 0f, 9.4f, 0.48f, 1.80f, CityStoryStage.GoingToCasa1);
            AddGate(blockers, "blk_portal_southeast", 13.8f, -0.1f, 0.48f, 0.92f, CityStoryStage.GoingToCasa2);
            AddGate(blockers, "blk_portal_outer_east_south", 20.2f, 6f, 0.98f, 0.48f, CityStoryStage.GoingToCasa2);
            AddGate(blockers, "blk_portal_outer_east_north", 20.2f, 17.5f, 0.98f, 0.48f, CityStoryStage.GoingToCasa2);
            AddGate(blockers, "blk_portal_east_crossing", 14f, 22.8f, 0.48f, 1.42f, CityStoryStage.GoingToCasa2);
            AddGate(blockers, "blk_portal_west_boulevard_north", -6.2f, 27f, 2.15f, 0.48f, CityStoryStage.GoingToCasa2, minOpenProgress: 20);
            AddGate(blockers, "blk_portal_east_boulevard_north", 6.2f, 27f, 2.15f, 0.48f, CityStoryStage.GoingToCasa2, minOpenProgress: 18);
            AddGate(blockers, "blk_portal_casa2_approach", -8.8f, 22.8f, 0.48f, 1.42f, CityStoryStage.GoingToCasa2, minOpenProgress: 21);
            AddGate(blockers, "blk_portal_casa2_west", -14f, 22.8f, 0.48f, 1.42f, CityStoryStage.GoingToTheater);
            AddGate(blockers, "blk_portal_outer_west_north", -20.2f, 27f, 0.98f, 0.48f, CityStoryStage.GoingToTheater);
            AddGate(blockers, "blk_portal_plaza_entry", -20.0f, 32.4f, 1.02f, 0.38f, CityStoryStage.GoingToTheater);

            // Complete the south edge (anchored into sw_perim_east at X>=21.2) and the two theater gate flanks.
            AddWall(blockers, "blk_festival_south_edge", 1.35f, 32.30f, 20.25f, 0.28f);
            AddWall(blockers, "blk_theater_gate_west_flank", -4.55f, CityMazeCatalog.TheaterGateZ, 2.17f, 0.54f);
            AddWall(blockers, "blk_theater_gate_east_flank", 4.55f, CityMazeCatalog.TheaterGateZ, 2.17f, 0.54f);
        }

        private static void AddGate(
            List<CityStreetBlocker> blockers, string id, float x, float z, float halfWidth,
            float halfDepth, CityStoryStage? clearStage, CityStoryStage? clearUntilStage = null,
            int minOpenProgress = 0)
        {
            bool spansX = halfWidth >= halfDepth;
            float slideX = spansX ? halfWidth * 2f + 0.8f : 0f;
            float slideZ = spansX ? 0f : halfDepth * 2f + 0.8f;
            blockers.Add(new CityStreetBlocker(
                id, CityBlockerKind.StreetCrates, x, z, halfWidth, halfDepth, spansX ? 0f : 90f,
                true, slideX, slideZ, CityDistrict.ResidentialQuarter, clearStage,
                earmuffClearUntilStage: clearUntilStage, minOpenProgress: minOpenProgress));
        }

        private static void AddWall(
            List<CityStreetBlocker> blockers, string id, float x, float z, float halfWidth, float halfDepth)
        {
            blockers.Add(new CityStreetBlocker(
                id, CityBlockerKind.StreetCrates, x, z, halfWidth, halfDepth, 0f,
                false, 0f, 0f, CityDistrict.TownHallPlaza));
        }
    }
}
