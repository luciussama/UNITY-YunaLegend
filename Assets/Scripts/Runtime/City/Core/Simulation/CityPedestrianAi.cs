using System;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Pure deterministic street-roaming AI for nocturnal city pedestrians.
    /// Replaces fixed 1D rails with free navigation across the entire city street network:
    /// - Roams organically along cobblestone streets and decides turns at open intersections.
    /// - Probes multiple escape angles whenever blocked by buildings, props, lanterns, solid blockers, or peers,
    ///   guaranteeing no pedestrian ever gets trapped in place.
    /// - Automatically walks through true-route street blockers whenever Yuna activates her "Fome de ouvido".
    /// </summary>
    public static class CityPedestrianAi
    {
        private static readonly float[] ProbeSteps = { 0.65f, 1.25f, 2.0f, 3.0f, 4.2f };

        public delegate bool ObstacleProbe(float x, float z, float radius);

        private const float LookAheadDist = 0.88f;
        private const float TurnPauseSeconds = 0.16f;
        private const float MinDecisionInterval = 2.0f;
        private const float MaxDecisionInterval = 4.4f;
        private const float PeerMinDistance = CityRun.PedestrianRadius * 2.05f;

        // Candidate turn offsets relative to current heading: prefer 90 deg street turns, then 45/135, then 180 reverse
        private static readonly float[] EscapeAnglesRad =
        {
             1.5707963f,  // +90 deg
            -1.5707963f,  // -90 deg
             0.7853982f,  // +45 deg
            -0.7853982f,  // -45 deg
             2.3561945f,  // +135 deg
            -2.3561945f,  // -135 deg
             3.1415927f,  // 180 deg reverse
             0.0f
        };

        private static readonly float[] CardinalDirX = { 1f, -1f, 0f, 0f };
        private static readonly float[] CardinalDirZ = { 0f, 0f, 1f, -1f };

        public static void Initialize(
            CityPedestrianState state,
            CityPedestrianSpec spec,
            int index,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked)
        {
            state.RngState = (uint)(0x9E3779B9u ^ ((uint)(index + 1) * 2654435761u) ^ (uint)(spec.PhaseOffset * 1000f));
            if (state.RngState == 0u)
            {
                state.RngState = 1337u + (uint)index;
            }

            // Pick initial direction along the nearest open street axis
            float segDx = spec.EndX - spec.StartX;
            float segDz = spec.EndZ - spec.StartZ;
            float segLen = (float)Math.Sqrt(segDx * segDx + segDz * segDz);
            float initDx = segLen > 0.01f ? segDx / segLen : 0f;
            float initDz = segLen > 0.01f ? segDz / segLen : 1f;

            // Snap to clean street axis and verify it isn't immediately pointing into a wall/blocker
            SnapToBestInitialDirection(state, initDx, initDz, catalog, isBlocked);

            state.FacingX = state.DirX;
            state.FacingZ = state.DirZ;
            state.DecisionCooldown = NextRange(state, 1.2f, 3.0f);
            state.StuckTimer = 0f;
            state.TurnPauseTimer = 0f;
            state.SpeedNormalized = 0f;
            state.WalkPhase = spec.PhaseOffset * 6.283185f;
        }

        public static bool TryChooseIntersectionTurn(
            CityPedestrianState state,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked,
            CityPedestrianState[] allPedestrians,
            int selfIndex,
            CitySpatialIndex peers = null)
        {
            float leftX = -state.DirZ;
            float leftZ = state.DirX;
            float rightX = state.DirZ;
            float rightZ = -state.DirX;

            float straightScore = ScoreDirection(state.X, state.Z, state.DirX, state.DirZ, catalog, isBlocked, allPedestrians, selfIndex, peers);
            float leftScore = ScoreDirection(state.X, state.Z, leftX, leftZ, catalog, isBlocked, allPedestrians, selfIndex, peers);
            float rightScore = ScoreDirection(state.X, state.Z, rightX, rightZ, catalog, isBlocked, allPedestrians, selfIndex, peers);

            bool leftOpen = leftScore >= 3.2f;
            bool rightOpen = rightScore >= 3.2f;
            if (!leftOpen && !rightOpen)
            {
                state.DecisionCooldown = NextRange(state, 0.9f, 1.8f);
                return false;
            }

            // Natural 42% chance to turn at an open intersection so pedestrians explore all streets organically
            float roll = NextFloat01(state);
            if (straightScore >= 3.0f && roll > 0.42f)
            {
                state.DecisionCooldown = NextRange(state, MinDecisionInterval, MaxDecisionInterval);
                return false;
            }

            float chosenX;
            float chosenZ;
            if (leftOpen && rightOpen)
            {
                bool pickLeft = NextFloat01(state) < 0.5f;
                chosenX = pickLeft ? leftX : rightX;
                chosenZ = pickLeft ? leftZ : rightZ;
            }
            else if (leftOpen)
            {
                chosenX = leftX;
                chosenZ = leftZ;
            }
            else
            {
                chosenX = rightX;
                chosenZ = rightZ;
            }

            ApplyNewDirection(state, chosenX, chosenZ, briefPause: false);
            state.DecisionCooldown = NextRange(state, MinDecisionInterval, MaxDecisionInterval);
            return true;
        }

        public static bool IsPathBlockedAhead(
            CityPedestrianState state,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked,
            CityPedestrianState[] allPedestrians,
            int selfIndex,
            CitySpatialIndex peers = null)
        {
            float probeX = state.X + state.DirX * LookAheadDist;
            float probeZ = state.Z + state.DirZ * LookAheadDist;
            if (IsPointBlocked(probeX, probeZ, catalog, isBlocked, allPedestrians, selfIndex, peers))
            {
                return true;
            }

            return false;
        }

        public static void ChooseEscapeDirection(
            CityPedestrianState state,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked,
            CityPedestrianState[] allPedestrians,
            int selfIndex,
            CitySpatialIndex peers = null)
        {
            float bestScore = -1e9f;
            float bestX = -state.DirX;
            float bestZ = -state.DirZ;

            // 1) Evaluate relative angles (90 deg turns preferred over 180 deg U-turn when open)
            for (int i = 0; i < EscapeAnglesRad.Length; i++)
            {
                float angle = EscapeAnglesRad[i];
                float cos = (float)Math.Cos(angle);
                float sin = (float)Math.Sin(angle);
                float candX = state.DirX * cos - state.DirZ * sin;
                float candZ = state.DirX * sin + state.DirZ * cos;

                float score = ScoreDirection(state.X, state.Z, candX, candZ, catalog, isBlocked, allPedestrians, selfIndex, peers);
                // Prefer perpendicular street turns over immediate U-turn when both are open
                if (i == 0 || i == 1) score += 0.45f;
                else if (i == 6) score -= 0.15f;
                else if (i == 7) score -= 2.5f; // Avoid staying stuck in the blocked forward heading

                score += NextFloat01(state) * 0.25f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestX = candX;
                    bestZ = candZ;
                }
            }

            // 2) Also evaluate exact cardinal street axes so pedestrians align cleanly with the city grid
            for (int i = 0; i < 4; i++)
            {
                float cx = CardinalDirX[i];
                float cz = CardinalDirZ[i];
                float dot = cx * state.DirX + cz * state.DirZ;
                if (dot > 0.85f)
                {
                    continue; // Skip blocked current direction
                }

                float score = ScoreDirection(state.X, state.Z, cx, cz, catalog, isBlocked, allPedestrians, selfIndex, peers) + 0.55f;
                score += NextFloat01(state) * 0.25f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestX = cx;
                    bestZ = cz;
                }
            }

            ApplyNewDirection(state, bestX, bestZ, briefPause: true);
            state.DecisionCooldown = NextRange(state, 1.4f, 3.2f);
            state.StuckTimer = 0f;
        }

        private static void SnapToBestInitialDirection(
            CityPedestrianState state,
            float preferredX,
            float preferredZ,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked)
        {
            float bestScore = -1e9f;
            float bestX = preferredX;
            float bestZ = preferredZ;

            for (int i = 0; i < 4; i++)
            {
                float cx = CardinalDirX[i];
                float cz = CardinalDirZ[i];
                float alignment = (cx * preferredX + cz * preferredZ) * 0.8f;
                float score = ScoreDirection(state.X, state.Z, cx, cz, catalog, isBlocked, null, -1) + alignment;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestX = cx;
                    bestZ = cz;
                }
            }

            state.DirX = bestX;
            state.DirZ = bestZ;
        }

        private static void ApplyNewDirection(CityPedestrianState state, float dx, float dz, bool briefPause)
        {
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 1e-4f)
            {
                state.DirX = dx / len;
                state.DirZ = dz / len;
                state.FacingX = state.DirX;
                state.FacingZ = state.DirZ;
            }

            if (briefPause)
            {
                state.TurnPauseTimer = TurnPauseSeconds;
            }
        }

        private static float ScoreDirection(
            float x,
            float z,
            float dirX,
            float dirZ,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked,
            CityPedestrianState[] allPedestrians,
            int selfIndex,
            CitySpatialIndex peers = null)
        {
            // Ray-probe at increasing distances to find how far open street extends in this direction
            float clearDist = 0f;
            float streetBonus = 0f;

            for (int i = 0; i < ProbeSteps.Length; i++)
            {
                float d = ProbeSteps[i];
                float px = x + dirX * d;
                float pz = z + dirZ * d;

                if (IsPointBlocked(px, pz, catalog, isBlocked, allPedestrians, selfIndex, peers))
                {
                    break;
                }

                clearDist = d;
                if (catalog.ResolveGroundSurface(px, pz) == CityGroundSurface.CobblestoneStreet)
                {
                    streetBonus += 0.45f;
                }
            }

            return clearDist + streetBonus;
        }

        private static bool IsPointBlocked(
            float x,
            float z,
            CityMazeCatalog catalog,
            ObstacleProbe isBlocked,
            CityPedestrianState[] allPedestrians,
            int selfIndex,
            CitySpatialIndex peers = null)
        {
            float margin = CityRun.PedestrianRadius + 0.15f;
            if (x < catalog.MinX + margin || x > catalog.MaxX - margin ||
                z < catalog.MinZ + margin || z > catalog.MaxZ - margin)
            {
                return true;
            }

            if (isBlocked(x, z, CityRun.PedestrianRadius))
            {
                return true;
            }

            if (allPedestrians != null)
            {
                float minDistSq = PeerMinDistance * PeerMinDistance;
                for (int i = peers == null ? 0 : peers.Next(x, z, PeerMinDistance);
                    i >= 0 && i < allPedestrians.Length;
                    i = peers == null ? i + 1 : peers.Next(x, z, PeerMinDistance, i))
                {
                    if (i == selfIndex)
                    {
                        continue;
                    }

                    float dx = x - allPedestrians[i].X;
                    float dz = z - allPedestrians[i].Z;
                    if ((dx * dx + dz * dz) < minDistSq)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static float NextFloat01(CityPedestrianState state)
        {
            uint x = state.RngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state.RngState = x;
            return (x & 0x00FFFFFFu) / 16777216f;
        }

        private static float NextRange(CityPedestrianState state, float min, float max)
        {
            return min + (max - min) * NextFloat01(state);
        }
    }
}
