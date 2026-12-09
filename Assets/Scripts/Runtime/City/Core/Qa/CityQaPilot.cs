using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Deterministic opt-in QA pilot for Phase 08 (City_Gameplay).
    /// Completes all 4 acts: Opening -> Casa da Yuna to Casa 1 -> 2.5D Cat Toy Room platforming to ceiling skylight
    /// -> Casa 2 Flower House cinematic -> Casa 3 Theater (PREFEITURA) ending.
    /// </summary>
    public sealed class CityQaPilot
    {
        private int _waypointIndex;
        private float _dialogueCooldown;
        private int _catPlatformStep;

        public int CurrentWaypointIndex => _waypointIndex;

        public void Reset()
        {
            _waypointIndex = 0;
            _dialogueCooldown = 0f;
            _catPlatformStep = 0;
        }

        public CityInputFrame Decide(CityRun run, float dt)
        {
            if (run == null)
            {
                return default;
            }

            if (run.Phase == CityPhase.Opening || run.Phase == CityPhase.FlowerHouseCinematic || run.Phase == CityPhase.Ending)
            {
                return AdvanceDialogue(dt);
            }

            if (run.Phase == CityPhase.CatRoomMiniStage)
            {
                return DecideCatRoom(run.CatRoom, dt);
            }

            if (run.Phase == CityPhase.Complete)
            {
                return default;
            }

            // Trigger "Fome de ouvido" when approaching a true-route street blocker or exposed to noise
            bool nearTrueBlocker = false;
            if (!run.IsEarmuffActive)
            {
                var blockers = run.Catalog.StreetBlockers;
                for (int i = 0; i < blockers.Count; i++)
                {
                    if (!blockers[i].ClearsWithEarmuffs) continue;
                    float bdx = blockers[i].CenterX - run.PlayerX;
                    float bdz = blockers[i].CenterZ - run.PlayerZ;
                    if ((bdx * bdx + bdz * bdz) <= 4.4f * 4.4f)
                    {
                        nearTrueBlocker = true;
                        break;
                    }
                }
            }

            bool triggerEarmuffs =
                run.EarmuffState == CityEarmuffState.Ready &&
                (nearTrueBlocker || run.Overload >= 0.25f || run.EarmuffActivationsCount == 0);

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
                if ((dx * dx + dz * dz) <= 1.35f * 1.35f)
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

        private CityInputFrame DecideCatRoom(CityCatRoomMiniStage catRoom, float dt)
        {
            if (catRoom.HasVisibleDialogue)
            {
                return AdvanceDialogue(dt);
            }

            // Ordered climb targets matching the 1-way cat tower / shelf platforms up to the skylight (0.68, 0.62)
            float[] targetXs = { 0.38f, 0.56f, 0.38f, 0.54f, 0.68f };
            float[] targetYs = { 0.24f, 0.34f, 0.43f, 0.54f, 0.62f };

            while (_catPlatformStep < targetYs.Length - 1 && catRoom.YunaY >= targetYs[_catPlatformStep] - 0.01f)
            {
                _catPlatformStep++;
            }

            float tx = targetXs[_catPlatformStep];
            float dx = tx - catRoom.YunaX;
            float moveX = Math.Abs(dx) > 0.015f ? Math.Sign(dx) : 0f;
            bool needJump = catRoom.IsGrounded && (catRoom.YunaY < targetYs[_catPlatformStep] - 0.02f) && Math.Abs(dx) < 0.20f;

            return new CityInputFrame(moveX, 0f, triggerEarmuffs: needJump, advanceDialogue: false);
        }

        private CityInputFrame AdvanceDialogue(float dt)
        {
            _dialogueCooldown -= dt;
            bool advance = false;
            if (_dialogueCooldown <= 0f)
            {
                advance = true;
                _dialogueCooldown = 0.20f;
            }

            return new CityInputFrame(0f, 0f, false, advance);
        }
    }
}
