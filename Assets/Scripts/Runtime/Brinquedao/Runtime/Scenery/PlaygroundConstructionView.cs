using System;
using System.Collections.Generic;
using UnityEngine;

namespace YunaLegend.Brinquedao.Runtime
{
    // Decorative construction only. Support heights and traversal remain owned by Core.
    internal sealed class PlaygroundConstructionView : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();

        public void BuildTower(float start, float end, Material upholstery, Material trim, Material timber)
        {
            Vector3 center = PlaygroundScenery.Point((start + end) * 0.5f);
            float back = center.z + 2.25f;
            const float spring = 1.1f;
            const float inner = 1.55f;
            const float outer = 1.98f;
            var inside = new List<Vector3>();
            var outside = new List<Vector3>();
            for (int i = 0; i <= 24; i++)
            {
                float angle = Mathf.PI * i / 24f;
                inside.Add(new Vector3(center.x + inner * Mathf.Cos(angle), center.y + spring + inner * Mathf.Sin(angle), back));
                outside.Add(new Vector3(center.x + outer * Mathf.Cos(angle), center.y + spring + outer * Mathf.Sin(angle), back));
            }
            Ribbon("Arco acolchoado da torre piloto", inside, outside, 0.62f, upholstery);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 leg = new Vector3(center.x + side * (inner + outer) * 0.5f, center.y, back);
                Board("Pé encaixado do arco", leg + Vector3.up * spring, outer - inner, 0.62f, spring, upholstery);
                Board("Sapata do arco", leg + Vector3.up * 0.13f, 0.65f, 0.88f, 0.13f, trim);
                float x = side < 0 ? start + 0.55f : end - 0.55f;
                Vector3 tower = PlaygroundScenery.Point(x) + Vector3.forward * 2.44f;
                Turret(tower, upholstery, trim);
            }
            Board("Soleira de madeira nivelada", PlaygroundScenery.Point(end - 0.12f), 0.24f, 3.75f, 0.12f, timber);
        }

        public void BuildBridge(float start, float end, Material timber, Material rope, Material posts)
        {
            int count = Mathf.CeilToInt(end - start);
            float span = (end - start) / count;
            for (int i = 0; i < count; i++)
            {
                Vector3 top = PlaygroundScenery.Point(start + (i + 0.5f) * span);
                Board("Tábua chanfrada da ponte piloto", top, span - 0.035f, 3.75f, 0.26f, timber, i * 0.071f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float depth = side * 1.77f;
                float railHeight = side < 0 ? 0.22f : 1.0f;
                var handrail = new List<Vector3>();
                var sling = new List<Vector3>();
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    Vector3 floor = PlaygroundScenery.Point(Mathf.Lerp(start, end, t));
                    float sag = Mathf.Sin(Mathf.PI * t);
                    handrail.Add(floor + new Vector3(0f, railHeight - 0.15f * sag, depth));
                    sling.Add(floor + new Vector3(0f, -0.30f - 1.15f * sag, depth));
                }
                Tube("Corda com flecha apoiada nos montantes", handrail, 0.055f, rope);
                Tube("Cabo inferior da ponte", sling, 0.065f, rope);
                for (int i = 0; i <= count; i += 4)
                {
                    float t = i / (float)count;
                    Vector3 floor = PlaygroundScenery.Point(start + i * span) + Vector3.forward * depth;
                    float sag = Mathf.Sin(Mathf.PI * t);
                    Tube("Montante fixado na tábua", new[] { floor - Vector3.up * 0.26f, floor + Vector3.up * (railHeight + 0.10f) }, 0.085f, posts);
                    Tube("Suspensor do cabo inferior", new[] { floor - Vector3.up * (0.30f + 1.15f * sag), floor - Vector3.up * 0.15f }, 0.035f, rope);
                    for (int turn = 0; turn < 3; turn++)
                        Lash(floor + Vector3.up * (railHeight - 0.06f + turn * 0.052f), rope);
                }
                for (int endIndex = 0; endIndex < 2; endIndex++)
                {
                    float x = endIndex == 0 ? start : end;
                    Vector3 anchor = PlaygroundScenery.Point(x) + Vector3.forward * depth;
                    Tube("Amarração da soleira", new[] { anchor + Vector3.up * railHeight, anchor + new Vector3(endIndex == 0 ? -0.32f : 0.32f, -0.12f, 0f) }, 0.045f, rope);
                }
            }
        }

        private void Turret(Vector3 origin, Material upholstery, Material trim)
        {
            float[] heights = { -3.6f, -3.45f, -0.18f, 0f, 2.9f, 3.05f };
            float[] radii = { 0.76f, 0.82f, 0.76f, 0.82f, 0.72f, 0.68f };
            for (int i = 0; i < heights.Length - 1; i++)
            {
                var low = new List<Vector3>();
                var high = new List<Vector3>();
                for (int j = 0; j <= 24; j++)
                {
                    float angle = j * Mathf.PI * 2f / 24f;
                    Vector3 axis = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    low.Add(origin + axis * radii[i] + Vector3.up * heights[i]);
                    high.Add(origin + axis * radii[i + 1] + Vector3.up * heights[i + 1]);
                }
                Ribbon("Torreão com encaixe acolchoado", low, high, 0f, i == 1 || i == 3 ? upholstery : trim);
            }
            for (int tooth = 0; tooth < 5; tooth++)
            {
                float angle = tooth * Mathf.PI * 2f / 5f;
                Vector3 top = origin + new Vector3(Mathf.Cos(angle) * 0.48f, 3.46f, Mathf.Sin(angle) * 0.48f);
                Board("Ameia arredondada do torreão", top, 0.40f, 0.40f, 0.42f, trim);
            }
        }

        private void Lash(Vector3 center, Material rope)
        {
            var ring = new List<Vector3>();
            for (int i = 0; i <= 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                ring.Add(center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.12f);
            }
            Tube("Volta de corda no montante", ring, 0.025f, rope);
        }

        internal void Board(string label, Vector3 top, float width, float length, float thickness, Material material, float uvOffset = 0f)
        {
            const float bevel = 0.025f;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int ring = 0; ring < 4; ring++)
            {
                float inset = ring == 0 || ring == 3 ? bevel : 0f;
                float x = width * 0.5f - inset;
                float z = length * 0.5f - inset;
                float y = ring == 0 ? 0f : ring == 1 ? -bevel : ring == 2 ? -thickness + bevel : -thickness;
                var corners = new[]
                {
                    new Vector2(-x + bevel, -z), new Vector2(x - bevel, -z),
                    new Vector2(x, -z + bevel), new Vector2(x, z - bevel),
                    new Vector2(x - bevel, z), new Vector2(-x + bevel, z),
                    new Vector2(-x, z - bevel), new Vector2(-x, -z + bevel)
                };
                foreach (Vector2 point in corners)
                {
                    vertices.Add(top + new Vector3(point.x, y, point.y));
                    uv.Add(new Vector2(point.y / length + 0.5f, point.x / length + 0.5f + uvOffset));
                }
            }
            for (int i = 1; i < 7; i++)
            {
                triangles.AddRange(new[] { 0, i + 1, i, 24, 24 + i, 24 + i + 1 });
            }
            for (int ring = 0; ring < 3; ring++)
            for (int side = 0; side < 8; side++)
            {
                int a = ring * 8 + side;
                int b = ring * 8 + (side + 1) % 8;
                triangles.AddRange(new[] { a, b, a + 8, a + 8, b, b + 8 });
            }
            Draw(label, vertices, uv, triangles, material);
        }

        private void Ribbon(string label, IList<Vector3> inside, IList<Vector3> outside, float depth, Material material)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < inside.Count; i++)
            {
                Vector3 shift = Vector3.forward * depth * 0.5f;
                vertices.Add(inside[i] - shift);
                vertices.Add(outside[i] - shift);
                vertices.Add(inside[i] + shift);
                vertices.Add(outside[i] + shift);
                uv.Add(new Vector2(i / (float)(inside.Count - 1), 0f));
                uv.Add(new Vector2(i / (float)(inside.Count - 1), 1f));
                uv.Add(new Vector2(i / (float)(inside.Count - 1), 0f));
                uv.Add(new Vector2(i / (float)(inside.Count - 1), 1f));
                if (i == 0) continue;
                int v = 4 * (i - 1);
                foreach (int[] face in new[] { new[] { 0, 1, 4, 4, 1, 5 }, new[] { 2, 6, 3, 6, 7, 3 }, new[] { 0, 4, 2, 4, 6, 2 }, new[] { 1, 3, 5, 5, 3, 7 } })
                foreach (int index in face) triangles.Add(v + index);
            }
            Draw(label, vertices, uv, triangles, material);
        }

        internal void Tube(string label, IList<Vector3> points, float radius, Material material)
        {
            const int sides = 8;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            float distance = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) distance += Vector3.Distance(points[i], points[i - 1]);
                Vector3 tangent = points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(0, i - 1)];
                Vector3 normal = Vector3.Cross(tangent.normalized, Vector3.forward);
                if (normal.sqrMagnitude < 0.01f) normal = Vector3.right;
                normal.Normalize();
                Vector3 binormal = Vector3.Cross(tangent.normalized, normal).normalized;
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    vertices.Add(points[i] + radius * (normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle)));
                    uv.Add(new Vector2(distance, side / (float)sides));
                    if (i == 0 || side == sides) continue;
                    int v = (i - 1) * (sides + 1) + side;
                    triangles.AddRange(new[] { v, v + sides + 1, v + 1, v + 1, v + sides + 1, v + sides + 2 });
                }
            }
            Draw(label, vertices, uv, triangles, material);
        }

        private void Draw(string label, List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Material material)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            var view = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            view.transform.SetParent(transform, false);
            view.GetComponent<MeshFilter>().sharedMesh = mesh;
            view.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in meshes)
            {
                if (mesh != null) Destroy(mesh);
            }
        }
    }
}
