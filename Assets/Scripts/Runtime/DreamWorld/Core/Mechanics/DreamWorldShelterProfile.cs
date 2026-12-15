using System;
using System.Collections.Generic;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Canonical exposed shelter silhouette, in script units (Y down).</summary>
    public sealed class DreamWorldShelterProfile
    {
        private readonly float left;
        private readonly float right;
        private readonly float top;
        private readonly float bottom;

        public DreamWorldShelterProfile(DreamWorldCoverRockSpec rock)
        {
            left = rock.Left;
            right = rock.Right;
            top = TopY(rock);
            bottom = BaseY(rock);
        }

        public const float FrontZ = 22f;
        public const float BackZ = 270f;
        public const float MinimumExposedHeight = 190f;

        public static float TopY(DreamWorldCoverRockSpec rock)
        {
            float highestGround = Math.Min(DreamWorldLayout.MudTerrainTopAt(rock.Left),
                Math.Min(DreamWorldLayout.MudTerrainTopAt(rock.CenterX), DreamWorldLayout.MudTerrainTopAt(rock.Right)));
            return highestGround - Math.Max(MinimumExposedHeight, rock.Height);
        }

        public static float BaseY(DreamWorldCoverRockSpec rock)
        {
            return Math.Max(DreamWorldLayout.MudTerrainTopAt(rock.Left),
                Math.Max(DreamWorldLayout.MudTerrainTopAt(rock.CenterX), DreamWorldLayout.MudTerrainTopAt(rock.Right)));
        }

        public static bool Protects(DreamWorldCoverRockSpec rock, float x)
        {
            return rock.CoversX(x) && TopY(rock) <= DreamWorldLayout.MudTerrainTopAt(x)
                - DreamWorldConfig.YunaBodyHeight - 24f;
        }

        public static bool ShadowsGround(IReadOnlyList<DreamWorldCoverRockSpec> rocks, float x)
        {
            for (int i = 0; i < rocks.Count; i++)
            {
                if (x >= rocks[i].Left && x <= rocks[i].Right)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>First surface along an eye ray. No engine raycasts, allocations or extra lights.</summary>
        public static float ClipRay(IReadOnlyList<DreamWorldShelterProfile> rocks,
            float ox, float oy, float oz, float tx, float ty, float tz)
        {
            float first = 1f;
            for (int i = 0; i < rocks.Count; i++)
            {
                DreamWorldShelterProfile rock = rocks[i];
                float enter = 0f;
                float exit = first;
                if (Slab(ox, tx - ox, rock.left, rock.right, ref enter, ref exit)
                    && Slab(oy, ty - oy, rock.top, rock.bottom, ref enter, ref exit)
                    && Slab(oz, tz - oz, FrontZ, BackZ, ref enter, ref exit))
                {
                    first = Math.Max(0f, enter);
                }
            }
            return first;
        }

        private static bool Slab(float origin, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (Math.Abs(delta) < 0.00001f)
            {
                return origin >= min && origin <= max;
            }
            float a = (min - origin) / delta;
            float b = (max - origin) / delta;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit && exit >= 0f && enter <= 1f;
        }
    }
}
