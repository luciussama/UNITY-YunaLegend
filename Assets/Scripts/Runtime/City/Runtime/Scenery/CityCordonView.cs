using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>Low-poly festival queue ropes, built once into shared-material meshes.</summary>
    public static class CityCordonView
    {
        private static Material _ropeMaterial;
        private static Material _postMaterial;
        private const float Height = 0.92f;

        public static Transform Build(Transform parent, IReadOnlyList<CityCordonSegment> segments,
            CityMazeCatalog catalog = null)
        {
            var root = new GameObject("FestivalQueueCordons").transform;
            root.SetParent(parent, false);
            if (_ropeMaterial == null)
            {
                _ropeMaterial = CityMeshAssets.CreateLitMaterial(new Color(0.64f, 0.24f, 0.17f), smoothness: 0.3f);
                _postMaterial = CityMeshAssets.CreateLitMaterial(new Color(0.57f, 0.40f, 0.19f), smoothness: 0.5f, metallic: 0.6f);
            }
            var ropeVertices = new List<Vector3>();
            var ropeTriangles = new List<int>();
            var postVertices = new List<Vector3>();
            var postTriangles = new List<int>();
            var posts = new HashSet<Vector2>();
            foreach (CityCordonSegment segment in segments)
            {
                Vector3 a = GroundPoint(segment.AX, segment.AZ, catalog);
                Vector3 b = GroundPoint(segment.BX, segment.BZ, catalog);
                int spans = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 2f));
                for (int span = 0; span < spans; span++)
                {
                    Vector3 left = Vector3.Lerp(a, b, (float)span / spans);
                    Vector3 right = Vector3.Lerp(a, b, (float)(span + 1) / spans);
                    float sag = Mathf.Min(0.12f, Vector3.Distance(left, right) * 0.06f);
                    Vector3 previous = left;
                    for (int sample = 1; sample <= 4; sample++)
                    {
                        float t = sample * 0.25f;
                        Vector3 point = Vector3.Lerp(left, right, t);
                        point.y -= 4f * sag * t * (1f - t);
                        AddTube(previous, point, CityCordonSegment.Radius, ropeVertices, ropeTriangles);
                        previous = point;
                    }
                    AddPost(left, posts, postVertices, postTriangles);
                    AddPost(right, posts, postVertices, postTriangles);
                }
            }
            CreateMesh(root, "BurgundyRopes", ropeVertices, ropeTriangles, _ropeMaterial);
            CreateMesh(root, "BrassPosts", postVertices, postTriangles, _postMaterial);
            return root;
        }

        private static Vector3 GroundPoint(float x, float z, CityMazeCatalog catalog)
        {
            return new Vector3(x, Height + (catalog == null ? 0f : catalog.GetGroundElevation(x, z)), z);
        }

        private static void AddPost(Vector3 top, HashSet<Vector2> posts,
            List<Vector3> vertices, List<int> triangles)
        {
            var key = new Vector2(Mathf.Round(top.x * 1000f), Mathf.Round(top.z * 1000f));
            if (!posts.Add(key))
            {
                return;
            }
            Vector3 bottom = top - Vector3.up * Height;
            AddTube(bottom, bottom + Vector3.up * 0.045f, 0.16f, vertices, triangles, 0.14f);
            AddTube(bottom + Vector3.up * 0.045f, bottom + Vector3.up * 0.075f, 0.14f, vertices, triangles, 0.055f);
            AddTube(bottom + Vector3.up * 0.075f, top, 0.035f, vertices, triangles);
            AddTube(top - Vector3.up * 0.025f, top + Vector3.up * 0.035f, 0.055f, vertices, triangles, 0.075f);
            AddTube(top + Vector3.up * 0.035f, top + Vector3.up * 0.09f, 0.075f, vertices, triangles, 0.012f);
        }

        private static void AddTube(Vector3 a, Vector3 b, float radius,
            List<Vector3> vertices, List<int> triangles, float endRadius = -1f)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(axis, side);
            const int sides = 8;
            if (endRadius < 0f)
            {
                endRadius = radius;
            }
            int start = vertices.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Vector3 offset = radius * (Mathf.Cos(angle) * side + Mathf.Sin(angle) * up);
                vertices.Add(a + offset);
                vertices.Add(b + offset * (endRadius / radius));
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                triangles.Add(start + i * 2);
                triangles.Add(start + next * 2);
                triangles.Add(start + i * 2 + 1);
                triangles.Add(start + i * 2 + 1);
                triangles.Add(start + next * 2);
                triangles.Add(start + next * 2 + 1);
            }
            int cap = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                triangles.Add(cap);
                triangles.Add(start + next * 2);
                triangles.Add(start + i * 2);
                triangles.Add(cap + 1);
                triangles.Add(start + i * 2 + 1);
                triangles.Add(start + next * 2 + 1);
            }
        }

        private static void CreateMesh(Transform parent, string name, List<Vector3> vertices,
            List<int> triangles, Material material)
        {
            if (vertices.Count == 0)
            {
                return;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CityMeshAssets.CreateMeshPart(name, parent, mesh, material, Vector3.zero, Vector3.one, castShadows: false);
        }
    }
}
