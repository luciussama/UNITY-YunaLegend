using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using YunaLegend.DreamWorld.Core;
using YunaLegend.DreamWorld.Runtime;

namespace YunaLegend.Editor.DreamWorld
{
    /// <summary>
    /// Fabrica procedural de malhas 3D organicas para a Sequencia Final "A Barata" no DreamWorld:
    /// - Troncos de arvores apodrecidos com curvatura organica, sulcos de casca, raizes fundidas na base,
    ///   topo lascado/quebrado e galhos tortos afilados (sem cilindros primitivos).
    /// - Troncos caidos/afundados na lama e tocos ocos de cobertura.
    /// - Rochas 3D facetadas com estratos naturais em 3 variantes.
    /// - Terreno lamacento 3D continuo (240x12) com relevos naturais sob as pedras, 3 morros e 4 bacias escavadas.
    /// Todas as malhas geram normais e tangentes para suportar Normal Maps reais no URP Lit.
    /// </summary>
    public static class DreamWorldNightmare3DMeshFactory
    {
        private const string MeshesDir = "Assets/Art/DreamWorld/Meshes";

        public static Mesh CreateNaturalMudTerrainMesh(DreamWorldLayoutSpec layout, float startScriptX, float endScriptX)
        {
            string meshPath = MeshesDir + "/dw_sculpted_mud_terrain.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            const int xSteps = 300;
            float[] zProfile = { -2.8f, -1.65f, -0.92f, -0.46f, 0.0f, 0.46f, 1.02f, 2.0f, 3.6f, 6.0f, 9.8f, 15.0f };
            int zSteps = zProfile.Length;

            var verts = new Vector3[(xSteps + 1) * zSteps];
            var uvs = new Vector2[(xSteps + 1) * zSteps];
            var tris = new List<int>(xSteps * (zSteps - 1) * 6);

            for (int ix = 0; ix <= xSteps; ix++)
            {
                float u = ix / (float)xSteps;
                float scriptX = Mathf.Lerp(startScriptX, endScriptX, u);
                float wx = DreamWorldCoordinates.ToWorldX(scriptX);
                float playY = DreamWorldCoordinates.ToWorldY(DreamWorldLayout.MudTerrainTopAt(scriptX));

                // Deeply carved 3D mud basins inside each mud pool
                float basinCarve = 0f;
                float bankRimLift = 0f;
                for (int p = 0; p < layout.MudPools.Count; p++)
                {
                    DreamWorldMudPoolSpec pool = layout.MudPools[p];
                    float halfW = pool.Width * 0.5f;
                    float dist = Mathf.Abs(scriptX - pool.CenterX);
                    if (dist < halfW)
                    {
                        float k = 1f - (dist / halfW);
                        basinCarve = Mathf.Max(basinCarve, 1.45f * k * k * (3f - (2f * k)));
                    }
                    else if (dist < halfW + 75f)
                    {
                        float rk = 1f - ((dist - halfW) / 75f);
                        bankRimLift = Mathf.Max(bankRimLift, 0.24f * Mathf.Sin(rk * Mathf.PI));
                    }
                }

                // Natural earthen relief mounds underneath & behind every cover rock
                float rockMound = 0f;
                for (int r = 0; r < layout.CoverRocks.Count; r++)
                {
                    DreamWorldCoverRockSpec rock = layout.CoverRocks[r];
                    float dist = Mathf.Abs(scriptX - rock.CenterX);
                    float moundRadius = rock.Width * 1.15f;
                    if (dist < moundRadius)
                    {
                        float mk = 1f - (dist / moundRadius);
                        rockMound = Mathf.Max(rockMound, 0.42f * mk * mk * (3f - (2f * mk)));
                    }
                }

                for (int iz = 0; iz < zSteps; iz++)
                {
                    float wz = zProfile[iz];
                    float wy = playY;
                    float microNoise =
                        (Mathf.Sin(wx * 1.15f + wz * 1.45f) * 0.09f)
                        + (Mathf.Cos(wx * 2.4f - wz * 1.9f) * 0.045f);

                    if (iz == 0)
                    {
                        wy = playY - 3.9f;
                    }
                    else if (iz == 1)
                    {
                        // Open the front slope cleanly wherever a mud puddle sits so the liquid is 100% visible!
                        wy = playY - 0.24f - (basinCarve * 0.95f) + (microNoise * (basinCarve > 0.05f ? 0.3f : 1.4f));
                    }
                    else if (iz == 2)
                    {
                        // Front bank stays high on dry ground, but drops away cleanly in front of every mud puddle!
                        wy = basinCarve > 0.05f
                            ? (playY - (basinCarve * 0.98f))
                            : (playY + bankRimLift + (microNoise * 0.9f));
                    }
                    else if (iz == 3 || iz == 4 || iz == 5)
                    {
                        // Inner playable lane + deeply carved 3D mud bowl inside each puddle
                        wy = playY - basinCarve;
                    }
                    else if (iz == 6)
                    {
                        // Back enclosing mud bank & natural earthen relief mound right under cover rocks/trunks
                        wy = playY + rockMound + bankRimLift + (basinCarve * 0.14f) + (microNoise * 1.2f);
                    }
                    else if (iz == 7)
                    {
                        wy = playY + (rockMound * 0.85f) + 0.18f - (basinCarve * 0.40f) + (microNoise * 1.8f);
                    }
                    else
                    {
                        // Uneven dark muddy forest floor rolling organically into the background
                        float backSlope = (wz - 2.0f) * 0.085f;
                        float bigWave = Mathf.Sin(wx * 0.24f + wz * 0.55f) * 0.44f;
                        wy = playY + backSlope + bigWave + (microNoise * 2.2f);
                    }

                    int idx = (ix * zSteps) + iz;
                    verts[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(wx * 0.34f, wz * 0.34f);
                }
            }

            for (int ix = 0; ix < xSteps; ix++)
            {
                for (int iz = 0; iz < zSteps - 1; iz++)
                {
                    int a = (ix * zSteps) + iz;
                    int b = ((ix + 1) * zSteps) + iz;
                    int c = ((ix + 1) * zSteps) + iz + 1;
                    int d = (ix * zSteps) + iz + 1;
                    tris.Add(a);
                    tris.Add(d);
                    tris.Add(c);
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                }
            }

            var mesh = new Mesh { name = "dw_sculpted_mud_terrain" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateSculptedRottingTreeMesh(int variant)
        {
            string meshPath = $"{MeshesDir}/dw_rotting_tree_v{variant}.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float seed = (variant + 1) * 13.7f;
            float bendDir = (variant % 2 == 0) ? 1f : -1f;
            float height = 1.0f; // Normalized height (scaled per instance)
            float baseRadius = 0.072f;
            float topRadius = 0.024f;

            const int rings = 18;
            const int sides = 12;
            int trunkStart = verts.Count;

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float y = t * height;
                float spineX = bendDir * (0.085f * Mathf.Sin(t * 2.5f + seed * 0.1f) + 0.045f * t * t);
                float spineZ = 0.042f * Mathf.Cos(t * 2.1f + seed * 0.2f);
                float radius = Mathf.Lerp(baseRadius, topRadius, Mathf.Pow(t, 0.72f));

                // Dramatic fluted root buttresses at base
                float rootFlare = Mathf.Pow(Mathf.Clamp01(1f - (t / 0.26f)), 2.2f);
                // Gnarled mid-trunk swelling/knot
                float knot = 0.014f * Mathf.Exp(-Mathf.Pow((t - (0.38f + variant * 0.11f)) * 9f, 2f));

                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = u * Mathf.PI * 2f;

                    float rootFlute = 1f + (rootFlare * (0.95f + 0.65f * Mathf.Cos(5f * ang + seed)));
                    float barkFurrow = 1f + (0.14f * Mathf.Sin(ang * 7f + t * 9f + seed)) + (0.08f * Mathf.Cos(ang * 11f - t * 5f));
                    float rad = (radius * rootFlute * barkFurrow) + knot;

                    float vy = y;
                    // Jagged splintered broken wood rim at the top of the dead trunk!
                    if (r == rings)
                    {
                        float splinter = Mathf.Abs(Mathf.Sin(ang * 3.5f + seed)) * 0.085f + Mathf.Abs(Mathf.Cos(ang * 6f - seed)) * 0.04f;
                        vy += splinter;
                        rad *= 0.78f;
                    }

                    Vector3 pos = new Vector3(
                        spineX + Mathf.Cos(ang) * rad,
                        vy,
                        spineZ + Mathf.Sin(ang) * rad);
                    verts.Add(pos);
                    uvs.Add(new Vector2(u * 2f, t * 4.5f));
                }
            }

            AppendTubeTriangles(tris, trunkStart, rings, sides);

            // Add 4 twisted, tapered dead branches with secondary fork twigs
            int branchCount = 4;
            for (int b = 0; b < branchCount; b++)
            {
                float bt = 0.42f + (b * 0.14f);
                float side = (b % 2 == 0) ? 1f : -1f;
                Vector3 origin = new Vector3(
                    bendDir * (0.085f * Mathf.Sin(bt * 2.5f + seed * 0.1f) + 0.045f * bt * bt),
                    bt * height,
                    0.042f * Mathf.Cos(bt * 2.1f + seed * 0.2f));
                Vector3 dir = new Vector3(side * (0.85f + (b * 0.08f)), 0.42f + ((b % 2) * 0.22f), (b - 1.5f) * 0.34f).normalized;
                float bLen = 0.28f + ((b % 3) * 0.08f);
                float bRad = Mathf.Lerp(baseRadius, topRadius, bt) * 0.62f;

                Vector3 midBranch = AddCrookedBranchTube(verts, uvs, tris, origin, dir, bLen, bRad, seed + b * 7f);

                // Secondary crooked twig forking off the branch
                Vector3 twigDir = (dir + new Vector3(side * 0.25f, 0.55f, (b % 2 == 0 ? 0.35f : -0.35f))).normalized;
                AddCrookedBranchTube(verts, uvs, tris, midBranch, twigDir, bLen * 0.52f, bRad * 0.46f, seed + b * 19f);
            }

            // Add 4 gnarled exposed roots sprawling out from the base into the mud
            for (int r = 0; r < 4; r++)
            {
                float rAng = (r * Mathf.PI * 0.5f) + (variant * 0.4f);
                Vector3 rOrigin = new Vector3(Mathf.Cos(rAng) * baseRadius * 0.8f, 0.07f, Mathf.Sin(rAng) * baseRadius * 0.8f);
                Vector3 rDir = new Vector3(Mathf.Cos(rAng), -0.38f, Mathf.Sin(rAng)).normalized;
                AddCrookedBranchTube(verts, uvs, tris, rOrigin, rDir, 0.22f, baseRadius * 0.44f, seed + r * 23f);
            }

            var mesh = new Mesh { name = $"dw_rotting_tree_v{variant}" };
            mesh.vertices = verts.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateSculptedFallenLogMesh(int variant)
        {
            string meshPath = $"{MeshesDir}/dw_rotting_log_v{variant}.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float seed = (variant + 3) * 19.3f;
            const int rings = 14;
            const int sides = 10;
            int startIdx = verts.Count;

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float x = (t - 0.5f) * 2.2f;
                float cy = Mathf.Sin(t * 2.8f + seed) * 0.08f;
                float cz = Mathf.Cos(t * 2.2f + seed) * 0.07f;
                float radius = Mathf.Lerp(0.24f, 0.14f, t);

                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = u * Mathf.PI * 2f;
                    float bark = 1f + (0.16f * Mathf.Sin(ang * 6f + t * 8f + seed)) + (0.09f * Mathf.Cos(ang * 9f));
                    float rad = radius * bark;
                    float vx = x;
                    if (r == 0 || r == rings)
                    {
                        float jagged = Mathf.Abs(Mathf.Sin(ang * 4f + seed)) * 0.16f;
                        vx += (r == 0 ? -jagged : jagged);
                        rad *= 0.82f;
                    }

                    verts.Add(new Vector3(vx, cy + Mathf.Cos(ang) * rad, cz + Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(t * 3.5f, u * 1.5f));
                }
            }

            AppendTubeTriangles(tris, startIdx, rings, sides);

            var mesh = new Mesh { name = $"dw_rotting_log_v{variant}" };
            mesh.vertices = verts.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateSculptedBoulderMesh(int variant)
        {
            string meshPath = $"{MeshesDir}/dw_sculpted_boulder_v{variant}.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] verts = src.vertices;
            float seed = (variant + 1) * 7.4f;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                // Sharp craggy ridge noise + natural rock strata ledges
                float ridge1 = 1f - Mathf.Abs(Mathf.Sin(v.x * 4.4f + v.y * 3.1f + seed) * Mathf.Cos(v.z * 4.2f - seed));
                float ridge2 = Mathf.Sin(v.y * 8.5f + v.x * 5.2f + seed) * 0.5f;
                float strata = Mathf.Sin(v.y * 12.0f + seed) * 0.045f;
                float disp = 0.86f + (0.28f * ridge1) + (0.10f * ridge2) + strata;

                v.x *= disp * (1.05f + (variant == 1 ? 0.14f : -0.05f));
                v.y *= disp * (0.94f + (variant == 2 ? 0.12f : 0f));
                v.z *= disp * 1.08f;

                // Slight organic tilt/asymmetry & flat-grounded base embedded into mud mound
                v.x += v.y * (variant == 0 ? 0.12f : -0.10f);
                if (v.y < -0.22f)
                {
                    v.y = -0.22f + ((v.y + 0.22f) * 0.30f);
                }

                verts[i] = v;
            }

            var mesh = new Mesh { name = $"dw_sculpted_boulder_v{variant}" };
            mesh.vertices = verts;
            mesh.uv = src.uv;
            mesh.triangles = src.triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Object.DestroyImmediate(temp);
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateOrganicMudPuddleMesh(int variant)
        {
            string meshPath = $"{MeshesDir}/dw_organic_mud_puddle_v{variant}.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            const int segments = 32;
            float seed = (variant + 1) * 9.3f;
            var verts = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var tris = new int[segments * 3];

            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                // Organic irregular shoreline wave
                float r = 0.5f * (0.86f
                    + (0.11f * Mathf.Sin(ang * 3f + seed))
                    + (0.07f * Mathf.Cos(ang * 5f - seed * 0.7f))
                    + (0.04f * Mathf.Sin(ang * 8f + seed * 1.3f)));
                float x = Mathf.Cos(ang) * r;
                float z = Mathf.Sin(ang) * r;
                verts[i + 1] = new Vector3(x, 0f, z);
                uvs[i + 1] = new Vector2(0.5f + x, 0.5f + z);

                int next = (i + 1) % segments;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next + 1;
                tris[i * 3 + 2] = i + 1;
            }

            var mesh = new Mesh { name = $"dw_organic_mud_puddle_v{variant}" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateSculptedHollowStumpMesh()
        {
            string meshPath = MeshesDir + "/dw_hollow_stump_cover.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            const int rings = 10;
            const int sides = 14;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float y = t;
                float flare = Mathf.Pow(Mathf.Clamp01(1f - (t / 0.45f)), 2.0f);
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = u * Mathf.PI * 2f;
                    float rootFlute = 1f + (flare * (0.65f + 0.45f * Mathf.Cos(6f * ang + 1.2f)));
                    float bark = 1f + (0.12f * Mathf.Sin(ang * 8f + t * 6f)) + (0.07f * Mathf.Cos(ang * 13f));
                    float rad = 0.42f * rootFlute * bark * Mathf.Lerp(1.05f, 0.84f, t);
                    float vy = y;
                    if (r == rings)
                    {
                        vy += Mathf.Abs(Mathf.Sin(ang * 3f + 0.8f)) * 0.16f;
                    }

                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, vy, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2(u * 2.5f, t * 2.0f));
                }
            }

            AppendTubeTriangles(tris, 0, rings, sides);
            var mesh = new Mesh { name = "dw_hollow_stump_cover" };
            mesh.vertices = verts.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        public static Mesh CreateVolumetricGodRayConeMesh()
        {
            string meshPath = MeshesDir + "/dw_godray_cone_3d.asset";
            EnsureDir();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 1. 16-sided open volumetric cone (origin at Y=0, flares downward along -Y to Y=-1)
            const int sides = 16;
            const float topR = 0.18f;
            const float botR = 1.15f;
            int coneStart = verts.Count;
            for (int s = 0; s <= sides; s++)
            {
                float u = s / (float)sides;
                float ang = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang);
                float cz = Mathf.Sin(ang);
                verts.Add(new Vector3(cx * topR, 0f, cz * topR));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(cx * botR, -1f, cz * botR));
                uvs.Add(new Vector2(u, 1f));
            }

