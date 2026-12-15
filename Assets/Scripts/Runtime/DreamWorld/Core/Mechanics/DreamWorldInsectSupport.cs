using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Walkable dorsal silhouettes, sampled from the painted bodies (no wings, legs or antennae).</summary>
    public sealed class DreamWorldInsectSupport
    {
        public const float BeetleRootOffset = 138f;
        public const float BeeRootOffset = 124f;

        public static readonly DreamWorldInsectSupport Beetle = new DreamWorldInsectSupport(
            new[]
            {
                -93f, -81f, -67f, -52f, -38f, -21f, -5f, 17f, 35f, 53f,
                72f, 87f, 99f, 107f, 112f, 116f, 122f, 128f, 134f, 138f,
            },
            new[]
            {
                10f, 3f, -2f, -4.5f, -5f, -3f, 0.5f, -4f, -3.5f, 1f,
                8f, 17f, 28f, 40f, 54f, 75f, 82f, 88f, 94f, 100f,
            });

        public static readonly DreamWorldInsectSupport Bee = new DreamWorldInsectSupport(
            new[]
            {
                -52f, -45f, -35f, -26f, -17f, -5f, 8f, 20f, 34f, 47f,
                60f, 74f, 86f, 95f, 104f, 114f, 124f, 132f, 139f, 144f,
            },
            new[]
            {
                48f, 37f, 23f, 15f, 10f, 4f, 0f, -1.5f, 0f, 5f,
                12f, 21f, 36f, 41f, 43f, 47f, 53f, 58f, 64f, 71f,
            });

        private readonly float[] offsets;
        private readonly float[] heights;

        private DreamWorldInsectSupport(float[] offsets, float[] heights)
        {
            this.offsets = offsets;
            this.heights = heights;
        }

        public float Left => offsets[0];
        public float Right => offsets[offsets.Length - 1];
        public int PointCount => offsets.Length;
        public float OffsetAt(int index) => offsets[index];
        public float HeightAt(int index) => heights[index];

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
