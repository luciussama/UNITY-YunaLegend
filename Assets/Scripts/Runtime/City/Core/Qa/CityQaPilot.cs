using System;
using System.Collections.Generic;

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
        private readonly bool _auditGates;
        private readonly CityQaRouteProbe _routeProbe = new CityQaRouteProbe();
        private readonly CityQaEarmuffProbe _earmuffProbe = new CityQaEarmuffProbe();

        public int VerifiedWrongRouteCount => _routeProbe.VerifiedCount;
        public string LastVerifiedWrongRouteId => _routeProbe.LastVerifiedId;
        public string AuditFailure => !string.IsNullOrEmpty(_earmuffProbe.Failure)
            ? _earmuffProbe.Failure : _routeProbe.Failure;
        public bool VerifiedEarmuffTimeout => _earmuffProbe.IsVerified;
        private readonly HashSet<string> _checkedGates = new HashSet<string>();
        private float _blockedProbeSeconds;
        private string _probeGateId = string.Empty;

        public int VerifiedClosedGateCount => _checkedGates.Count;
        public string LastVerifiedGateId { get; private set; } = string.Empty;

        public CityQaPilot(bool auditGates = false)
        {
            _auditGates = auditGates;
        }

        public int CurrentWaypointIndex => _waypointIndex;

        public void Reset()
        {
            _waypointIndex = 0;
            _dialogueCooldown = 0f;
            _checkedGates.Clear();
            _routeProbe.Reset();
            _earmuffProbe.Reset();
            _blockedProbeSeconds = 0f;
            _probeGateId = string.Empty;
            LastVerifiedGateId = string.Empty;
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

            // If City_Gameplay resumed directly after FlowerHouse_Gameplay (GoingToTheater),
            // align the QA pilot cursor to Leg 3 (Casa 2 exit -> blk_portal_casa2_west -> Theater).
            if (run.StoryStage == CityStoryStage.GoingToTheater && _waypointIndex < 24)
            {
                _waypointIndex = 24;
            }

            if (_auditGates && _earmuffProbe.TryDecide(run, dt, out CityInputFrame timeoutInput))
            {
                return timeoutInput;
            }

            // Open Casa 1 / Casa 2 door immediately when standing in front of it
            if (run.CanOpenDoor)
            {
                return new CityInputFrame(0f, 0f, false, false, openDoor: true);
            }

            // Trigger "Fome de ouvido" right before reaching a stage-active bottleneck (timed for the mode active window: 1.8s Normal / 3.2s Easy)
            bool nearTrueBlocker = false;
            if (!run.IsEarmuffActive)
            {
                var blockers = run.Catalog.StreetBlockers;
                for (int i = 0; i < blockers.Count; i++)
                {
                    if (!run.CanOpenBlocker(i) || !run.IsBlockerPhysicallyBlocking(i))
                    {
                        continue;
                    }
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
                float reachRadius = run.StoryStage == CityStoryStage.GoingToTheater ? 0.30f : 0.75f;
                if ((dx * dx + dz * dz) <= reachRadius * reachRadius)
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

            if (_auditGates && _routeProbe.TryDecide(run, _waypointIndex, dt, out CityInputFrame probeInput))
            {
                return probeInput;
            }

            if (_auditGates && run.EarmuffState == CityEarmuffState.Ready)
            {
                int gateIndex = FindGateAhead(run, dirX, dirZ, len);
                if (gateIndex >= 0)
                {
                    string id = run.Catalog.StreetBlockers[gateIndex].Id;
                    if (!_checkedGates.Contains(id))
                    {
                        if (_probeGateId != id)
                        {
                            _probeGateId = id;
                            _blockedProbeSeconds = 0f;
                        }

                        triggerEarmuffs = false;
                        if (run.LastMovementBlockerId == id)
                        {
                            _blockedProbeSeconds += dt;
                        }
                        else
                        {
                            _blockedProbeSeconds = 0f;
                        }

                        if (_blockedProbeSeconds >= 0.25f)
                        {
                            _checkedGates.Add(id);
                            LastVerifiedGateId = id;
                            triggerEarmuffs = true;
                        }
                    }
                }
            }

            return new CityInputFrame(dirX, dirZ, triggerEarmuffs, false);
        }

        private static int FindGateAhead(CityRun run, float dirX, float dirZ, float targetDistance)
        {
            for (int i = 0; i < run.Catalog.StreetBlockers.Count; i++)
            {
                if (!run.CanOpenBlocker(i) || !run.IsBlockerPhysicallyBlocking(i))
                {
                    continue;
                }

                CityStreetBlocker gate = run.Catalog.StreetBlockers[i];
                float dx = gate.CenterX - run.PlayerX;
                float dz = gate.CenterZ - run.PlayerZ;
                float along = dx * dirX + dz * dirZ;
                float lateral = Math.Abs(dx * dirZ - dz * dirX);
                float span = Math.Abs(dirZ) * gate.HalfWidth + Math.Abs(dirX) * gate.HalfDepth;
                if (along > 0f && along < Math.Min(targetDistance + 0.3f, 3.2f)
                    && lateral <= span + CityRun.PlayerRadius)
                {
                    return i;
                }
            }

            return -1;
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
