using System;

namespace YunaLegend.City.Core
{
    /// <summary>Three review passages only; the rest of the stage awaits the visual pilot's approval.</summary>
    public static class CityRouteLightPolicy
    {
        private static readonly (string Id, CityStoryStage Stage)[] PilotPassages =
        {
            ("blk_route_01_car", CityStoryStage.GoingToCasa1),
            ("blk_route_02_cart", CityStoryStage.GoingToCasa1),
            ("blk_portal_plaza_entry", CityStoryStage.GoingToTheater)
        };

        public static bool IsPilotPassage(string barrierId, CityStoryStage stage)
        {
            foreach (var passage in PilotPassages)
            {
                if (passage.Id == barrierId && passage.Stage == stage)
                {
                    return true;
                }
            }

            return false;
        }

        public static int FindLantern(CityMazeCatalog catalog, int waypointIndex, float x, float z,
            float viewportAspect = 16f / 9f)
        {
            if (waypointIndex < 0 || waypointIndex >= catalog.GoldenPath.Count)
            {
                return -1;
            }

            CityWaypoint target = catalog.GoldenPath[waypointIndex];
            float dx = target.X - x;
            float dz = target.Z - z;
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            if (length < 0.05f)
            {
                return -1;
            }

            dx /= length;
            dz /= length;
            float lookAhead = Math.Min(4f, length);
            float focusX = x + dx * lookAhead;
            float focusZ = z + dz * lookAhead;
            float bestScore = float.MaxValue;
            int selected = -1;
            CityCameraPose camera = CityCameraFraming.Evaluate(x, z, viewportAspect, false, 0f);
            for (int i = 0; i < catalog.StreetLanterns.Count; i++)
            {
                CityWaypoint lamp = catalog.StreetLanterns[i];
                float lampX = lamp.X - x;
                float lampZ = lamp.Z - z;
                float along = lampX * dx + lampZ * dz;
                float lateral = Math.Abs(lampX * dz - lampZ * dx);
                float distanceSq = lampX * lampX + lampZ * lampZ;
                // Keep the same doorway-side reminder readable in the last meters past its post.
                if (along < -3f || along > length + 3.5f || lateral > 4.5f || distanceSq > 100f)
                {
                    continue;
                }

                if (!CityCameraFraming.IsPointVisible(lamp.X,
                    catalog.GetGroundElevation(lamp.X, lamp.Z) + 3.62f, lamp.Z, camera, viewportAspect))
                {
                    continue;
                }

                float focusDx = lamp.X - focusX;
                float focusDz = lamp.Z - focusZ;
                float score = focusDx * focusDx + focusDz * focusDz + lateral * lateral * 0.5f
                    + (along < 0f ? 25f : 0f);
                if (score < bestScore)
                {
                    bestScore = score;
                    selected = i;
                }
            }

            return selected;
        }
    }
}
