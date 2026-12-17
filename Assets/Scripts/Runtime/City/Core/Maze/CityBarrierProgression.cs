using System;
using System.Collections.Generic;

namespace YunaLegend.City.Core
{
    /// <summary>One ordered passage at a time. Distance and waypoint proximity cannot select a later gate.</summary>
    public sealed class CityBarrierProgression
    {
        private readonly CityMazeCatalog _catalog;
        private readonly List<(int Blocker, int TargetWaypoint, CityStoryStage Stage)> _steps =
            new List<(int, int, CityStoryStage)>();

        public int PassedCount { get; private set; }
        public int TotalCount => _steps.Count;
        public int NextBlockerIndex => PassedCount < _steps.Count ? _steps[PassedCount].Blocker : -1;
        public int NextTargetWaypointIndex => PassedCount < _steps.Count
            ? _steps[PassedCount].TargetWaypoint : _catalog.GoldenPath.Count - 1;
        public string NextBarrierId => NextBlockerIndex >= 0 ? _catalog.StreetBlockers[NextBlockerIndex].Id : string.Empty;

        public CityBarrierProgression(CityMazeCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Add("blk_portal_home_east", 1, CityStoryStage.GoingToCasa1);
            Add("blk_route_01_car", 2, CityStoryStage.GoingToCasa1);
            Add("blk_portal_south_crossing", 3, CityStoryStage.GoingToCasa1);
            Add("blk_portal_east_boulevard_south", 4, CityStoryStage.GoingToCasa1);
            Add("blk_portal_park_north", 5, CityStoryStage.GoingToCasa1);
            Add("blk_route_02_cart", 7, CityStoryStage.GoingToCasa1);

            Add("blk_portal_east_boulevard_south", 11, CityStoryStage.GoingToCasa2);
            Add("blk_portal_southeast", 12, CityStoryStage.GoingToCasa2);
            Add("blk_act2_east_cart", 13, CityStoryStage.GoingToCasa2);
            Add("blk_portal_east_crossing", 14, CityStoryStage.GoingToCasa2);
            Add("blk_act2_casa1_north_car", 15, CityStoryStage.GoingToCasa2);
            Add("blk_route_02_cart", 16, CityStoryStage.GoingToCasa2);
            Add("blk_route_03_crowd", 17, CityStoryStage.GoingToCasa2);
            Add("blk_route_04_car", 18, CityStoryStage.GoingToCasa2);
            Add("blk_portal_east_boulevard_north", 19, CityStoryStage.GoingToCasa2);
            Add("blk_act2_isl3_huddle", 20, CityStoryStage.GoingToCasa2);
            Add("blk_portal_west_boulevard_north", 21, CityStoryStage.GoingToCasa2);
            Add("blk_portal_casa2_approach", 22, CityStoryStage.GoingToCasa2);

            Add("blk_portal_casa2_west", 25, CityStoryStage.GoingToTheater);
            Add("blk_portal_plaza_entry", 26, CityStoryStage.GoingToTheater);
            Add("blk_plaza_01_cart", 31, CityStoryStage.GoingToTheater);
            Add("blk_plaza_02_crowd", 37, CityStoryStage.GoingToTheater);
            Add("blk_plaza_03_cart", 42, CityStoryStage.GoingToTheater);
            Add("blk_route_06_crowd", 50, CityStoryStage.GoingToTheater);
        }

        public void Reset()
        {
            PassedCount = 0;
        }

        public void AdvanceToStage(CityStoryStage stage)
        {
            while (PassedCount < _steps.Count && _steps[PassedCount].Stage < stage)
            {
                PassedCount++;
            }
        }

        public bool IsNext(int blockerIndex, CityStoryStage stage)
        {
            return PassedCount < _steps.Count && _steps[PassedCount].Stage == stage
                && _steps[PassedCount].Blocker == blockerIndex;
        }

        public bool IsStageComplete(CityStoryStage stage)
        {
            return PassedCount >= _steps.Count || _steps[PassedCount].Stage > stage;
        }

        public bool IsOnApproachSide(float x, float z)
        {
            if (PassedCount >= _steps.Count)
            {
                return false;
            }

            var step = _steps[PassedCount];
            CityStreetBlocker gate = _catalog.StreetBlockers[step.Blocker];
            CityWaypoint from = _catalog.GoldenPath[step.TargetWaypoint - 1];
            CityWaypoint to = _catalog.GoldenPath[step.TargetWaypoint];
            bool crossingX = Math.Abs(to.X - from.X) > Math.Abs(to.Z - from.Z);
            float sign = crossingX ? Math.Sign(to.X - from.X) : Math.Sign(to.Z - from.Z);
            return ((crossingX ? x - gate.CenterX : z - gate.CenterZ) * sign) < 0f;
        }

        public bool TryAdvance(float previousX, float previousZ, float x, float z, CityStoryStage stage)
        {
            if (PassedCount >= _steps.Count || _steps[PassedCount].Stage != stage)
            {
                return false;
            }

            var step = _steps[PassedCount];
            CityStreetBlocker gate = _catalog.StreetBlockers[step.Blocker];
            CityWaypoint from = _catalog.GoldenPath[step.TargetWaypoint - 1];
            CityWaypoint to = _catalog.GoldenPath[step.TargetWaypoint];
            bool crossingX = Math.Abs(to.X - from.X) > Math.Abs(to.Z - from.Z);
            float sign = crossingX ? Math.Sign(to.X - from.X) : Math.Sign(to.Z - from.Z);
            float center = crossingX ? gate.CenterX : gate.CenterZ;
            float oldCoordinate = crossingX ? previousX : previousZ;
            float coordinate = crossingX ? x : z;
            float lateral = crossingX ? z - gate.CenterZ : x - gate.CenterX;
            float halfDepth = crossingX ? gate.HalfWidth : gate.HalfDepth;
            float halfSpan = crossingX ? gate.HalfDepth : gate.HalfWidth;
            float farEdge = halfDepth + CityRun.PlayerRadius + 0.06f;
            if ((oldCoordinate - center) * sign >= farEdge || (coordinate - center) * sign < farEdge
                || Math.Abs(lateral) > halfSpan + CityRun.PlayerRadius)
            {
                return false;
            }

            PassedCount++;
            return true;
        }

        private void Add(string id, int targetWaypoint, CityStoryStage stage)
        {
            for (int i = 0; i < _catalog.StreetBlockers.Count; i++)
            {
                if (_catalog.StreetBlockers[i].Id == id)
                {
                    _steps.Add((i, targetWaypoint, stage));
                    return;
                }
            }

            throw new ArgumentException("Missing ordered city barrier: " + id);
        }
    }
}
