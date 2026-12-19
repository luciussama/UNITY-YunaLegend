using NUnit.Framework;
using UnityEngine;
using YunaLegend.City.Core;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Tests
{
    public sealed class CityQueueRenderingTests
    {
        [Test]
        public void EntryQueueFeetFollowTheStreetElevationInsteadOfFloatingAtThePlazaHeight()
        {
            var root = new GameObject("QueueElevationTest");
            try
            {
                var catalog = CityMazeCatalog.CreateDefault();
                CityStreetBlocker entry = null;
                foreach (var queue in catalog.StreetBlockers)
                {
                    if (queue.Id == "blk_portal_plaza_entry")
                    {
                        entry = queue;
                    }
                }
                Assert.IsNotNull(entry);
                root.transform.position = new Vector3(entry.CenterX,
                    catalog.GetGroundElevation(entry.CenterX, entry.CenterZ), entry.CenterZ);
                var template = CityAdultRigHelper.PrepareSharedTemplate();
                var assets = CityTheaterQueueView.PrepareSharedAssets(root.transform, template);
                var view = new CityTheaterQueueView(root.transform, entry.WaitingPeople, assets, 0f, catalog);
                for (int step = 0; step <= 2; step++)
                {
                    view.Sync(step * 0.5f, step * 0.2f);
                    int visitors = 0;
                    foreach (Transform child in root.transform)
                    {
                        if (!child.name.StartsWith("FestivalVisitor_"))
                        {
                            continue;
                        }
                        visitors++;
                        Vector3 position = child.position;
                        Assert.AreEqual(catalog.GetGroundElevation(position.x, position.z) + 0.004f,
                            position.y, 0.0001f);
                    }
                    Assert.AreEqual(entry.WaitingPeople.Count, visitors);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SculptedCordonsKeepTwoRenderersAndABoundedStaticMeshBudget()
        {
            var root = new GameObject("CordonBudgetTest");
            try
            {
                var catalog = CityMazeCatalog.CreateDefault();
                var view = CityCordonView.Build(root.transform, catalog.PlazaCordons, catalog);
                var renderers = view.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(2, renderers.Length);
                int vertices = 0;
                foreach (var filter in view.GetComponentsInChildren<MeshFilter>())
                {
                    vertices += filter.sharedMesh.vertexCount;
                }
                Debug.Log("CORDON_STATIC_VERTICES=" + vertices);
                Assert.Less(vertices, 60000);
                foreach (var renderer in renderers)
                {
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CachedQueuePosesHaveFiniteHumanSizedGeometryBeforeFirstRender()
        {
            var root = new GameObject("QueueGeometryTest");
            try
            {
                CityAdultRigHelper.SharedAdultRigTemplate template = CityAdultRigHelper.PrepareSharedTemplate();
                var assets = CityTheaterQueueView.PrepareSharedAssets(root.transform, template);
                Assert.IsNotNull(assets);
                float envelope = 0f;
                foreach (Mesh[] poses in new[] { assets.IdlePoses, assets.WalkingPoses })
                {
                    foreach (Mesh mesh in poses)
                    {
                        foreach (Vector3 vertex in mesh.vertices)
                        {
                            if (vertex.y >= 0.7f && vertex.y <= 1f)
                            {
                                envelope = Mathf.Max(envelope, new Vector2(vertex.x, vertex.z).magnitude * 1.13f);
                            }
                        }
                    }
                }
                Debug.Log("CROWD_ROPE_HEIGHT_ENVELOPE=" + envelope);
                Assert.Less(envelope + 0.075f + 0.06f, CityCrowdStaging.MinimumCordonClearance);
                Debug.Log("PLAZA_PEOPLE=" + CityMazeCatalog.CreateDefault().PlazaEnclosure.Count);
                foreach (Mesh[] poses in new[] { assets.IdlePoses, assets.WalkingPoses })
                {
                    foreach (Mesh mesh in poses)
                    {
                        Assert.Greater(mesh.vertexCount, 100, mesh.name);
                        Assert.Greater(mesh.GetIndexCount(0), 0, mesh.name);
                        Vector3 size = mesh.bounds.size;
                        Assert.IsFalse(float.IsNaN(size.x) || float.IsNaN(size.y) || float.IsNaN(size.z), mesh.name);
                        Assert.That(size.y, Is.InRange(1.5f, 3f), mesh.name);
                        Assert.That(size.x, Is.InRange(0.2f, 2f), mesh.name);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MissingAdultMeshReturnsNullAssetsWithoutThrowing()
        {
            var root = new GameObject("QueueMissingMeshTest");
            try
            {
                var template = new CityAdultRigHelper.SharedAdultRigTemplate
                {
                    SkinnedMesh = null,
                    AdultMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")),
                    FallbackCoatMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")),
                    JointPositions = new Vector3[CityAdultRigHelper.BoneCount],
                    LocalBounds = new Bounds(Vector3.zero, Vector3.one)
                };
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                    "City theater queue requires the approved readable adult mesh.");
                var assets = CityTheaterQueueView.PrepareSharedAssets(root.transform, template);
                Assert.IsNull(assets);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void QueueViewWithNullAssetsBuildsNoVisitorsAndSyncsSafely()
        {
            var root = new GameObject("QueueNullAssetsTest");
            try
            {
                var catalog = CityMazeCatalog.CreateDefault();
                CityStreetBlocker entry = null;
                foreach (var queue in catalog.StreetBlockers)
                {
                    if (queue.Id == "blk_portal_plaza_entry")
                    {
                        entry = queue;
                    }
                }
                Assert.IsNotNull(entry);
                var view = new CityTheaterQueueView(root.transform, entry.WaitingPeople, null, 0f, catalog);
                Assert.AreEqual(0, view.VisitorCount);
                Assert.DoesNotThrow(() => view.Sync(0.5f, 0.2f));
                Assert.AreEqual(0, CityStreetBlockersView.QueuePoseCount(null));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void StreetBlockersConstructionDoesNotThrowAndBuildsCrowds()
        {
            var root = new GameObject("StreetBlockersConstructionTest");
            try
            {
                var catalog = CityMazeCatalog.CreateDefault();
                CityStreetBlockersView view = null;
                Assert.DoesNotThrow(() => view = new CityStreetBlockersView(root.transform, catalog));
                Assert.IsNotNull(view);
                Assert.Greater(view.TheaterVisitorCount, 0);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
