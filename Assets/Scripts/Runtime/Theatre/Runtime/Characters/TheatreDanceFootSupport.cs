using System;
using System.Collections.Generic;
using UnityEngine;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Reads actual shoe geometry, excluding skirts, hands and ankle bone pivots.</summary>
    public sealed class TheatreDanceFootSupport : IDisposable
    {
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh baked = new Mesh();
        private readonly int[] indices;
        private readonly List<Vector3> vertices = new List<Vector3>();

        public TheatreDanceFootSupport(SkinnedMeshRenderer renderer)
        {
            this.renderer = renderer;
            indices = VertexIndices(renderer);
            if (indices.Length == 0)
            {
                throw new InvalidOperationException("Dance rig has no weighted shoe surface.");
            }
        }

        public static int[] VertexIndices(SkinnedMeshRenderer renderer)
        {
            var result = new List<int>();
            BoneWeight[] weights = renderer.sharedMesh.boneWeights;
            for (int i = 0; i < weights.Length; i++)
            {
                BoneWeight w = weights[i];
                float footWeight = Weight(renderer, w.boneIndex0, w.weight0)
                    + Weight(renderer, w.boneIndex1, w.weight1)
                    + Weight(renderer, w.boneIndex2, w.weight2)
                    + Weight(renderer, w.boneIndex3, w.weight3);
                if (footWeight >= 0.5f)
                {
                    result.Add(i);
                }
            }
            return result.ToArray();
        }

        private static float Weight(SkinnedMeshRenderer renderer, int index, float value)
        {
            string name = renderer.bones[index].name;
            return name.EndsWith("Foot", StringComparison.Ordinal) || name.Contains("Toe") ? value : 0f;
        }

        public float LowestSoleY()
        {
            // true removes the renderer's scale from baked local coordinates. Applying
            // TransformPoint then gives world metres once, including scaled dance rigs.
            renderer.BakeMesh(baked, true);
            baked.GetVertices(vertices);
            float min = float.MaxValue;
            foreach (int index in indices)
            {
                min = Mathf.Min(min, renderer.transform.TransformPoint(vertices[index]).y);
            }
            return min;
        }

        public float LowestSurfaceY()
        {
            renderer.BakeMesh(baked, true);
            baked.GetVertices(vertices);
            float min = float.MaxValue;
            foreach (Vector3 vertex in vertices)
            {
                min = Mathf.Min(min, renderer.transform.TransformPoint(vertex).y);
            }
            return min;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(baked);
        }
    }
}
