using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Substitui o quad estatico da barata por uma malha subdividida e deforma os vertices
    /// das patas a cada frame (marcha tripode de DreamWorldCockroachLegMath), para a Coroco
    /// caminhar de verdade em vez de deslizar como imagem fixa.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class DreamWorldCockroachLegAnimator : MonoBehaviour
    {
        private const int Segments = 40;

        private Mesh mesh;
        private Vector3[] baseVertices;
        private Vector2[] uvs;
        private Vector3[] displaced;

        public void EnsureMesh()
        {
            if (mesh != null)
            {
                return;
            }

            mesh = BuildSubdividedQuad();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            baseVertices = mesh.vertices;
            uvs = mesh.uv;
            displaced = new Vector3[baseVertices.Length];
        }

        public void ApplyWalk(float walkPhase, float intensity)
        {
            EnsureMesh();
            for (int i = 0; i < baseVertices.Length; i++)
            {
                DreamWorldCockroachLegMath.Displace(uvs[i].x, uvs[i].y, walkPhase, intensity, out float du, out float dv);
                Vector3 v = baseVertices[i];
                v.x += du;
                v.y += dv;
                displaced[i] = v;
            }

            mesh.vertices = displaced;
            mesh.RecalculateBounds();
        }

        private static Mesh BuildSubdividedQuad()
        {
            int vertsPerRow = Segments + 1;
            var vertices = new Vector3[vertsPerRow * vertsPerRow];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Segments * Segments * 6];

            for (int row = 0; row <= Segments; row++)
            {
                for (int col = 0; col <= Segments; col++)
                {
                    int index = (row * vertsPerRow) + col;
                    float u = col / (float)Segments;
                    float v = row / (float)Segments;
                    vertices[index] = new Vector3(u - 0.5f, v - 0.5f, 0f);
                    uv[index] = new Vector2(u, v);
                }
            }

            int tri = 0;
            for (int row = 0; row < Segments; row++)
            {
                for (int col = 0; col < Segments; col++)
                {
                    int a = (row * vertsPerRow) + col;
                    int b = a + 1;
                    int c = a + vertsPerRow;
                    int d = c + 1;
                    triangles[tri++] = a;
                    triangles[tri++] = c;
                    triangles[tri++] = b;
                    triangles[tri++] = b;
                    triangles[tri++] = c;
                    triangles[tri++] = d;
                }
            }

            var built = new Mesh { name = "CockroachBody_Subdivided" };
            built.vertices = vertices;
            built.uv = uv;
            built.triangles = triangles;
            built.RecalculateNormals();
            built.RecalculateBounds();
            return built;
        }
    }
}
