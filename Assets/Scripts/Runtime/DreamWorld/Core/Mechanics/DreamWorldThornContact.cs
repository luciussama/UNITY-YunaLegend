using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Sweeps the complete contact envelope against the authored thorn branch bounds.
    /// Coordinates follow the stage convention: feet Y, with positive Y downward.
    /// No extra hazard padding is added; tangency with either surface is contact.
    /// </summary>
    public static class DreamWorldThornContact
    {
        private const float ParallelEpsilon = 0.000001f;

        public static bool Touches(DreamWorldThornPairSpec thorn,
            float previousX, float previousFeetY, float currentX, float currentFeetY)
        {
            return Touches(thorn, previousX, previousFeetY, currentX, currentFeetY,
                DreamWorldConfig.YunaHalfWidth, -DreamWorldConfig.YunaBodyHeight, 0f);
        }

        /// <summary>
        /// Allows a pose/leaf envelope measured in the final camera to use the same sweep.
        /// Offsets are relative to the feet, not an invisible margin around the obstacle.
        /// Separate body and leaf envelopes can be tested without filling empty space between them.
        /// </summary>
        public static bool Touches(DreamWorldThornPairSpec thorn,
            float previousX, float previousFeetY, float currentX, float currentFeetY,
            float halfWidth, float topOffset, float bottomOffset)
        {
            if (thorn == null || halfWidth < 0f || topOffset > bottomOffset)
            {
                return false;
            }

            return SweepsBranch(previousX, previousFeetY, currentX, currentFeetY,
                thorn.X, thorn.UpperHalfThickness, thorn.UpperTip - thorn.UpperLength,
                thorn.UpperTip, halfWidth, topOffset, bottomOffset)
                || SweepsBranch(previousX, previousFeetY, currentX, currentFeetY,
                    thorn.X, thorn.LowerHalfThickness, thorn.LowerTip,
                    thorn.LowerTip + thorn.LowerLength, halfWidth, topOffset, bottomOffset);
        }

        private static bool SweepsBranch(float fromX, float fromY, float toX, float toY,
            float branchX, float branchHalfWidth, float branchTop, float branchBottom,
            float halfWidth, float topOffset, float bottomOffset)
        {
            // Minkowski expansion converts swept envelope contact to a segment/box test.
            float first = 0f;
            float last = 1f;
            return ClipAxis(fromX, toX - fromX, branchX - branchHalfWidth - halfWidth,
                    branchX + branchHalfWidth + halfWidth, ref first, ref last)
                && ClipAxis(fromY, toY - fromY, branchTop - bottomOffset,
                    branchBottom - topOffset, ref first, ref last);
        }

        private static bool ClipAxis(float origin, float delta, float minimum, float maximum,
            ref float first, ref float last)
        {
            if (Math.Abs(delta) <= ParallelEpsilon)
            {
                return origin >= minimum && origin <= maximum;
            }

            float enter = (minimum - origin) / delta;
            float exit = (maximum - origin) / delta;
            if (enter > exit)
            {
                float swap = enter;
                enter = exit;
                exit = swap;
            }

            first = Math.Max(first, enter);
            last = Math.Min(last, exit);
            return first <= last;
        }
    }
}
