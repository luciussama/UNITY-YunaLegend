using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Walkable dorsal silhouettes, sampled from the painted bodies (no wings, legs or antennae).</summary>
    public sealed class DreamWorldInsectSupport
    {
        public const float BeetleRootOffset = 138f;
        public const float BeeRootOffset = 124f;

        public static readonly DreamWorldInsectSupport Beetle = new DreamWorldInsectSupport(
            new[] { -91f, -81f, -67f, -52f, -38f, -21f, 16f, 35f, 53f, 72f, 87f, 100f },
            new[] { 8f, 3f, -2f, -5f, -5f, -3f, -3f, -3f, 1f, 8f, 17f, 29f });

        public static readonly DreamWorldInsectSupport Bee = new DreamWorldInsectSupport(
            new[] { -54f, -46f, -37f, -28f, -17f, -5f, 9f, 21f, 33f, 47f, 60f, 74f, 86f, 98f },
            new[] { 53f, 39f, 25f, 17f, 10f, 4f, 0f, -1f, 0f, 5f, 12f, 23f, 36f, 44f });

        private readonly float[] offsets;
        private readonly float[] heights;

        private DreamWorldInsectSupport(float[] offsets, float[] heights)
        {
            this.offsets = offsets;
            this.heights = heights;
        }

        public float Left => offsets[0];
        public float Right => offsets[offsets.Length - 1];

        public float TopAt(float offset)
        {
            float x = DreamWorldMath.Clamp(offset, Left, Right);
            int i = 1;
            while (x > offsets[i])
            {
                i++;
            }

            float t = (x - offsets[i - 1]) / (offsets[i] - offsets[i - 1]);
            return DreamWorldMath.Lerp(heights[i - 1], heights[i], t);
        }

        public static float BeetleBobAt(int index, float time) => 5f * (float)Math.Sin(time * 3.8f + index * 1.4f);

        public static float BeeBobAt(int index, float time) => 2.5f * (float)Math.Sin(time * 14f + index);
    }
}
