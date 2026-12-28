using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreStageLightTests
    {
        [Test]
        public void RouteSpotlightsHaveDeterministicVariedTheatricalParameters()
        {
            TheatreStageLightSpec? previous = null;
            for (int i = 0; i < TheatreCurtainSlide.EntryIndex; i++)
            {
                if (TheatreRhythmRoute.Kind(i) != TheatreSupportKind.Spotlight)
                {
                    continue;
                }
                var spec = TheatreStageLightSpec.ForSupport(i);
                Assert.That(spec.Angle, Is.InRange(-35f, 35f));
                Assert.That(spec.Length, Is.InRange(3.5f, 7f));
                Assert.That(spec.Width, Is.InRange(spec.Length * 0.35f, spec.Length * 0.54f));
                Assert.AreEqual(spec, TheatreStageLightSpec.ForSupport(i));
                if (previous.HasValue)
                {
                    Assert.AreNotEqual(previous.Value.Angle, spec.Angle);
                    Assert.AreNotEqual(previous.Value.Length, spec.Length);
                    Assert.AreNotEqual(previous.Value.Width, spec.Width);
                    Assert.IsTrue(previous.Value.Red != spec.Red || previous.Value.Green != spec.Green || previous.Value.Blue != spec.Blue);
                }
                previous = spec;
            }
            Assert.IsTrue(previous.HasValue);
        }

        [Test]
        public void PulseRemainsSubtleAndPeriodic()
        {
            for (int i = 0; i <= 100; i++)
            {
                double phase = i / 100.0;
                Assert.That(TheatreStageLightSpec.Pulse(phase), Is.InRange(0.95f, 1.05f));
                Assert.AreEqual(TheatreStageLightSpec.Pulse(phase), TheatreStageLightSpec.Pulse(phase + 1), 0.00001f);
            }
            Assert.Greater(TheatreStageLightSpec.Pulse(0), TheatreStageLightSpec.Pulse(0.5));
        }

        [Test]
        public void EverySpotlightHasOneVisualOnlyBeamLensAndPoolAboveDarknessBehindSupports()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Theatre_Gameplay.unity");
            try
            {
                var platforms = GameObject.Find("Platforms").transform;
                int expectedCount = 0;
                int darkness = GameObject.Find("StageDarkness").GetComponent<SpriteRenderer>().sortingOrder;
                for (int i = 0; i < platforms.childCount; i++)
                {
                    var views = platforms.GetChild(i).GetComponentsInChildren<TheatreStageLightView>();
                    bool spotlight = TheatreRhythmRoute.Kind(i) == TheatreSupportKind.Spotlight;
                    Assert.AreEqual(spotlight ? 1 : 0, views.Length, "support " + i);
                    if (!spotlight)
                    {
                        continue;
                    }
                    expectedCount++;
                    var view = views[0];
                    var spec = TheatreStageLightSpec.ForSupport(i);
                    Assert.AreEqual(i, view.SupportIndex);
                    Assert.AreEqual(3, view.GetComponentsInChildren<SpriteRenderer>().Length);
                    Assert.AreEqual(0, view.GetComponentsInChildren<Collider>().Length);
                    Assert.AreEqual(0, view.GetComponentsInChildren<Collider2D>().Length);
                    Assert.AreEqual(0, view.GetComponentsInChildren<Rigidbody2D>().Length);
                    Assert.AreEqual(spec.Angle, Mathf.DeltaAngle(0, view.transform.eulerAngles.z), 0.001f);
                    Assert.AreEqual(spec.Length, view.Cone.sprite.bounds.size.y * view.Cone.transform.lossyScale.y, 0.001f);
                    Assert.AreEqual(spec.Width, view.Cone.sprite.bounds.size.x * view.Cone.transform.lossyScale.x, 0.001f);
                    Assert.AreEqual(new Color(spec.Red, spec.Green, spec.Blue, 0.38f), view.Cone.color);
                    foreach (var renderer in new[] { view.Cone, view.Pool })
                    {
                        Assert.Greater(renderer.sortingOrder, darkness);
                        Assert.Less(renderer.sortingOrder, platforms.GetChild(i).Find("Visual").GetComponent<SpriteRenderer>().sortingOrder);
                        Assert.Less(renderer.sortingOrder, 10); // Normal Yuna rig's sorting group.
                        Assert.AreEqual("YunaLegend/TheatreStageLight", renderer.sharedMaterial.shader.name);
                    }
                    Assert.AreEqual(view.Cone.color.r, view.Lens.color.r);
                    Assert.AreEqual(view.Cone.color.g, view.Pool.color.g);
                    Assert.Greater(view.Lens.sortingOrder, 12);
                }
                var rig = GameObject.Find("DecorativeRigLights");
                Assert.AreEqual(6, rig.transform.childCount);
                Assert.AreEqual(0, rig.GetComponentsInChildren<Collider2D>().Length);
                Assert.AreEqual(0, rig.GetComponentsInChildren<Collider>().Length);
                for (int j = 0; j < rig.transform.childCount; j++)
                {
                    var light = rig.transform.GetChild(j).GetComponentInChildren<TheatreStageLightView>();
                    Assert.IsNotNull(light);
                    Assert.Greater(rig.transform.GetChild(j).position.y,
                        TheatreStageLightSpec.AnchorTop(light.SupportIndex) + 4f);
                }
                Assert.AreEqual(expectedCount + 6, Object.FindObjectsByType<TheatreStageLightView>(FindObjectsSortMode.None).Length);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }

        [Test]
        public void HerSpotIsWarmerStrongerWiderAndKeepsItsAnchor()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Theatre_Gameplay.unity");
            try
            {
                var end = TheatreCurtainSlide.Sample(TheatreCurtainSlide.DurationSeconds);
                Assert.AreEqual(new Vector3(end.X + 0.5f, TheatreCurtainSlide.StageFloorY), GameObject.Find("HerSpot").transform.position);
                var cone = GameObject.Find("HerSpot_Cone").GetComponent<SpriteRenderer>();
                var ring = GameObject.Find("HerSpot_Ring").GetComponent<SpriteRenderer>();
                Assert.AreEqual(new Color(1f, 217f / 255f, 160f / 255f, 0.94f), cone.color);
                Assert.AreEqual(2.4f * 1.3f, cone.bounds.size.x, 0.001f);
                Assert.AreEqual(6.2f, cone.bounds.size.y, 0.001f);
                Assert.AreEqual(1.95f * 1.3f, ring.bounds.size.x, 0.001f);
                Assert.Greater(cone.sortingOrder, GameObject.Find("StageDarkness").GetComponent<SpriteRenderer>().sortingOrder);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
