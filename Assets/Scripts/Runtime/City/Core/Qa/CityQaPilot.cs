using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Deterministic opt-in QA pilot for Phase 08 (City_Gameplay).
    /// Navigates the nocturnal 3D labyrinth along the GoldenPath waypoints,
    /// activates "Fome de ouvido" when noise/overload rises, and completes the PREFEITURA ending.
    /// </summary>
    public sealed class CityQaPilot
    {
        private int _waypointIndex;
        private float _dialogueCooldown;

        public int CurrentWaypointIndex => _waypointIndex;

        public void Reset()
        {
            _waypointIndex = 0;
            _dialogueCooldown = 0f;
        }

        public CityInputFrame Decide(CityRun run, float dt)
        {
            if (run == null)
            {
                return default;
            }

            if (run.Phase == CityPhase.Opening || run.Phase == CityPhase.Ending)
            {
                _dialogueCooldown -= dt;
                bool advance = false;
                if (_dialogueCooldown <= 0f)
                {
                    advance = true;
                    _dialogueCooldown = 0.25f;
                }

                return new CityInputFrame(0f, 0f, false, advance);
            }

            if (run.Phase == CityPhase.Complete)
            {
                return default;
            }

            // Trigger "Fome de ouvido" when approaching a closed noise barrier, exposed to noise, or starting out
            bool nearClosedBarrier = false;
            if (!run.IsEarmuffActive)
            {
                var barriers = run.Catalog.NoiseBarriers;
                for (int i = 0; i < barriers.Count; i++)
                {
                    float bdx = barriers[i].CenterX - run.PlayerX;
                    float bdz = barriers[i].CenterZ - run.PlayerZ;
                    if ((bdx * bdx + bdz * bdz) <= 4.2f * 4.2f)
                    {
                        nearClosedBarrier = true;
                        break;
                    }
                }
            }

            bool triggerEarmuffs =
                run.EarmuffState == CityEarmuffState.Ready &&
                (nearClosedBarrier || run.Overload >= 0.22f || run.AmbientNoiseIntensity >= 0.25f || run.EarmuffActivationsCount == 0);

            if (run.Phase == CityPhase.OverwhelmedPause)
            {
                return new CityInputFrame(0f, 0f, triggerEarmuffs, false);
            }

            var path = run.Catalog.GoldenPath;
            while (_waypointIndex < path.Count - 1)
            {
                CityWaypoint wp = path[_waypointIndex];
                float dx = wp.X - run.PlayerX;
                float dz = wp.Z - run.PlayerZ;
                if ((dx * dx + dz * dz) <= 1.25f * 1.25f)
                {
                    _waypointIndex++;
                }
                else
                {
                    break;
                }
            }

            CityWaypoint target = path[Math.Min(_waypointIndex, path.Count - 1)];
            float dirX = target.X - run.PlayerX;
            float dirZ = target.Z - run.PlayerZ;
            float len = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (len > 0.01f)
            {
                dirX /= len;
                dirZ /= len;
            }

            return new CityInputFrame(dirX, dirZ, triggerEarmuffs, false);
        }
    }
}
