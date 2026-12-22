using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    /// <summary>
    /// Guards the root cause of the recurring "torcicolo" (2026-12-22): the source
    /// model prop_yuna_5anos was sculpted with its face turned ~27 degrees off the
    /// body's forward axis. CityYuna3DView cancels that built-in turn with
    /// ModelFaceYawCompensationDegrees. This test MEASURES the face direction on
    /// the imported asset itself, so if the model is ever replaced or re-imported
    /// with a different turn, the test fails until the constant is re-measured —
    /// instead of the torcicolo silently coming back in playtest.
    /// </summary>
    [TestFixture]
    public sealed class CityYunaModelFaceTests
    {
        [Test]
        public void ModelFaceTurn_IsCancelledByViewCompensation()
        {
            var model = Resources.Load<GameObject>("CityProps/prop_yuna_5anos");
            if (model == null)
            {
                Assert.Ignore("prop_yuna_5anos model not available in this test environment.");
            }

            MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
            {
                Assert.Ignore("prop_yuna_5anos mesh not available in this test environment.");
            }

            string pngPath = Path.Combine(Application.dataPath,
                "Art/City/Resources/CityProps/prop_yuna_5anos_albedo.png");
            if (!File.Exists(pngPath))
            {
                Assert.Ignore("Albedo PNG not found next to the project assets.");
            }

            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(pngPath));

            Vector3[] verts = mesh.vertices;
            Vector2[] uvs = mesh.uv;
            int[] tris = mesh.triangles;
            Bounds bounds = mesh.bounds;
            float minY = bounds.min.y;
            float height = Mathf.Max(0.0001f, bounds.size.y);

            // Head centroid from the face band (shoulders-up region of the head).
            Vector3 headCentroid = Vector3.zero;
            int headCount = 0;
            for (int i = 0; i < verts.Length; i++)
            {
                float t = (verts[i].y - minY) / height;
                if (t >= 0.76f && t <= 0.97f)
                {
                    headCentroid += verts[i];
                    headCount++;
                }
            }
            Assert.Greater(headCount, 100, "Head band should contain plenty of vertices.");
            headCentroid /= headCount;

            // Area-weighted mean outward normal of the SKIN triangles of the face:
            // its XZ direction is where the sculpted face actually looks.
            double sumX = 0.0, sumZ = 0.0;
            int skinTris = 0;
            for (int ti = 0; ti + 2 < tris.Length; ti += 3)
            {
                Vector3 a = verts[tris[ti]];
                Vector3 b = verts[tris[ti + 1]];
                Vector3 c = verts[tris[ti + 2]];
                Vector3 cen = (a + b + c) / 3f;
                float t = (cen.y - minY) / height;
                if (t < 0.76f || t > 0.97f || uvs == null || uvs.Length == 0)
                {
                    continue;
                }

                Vector2 uv = (uvs[tris[ti]] + uvs[tris[ti + 1]] + uvs[tris[ti + 2]]) / 3f;
                Color col = tex.GetPixelBilinear(uv.x, uv.y);
                bool isSkin = col.r > 0.686f && col.g > 0.529f && col.b > 0.392f
                    && (col.r - col.b) > 0.137f && (col.r - col.g) < 0.275f;
                if (!isSkin)
                {
                    continue;
                }

                Vector3 n = Vector3.Cross(b - a, c - a);
                float area2 = n.magnitude;
                if (area2 < 1e-9f)
                {
                    continue;
                }

                n /= area2;
                if (Vector3.Dot(n, cen - headCentroid) < 0f)
                {
                    n = -n;
                }

                sumX += n.x * area2;
                sumZ += n.z * area2;
                skinTris++;
            }

            UnityEngine.Object.DestroyImmediate(tex);

            Assert.Greater(skinTris, 100,
                "Expected a measurable skin patch on the model's face; the measurement must not pass vacuously.");

            float measuredYaw = Mathf.Atan2((float)sumX, (float)sumZ) * Mathf.Rad2Deg;
            float residual = measuredYaw + CityYuna3DView.ModelFaceYawCompensationDegrees;
            Assert.Less(Math.Abs(residual), 4.0f,
                "The model's face is turned " + measuredYaw.ToString("0.0") + " degrees in the imported mesh, " +
                "but the view compensation is " + CityYuna3DView.ModelFaceYawCompensationDegrees.ToString("0.0") +
                ". Re-measure the asset and update ModelFaceYawCompensationDegrees so the face looks forward.");
        }

        [Test]
        public void Facing_FollowsActualTravelDirection_WhenSlidingAlongAnObstacle()
        {
            var run = new CityRun();
            SkipOpening(run);

            // Walk pure WEST into the vintage car at (-19.75, 12.6) until contact.
            for (int i = 0; i < 40; i++)
            {
                run.Step(new CityInputFrame(-1f, 0f, false, false), 0.05f);
            }

            float contactX = run.PlayerX;
            Assert.Less(contactX, -17.8f, "Setup: Yuna should be pressed against the vintage car.");

            // Push diagonally WEST+NORTH: X stays blocked by the car, she slides NORTH.
            float startX = run.PlayerX;
            float startZ = run.PlayerZ;
            for (int i = 0; i < 8; i++)
            {
                run.Step(new CityInputFrame(-1f, 0.6f, false, false), 0.05f);
            }

            float travelX = run.PlayerX - startX;
            float travelZ = run.PlayerZ - startZ;
            Assert.Less(Math.Abs(travelX), 0.05f, "Setup: the car must keep blocking westward travel during the slide.");
            Assert.Greater(travelZ, 0.5f, "Setup: Yuna should slide north along the car.");

            float travelLen = Mathf.Sqrt(travelX * travelX + travelZ * travelZ);
            float dot = (travelX / travelLen) * run.FacingX + (travelZ / travelLen) * run.FacingZ;
            Assert.Greater(dot, 0.9f,
                "While sliding along an obstacle, Facing must follow the actual travel direction, " +
                "not the requested input — facing the input is the recurring sideways-walk torcicolo.");
        }

        private static void SkipOpening(CityRun run)
        {
            // Same helper as CityCoreTests: burn through the opening until free
            // exploration at Casa da Yuna.
            for (int i = 0; i < 80 && run.Phase == CityPhase.Opening; i++)
            {
                run.Step(new CityInputFrame(0f, 0f, false, advanceDialogue: i % 2 == 0), 0.25f);
            }

            Assert.AreEqual(CityPhase.Exploring, run.Phase);
        }
    }
}
