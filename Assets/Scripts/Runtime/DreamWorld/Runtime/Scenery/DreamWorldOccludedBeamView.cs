using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>Low-cost sculpted light volume, clipped against the same shelters as gameplay.</summary>
    public sealed class DreamWorldOccludedBeamView
    {
        private const int Sides = 64;
        private readonly Transform root;
        private readonly Mesh mesh;
        private readonly DreamWorldShelterProfile[] shelters;
        private readonly Vector3[] vertices = new Vector3[(Sides + 1) * 2];

        public DreamWorldOccludedBeamView(Transform root, DreamWorldLayoutSpec layout)
        {
            this.root = root;
            shelters = new DreamWorldShelterProfile[layout.CoverRocks.Count];
            for (int i = 0; i < shelters.Length; i++)
            {
                shelters[i] = new DreamWorldShelterProfile(layout.CoverRocks[i]);
            }
            mesh = new Mesh { name = "DreamWorld_OccludedSearchlight" };
            mesh.MarkDynamic();
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Sides * 12];
            for (int i = 0; i <= Sides; i++)
            {
                uv[i * 2] = new Vector2(i / (float)Sides, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)Sides, 1f);
                if (i == Sides)
                {
                    continue;
                }
                int t = i * 12;
                int v = i * 2;
                // Double-sided cone so the volumetric crimson god ray is always visible regardless of shader cull mode.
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

        public void Update(Transform eye, Vector3 target, float halfWidth)
        {
            Vector3 origin = eye.position + new Vector3(0f, 0f, -0.25f);
            root.SetPositionAndRotation(origin, Quaternion.identity);
            root.localScale = Vector3.one;
            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                Vector3 radial = new Vector3(Mathf.Cos(angle) * halfWidth, 0f, Mathf.Sin(angle) * halfWidth * 0.38f);
                Vector3 end = target + radial;
                float clipped = DreamWorldShelterProfile.ClipRay(shelters,
                    origin.x * 100f, 600f - origin.y * 100f, origin.z * 100f,
                    end.x * 100f, 600f - end.y * 100f, end.z * 100f);
                vertices[i * 2] = radial * 0.035f;
                vertices[i * 2 + 1] = Vector3.Lerp(origin, end, clipped) - origin;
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
