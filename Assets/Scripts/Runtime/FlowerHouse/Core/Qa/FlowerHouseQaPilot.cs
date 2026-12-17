using System;
using YunaLegend.Shared.Core;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Opt-in deterministic QA Auto-Play pilot for "A Casa de Flores".
    /// Guides Nanda along the obstacle-free conservatory aisle around the central octagonal island
    /// to the North Exit (0, 32.8), keeping a tight leash on Yuna with automatic anti-stall recovery.
    /// </summary>
    public sealed class FlowerHouseQaPilot : IStageQaPilot<FlowerHouseSimulation, FlowerHouseInputFrame>
    {
        private static readonly (float X, float Z)[] GuideRoute =
        {
            ( 0.0f,  5.8f),
            ( 6.6f, 11.2f),
            ( 7.8f, 16.5f),
            ( 2.2f, 21.6f),
            ( 0.0f, 25.0f),
            ( 0.0f, 27.9f)
        };

        private int _waypointIndex;
        private float _stallTimer;
        private float _lastGirlX;
        private float _lastGirlZ;

        public void Reset()
        {
            _waypointIndex = 0;
            _stallTimer = 0f;
            _lastGirlX = 0f;
            _lastGirlZ = 0f;
        }

        public FlowerHouseInputFrame Decide(FlowerHouseSimulation run, float dt)
        {
            if (run == null || run.IsComplete)
            {
                return default;
            }

            // Advance waypoint cleanly when Yuna reaches or passes it
            while (_waypointIndex < GuideRoute.Length - 1)
            {
                var wp = GuideRoute[_waypointIndex];
                float gdx = wp.X - run.GirlX;
                float gdz = wp.Z - run.GirlZ;
                float distSq = gdx * gdx + gdz * gdz;
                if (distSq <= 2.6f * 2.6f || (run.GirlZ >= wp.Z + 0.6f && Math.Abs(gdx) <= 3.6f))
                {
                    _waypointIndex++;
                }
                else
                {
                    break;
                }
            }

            // Track if Yuna is stalled (e.g., stuck admiring or looping near a rare orchid)
            float movedSq = (run.GirlX - _lastGirlX) * (run.GirlX - _lastGirlX)
                + (run.GirlZ - _lastGirlZ) * (run.GirlZ - _lastGirlZ);
            if (movedSq < 0.0004f)
            {
                _stallTimer += dt;
            }
            else
            {
                _stallTimer = 0f;
            }
            _lastGirlX = run.GirlX;
            _lastGirlZ = run.GirlZ;

            var target = GuideRoute[_waypointIndex];
            float distToGirl = run.DistanceBetweenFairyAndGirl();

            float desiredX;
            float desiredZ;

            if (run.GirlState == GirlHerdingState.Distracted && distToGirl > 3.2f)
            {
                // Swoop right back beside Yuna before calling so she reliably locks onto Nanda!
                desiredX = run.GirlX;
                desiredZ = run.GirlZ;
            }
            else
            {
                // Stay at an inviting, tight 2.8m leash ahead of Yuna along the clear corridor toward the next waypoint
                float tx = target.X - run.GirlX;
                float tz = target.Z - run.GirlZ;
                float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
                if (tLen > 2.8f)
                {
                    desiredX = run.GirlX + (tx / tLen) * 2.8f;
                    desiredZ = run.GirlZ + (tz / tLen) * 2.8f;
                }
                else
                {
                    desiredX = target.X;
                    desiredZ = target.Z;
                }
            }

            float dx = desiredX - run.FairyX;
            float dz = desiredZ - run.FairyZ;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            float moveX = len > 0.22f ? dx / len : 0f;
            float moveZ = len > 0.22f ? dz / len : 0f;

            bool needsCall = (run.GirlState == GirlHerdingState.Distracted
                    || run.FocusRemaining < 2.2f
                    || _stallTimer > 1.2f)
                && distToGirl <= FlowerHouseSimulation.CallRadius * 0.85f
                && run.CallCooldownRemaining <= 0f;

            if (needsCall)
            {
                _stallTimer = 0f;
            }

            return new FlowerHouseInputFrame(moveX, moveZ, altitudeInput: 0f, callPressed: needsCall);
        }
    }
}