            for (int s = 0; s < sides; s++)
            {
                int a = coneStart + (s * 2);
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            // 2. Two crossed axial God Ray core fins inside the cone for rich volumetric density from every angle
            for (int f = 0; f < 2; f++)
            {
                float ang = f * Mathf.PI * 0.5f;
                Vector3 sideVec = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                int finStart = verts.Count;
                verts.Add(-sideVec * topR); uvs.Add(new Vector2(0f, 0f));
                verts.Add(sideVec * topR); uvs.Add(new Vector2(1f, 0f));
                verts.Add(sideVec * botR + Vector3.down); uvs.Add(new Vector2(1f, 1f));
                verts.Add(-sideVec * botR + Vector3.down); uvs.Add(new Vector2(0f, 1f));
                tris.Add(finStart); tris.Add(finStart + 1); tris.Add(finStart + 2);
                tris.Add(finStart); tris.Add(finStart + 2); tris.Add(finStart + 3);
            }

            var mesh = new Mesh { name = "dw_godray_cone_3d" };
            mesh.vertices = verts.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static Vector3 AddCrookedBranchTube(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 origin,
            Vector3 dir,
            float length,
            float baseRadius,
            float seed)
        {
            const int rings = 7;
            const int sides = 6;
            int startIdx = verts.Count;

            Vector3 forward = dir.normalized;
            Vector3 refUp = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 right = Vector3.Cross(refUp, forward).normalized;
            Vector3 up = Vector3.Cross(forward, right).normalized;
            Vector3 midPoint = origin + (forward * (length * 0.52f));

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float kink1 = Mathf.Sin(t * 4.2f + seed) * length * 0.11f;
                float kink2 = Mathf.Cos(t * 3.5f - seed) * length * 0.08f;
                Vector3 center = origin + (forward * (t * length)) + (right * kink1) + (up * kink2);
                if (r == rings / 2)
                {
                    midPoint = center;
                }

                float radius = Mathf.Lerp(baseRadius, baseRadius * 0.14f, Mathf.Pow(t, 0.85f));
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = u * Mathf.PI * 2f;
                    float jagged = 1f + (0.14f * Mathf.Sin(ang * 5f + seed));
                    Vector3 offset = (right * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * (radius * jagged);
                    verts.Add(center + offset);
                    uvs.Add(new Vector2(u, t * 2.2f));
                }
            }

            AppendTubeTriangles(tris, startIdx, rings, sides);
            return midPoint;
        }

        private static void AppendTubeTriangles(List<int> tris, int startIdx, int rings, int sides)
        {
            int stride = sides + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = startIdx + (r * stride) + s;
                    int b = a + 1;
                    int c = a + stride + 1;
                    int d = a + stride;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                    tris.Add(a);
                    tris.Add(d);
                    tris.Add(c);
                }
            }
        }

        private static void EnsureDir()
        {
            if (!Directory.Exists(MeshesDir))
            {
                Directory.CreateDirectory(MeshesDir);
            }
        }
    }
}
