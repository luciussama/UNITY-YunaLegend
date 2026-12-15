using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>Reuses the painted light texture, with actual gaps over shelter shadows.</summary>
    public sealed class DreamWorldOccludedGroundView
    {
        private const int Slices = 96;
        private readonly Transform root;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[Slices * 4];

        public DreamWorldOccludedGroundView(Transform root)
        {
            this.root = root;
            mesh = new Mesh { name = "DreamWorld_OccludedGroundLight" };
            mesh.MarkDynamic();
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Slices * 12];
            for (int i = 0; i < Slices; i++)
            {
                int v = i * 4;
                uv[v] = new Vector2(i / (float)Slices, 0f);
                uv[v + 1] = new Vector2((i + 1f) / Slices, 0f);
                uv[v + 2] = new Vector2(i / (float)Slices, 1f);
                uv[v + 3] = new Vector2((i + 1f) / Slices, 1f);
                int t = i * 12;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;

                triangles[t + 6] = v;
                triangles[t + 7] = v + 1;
                triangles[t + 8] = v + 2;
                triangles[t + 9] = v + 1;
                triangles[t + 10] = v + 3;
                triangles[t + 11] = v + 2;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Update(DreamWorldSimulation sim)
        {
            float center = sim.CockroachBeamX;
            float radius = sim.CockroachBeamHalfWidth;
            float ground = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(center));
            root.SetPositionAndRotation(new Vector3(DreamWorldCoordinates.ToWorldX(center), ground, -0.20f), Quaternion.identity);
            root.localScale = Vector3.one;
            for (int i = 0; i < Slices; i++)
            {
                float left = center - radius + 2f * radius * i / Slices;
                float right = center - radius + 2f * radius * (i + 1) / Slices;
                int v = i * 4;
                if (DreamWorldShelterProfile.ShadowsGround(sim.Layout.CoverRocks, (left + right) * 0.5f))
                {
                    vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero;
                    continue;
                }
                float ly = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(left)) - ground;
                float ry = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(right)) - ground;
                float lx = DreamWorldCoordinates.ToWorldLength(left - center);
                float rx = DreamWorldCoordinates.ToWorldLength(right - center);
                vertices[v] = new Vector3(lx, ly - 0.10f, 0f);
                vertices[v + 1] = new Vector3(rx, ry - 0.10f, 0f);
                vertices[v + 2] = new Vector3(lx, ly + 0.34f, 0f);
                vertices[v + 3] = new Vector3(rx, ry + 0.34f, 0f);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(mesh);
            }
            else
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
