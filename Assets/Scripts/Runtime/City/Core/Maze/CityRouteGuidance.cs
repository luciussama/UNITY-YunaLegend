using System;

namespace YunaLegend.City.Core
{
    /// <summary>Local sequential guidance. Revisited streets cannot select a waypoint from another act.</summary>
    public sealed class CityRouteGuidance
    {
        private readonly CityMazeCatalog _catalog;
        private CityStoryStage _stage;

        public int WaypointIndex { get; private set; }

        public CityRouteGuidance(CityMazeCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Reset();
        }

        public void Reset()
        {
            _stage = CityStoryStage.GoingToCasa1;
            WaypointIndex = 0;
        }

        public void Update(float x, float z, CityStoryStage stage, int nextBarrierWaypoint)
        {
            if (_stage != stage)
            {
                _stage = stage;
                WaypointIndex = GetFirstWaypoint(stage);
            }

            int last = Math.Min(GetLastWaypoint(stage), nextBarrierWaypoint);
            while (WaypointIndex < last)
            {
                CityWaypoint target = _catalog.GoldenPath[WaypointIndex];
                float dx = target.X - x;
                float dz = target.Z - z;
                if (dx * dx + dz * dz > 0.85f * 0.85f)
                {
                    break;
                }

                WaypointIndex++;
            }
        }

        private static int GetFirstWaypoint(CityStoryStage stage)
        {
            switch (stage)
            {
                case CityStoryStage.GoingToCasa2:
                    return 10;
                case CityStoryStage.GoingToTheater:
                    return 24;
                default:
                    return 0;
            }
        }

        private int GetLastWaypoint(CityStoryStage stage)
        {
            switch (stage)
            {
                case CityStoryStage.GoingToCasa1:
                    return 9;
                case CityStoryStage.GoingToCasa2:
                    return 23;
                default:
                    return _catalog.GoldenPath.Count - 1;
            }
        }
    }
}
