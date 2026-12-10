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

            // Open Casa 1 / Casa 2 door immediately when standing in front of it
            if (run.CanOpenDoor)
            {
                return new CityInputFrame(0f, 0f, false, false, openDoor: true);
            }

            // Trigger "Fome de ouvido" right before reaching a stage-active bottleneck (timed for the 2.0s active window!)
            bool nearTrueBlocker = false;
            if (!run.IsEarmuffActive)
            {
                var blockers = run.Catalog.StreetBlockers;
                for (int i = 0; i < blockers.Count; i++)
                {
                    if (!blockers[i].CanOpenInStage(run.StoryStage) || !run.IsBlockerPhysicallyBlocking(i)) continue;
                    float bdx = blockers[i].CenterX - run.PlayerX;
                    float bdz = blockers[i].CenterZ - run.PlayerZ;
                    if ((bdx * bdx + bdz * bdz) <= 2.85f * 2.85f)
                    {
                        nearTrueBlocker = true;
                        break;
                    }
                }
            }

            bool triggerEarmuffs =
                run.EarmuffState == CityEarmuffState.Ready &&
                (nearTrueBlocker || run.Overload >= 0.45f);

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
                if ((dx * dx + dz * dz) <= 0.75f * 0.75f)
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

            // Walk along the foreground wooden floor to the ladder, then climb straight up into the moonlit skylight
            if (!catRoom.IsClimbingLadder && !catRoom.IsNearLadder)
            {
                float moveX = catRoom.LadderX > catRoom.YunaX ? 1f : -1f;
                return new CityInputFrame(moveX, 0f, false, false);
            }

            return new CityInputFrame(0f, 1f, triggerEarmuffs: true, advanceDialogue: false);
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
