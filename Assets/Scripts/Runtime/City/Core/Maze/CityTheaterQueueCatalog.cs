using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>Festival visitors form the plaza passages while waiting for the theater.</summary>
    public static class CityTheaterQueueCatalog
    {
        public static void ReplacePlazaBarriers(List<CityStreetBlocker> blockers)
        {
            // Replace old rectangular interior walls with the visible, route-derived human enclosure.
            blockers.RemoveAll(blocker => blocker.Id.StartsWith("blk_plaza_wall_", System.StringComparison.Ordinal));
            int originalCount = 0;
            foreach (CityStreetBlocker source in blockers)
            {
                if ((source.CenterZ >= 32f || source.District == CityDistrict.TownHallPlaza) && source.Id != "blk_plaza_01_cart")
                {
                    originalCount += CityOrganicCrowdLayout.GetCount(2f * System.Math.Max(source.HalfWidth, source.HalfDepth));
                }
            }
            int remaining = originalCount / 2;
            int sourceRemaining = originalCount;
            for (int i = 0; i < blockers.Count; i++)
            {
                CityStreetBlocker source = blockers[i];
                bool isPlaza = source.CenterZ >= 32f || source.District == CityDistrict.TownHallPlaza;
                if (!isPlaza || source.Id == "blk_plaza_01_cart")
                {
                    continue;
                }

                var fullQueue = CityOrganicCrowdLayout.CreateQueue(2f * System.Math.Max(source.HalfWidth, source.HalfDepth),
                    2f * System.Math.Min(source.HalfWidth, source.HalfDepth), CityCrowdVariation.StableSeed(source.Id));
                int count = (int)System.Math.Round((double)remaining * fullQueue.Count / sourceRemaining);
                remaining -= count;
                sourceRemaining -= fullQueue.Count;
                var people = CityOrganicCrowdLayout.SelectDistributed(fullQueue, count);
                blockers[i] = new CityStreetBlocker(
                    source.Id, CityBlockerKind.CrowdQueue,
                    source.CenterX, source.CenterZ, source.HalfWidth, source.HalfDepth,
                    source.YawDegrees, source.ClearsWithEarmuffs, source.SlideOffsetX, source.SlideOffsetZ,
                    source.District, source.EarmuffClearStage, source.VisibleFromStage,
                    source.IsDynamic, source.TriggerMinProgress, source.StagingOffsetX, source.StagingOffsetZ,
                    source.VisibleUntilStage, source.EarmuffClearUntilStage, source.MinOpenProgress, people);
            }
        }
    }
}
