using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV413Tests
    {
        [TestCase(10, 16.05f, 8.022017f, 2.15f)]
        [TestCase(11, 18.949999f, 8.198677f, 2.3f)]
        [TestCase(12, 21.499998f, 8.230775f, 2f)]
        [TestCase(13, 24.349998f, 8.2470875f, 2.15f)]
        [TestCase(14, 26.749998f, 8.399516f, 2.3f)]
        [TestCase(15, 29.649998f, 8.640553f, 2f)]
        [TestCase(16, 32.199997f, 8.792879f, 2.15f)]
        [TestCase(17, 35.049995f, 8.809136f, 2.3f)]
        [TestCase(18, 37.449997f, 8.841308f, 3.2f)]
        [TestCase(19, 40.35f, 9.018064f, 2.15f)]
        [TestCase(20, 42.899998f, 9.256255f, 2.3f)]
        [TestCase(21, 45.749996f, 9.382732f, 2f)]
        [TestCase(22, 48.149998f, 9.388005f, 2.15f)]
        [TestCase(23, 51.05f, 9.44015f, 2.3f)]
        [TestCase(24, 53.6f, 9.638575f, 2f)]
        public void SupportMetricsMatchFrozenV412Scene(int index, float x, float centerY, float width)
        {
            Assert.AreEqual(x, TheatreRhythmRoute.X(index), 0.0001f);
            Assert.AreEqual(centerY + 0.14f, TheatreRhythmRoute.Top(index), 0.0001f);
            Assert.AreEqual(width, TheatreRhythmRoute.SupportWidth(index), 0.0001f);
            Assert.AreEqual(TheatreSupportKind.Spotlight, TheatreRhythmRoute.Kind(index));
        }

        [Test]
        public void HousingVariationsAreDeterministicBoundedAndDifferentForAdjacentFixtures()
        {
            int[] indices = { 3, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 48, 60, 66, 74, 82 };
            TheatreSpotlightHousingSpec? previous = null;
            foreach (int index in indices)
            {
                var spec = TheatreSpotlightHousingSpec.ForSupport(index);
                Assert.AreEqual(spec, TheatreSpotlightHousingSpec.ForSupport(index));
                Assert.That(spec.Scale, Is.InRange(0.90f, 1.15f));
                Assert.That(spec.Red, Is.InRange(0.90f, 1f));
                Assert.That(spec.Green, Is.InRange(0.90f, 1f));
                Assert.That(spec.Blue, Is.InRange(0.90f, 1f));
                if (previous.HasValue)
                {
                    Assert.AreNotEqual(previous.Value.Scale, spec.Scale, "index " + index);
                    Assert.AreNotEqual(new Vector3(previous.Value.Red, previous.Value.Green, previous.Value.Blue),
                        new Vector3(spec.Red, spec.Green, spec.Blue), "index " + index);
                }
                previous = spec;
            }
        }

        [Test]
        public void EveryHousingRotatesAroundFixedSuspensionAndBeamStartsAtTransformedLens()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Theatre_Gameplay.unity");
            try
            {
                var lights = Object.FindObjectsByType<TheatreStageLightView>(FindObjectsSortMode.None);
                Assert.AreEqual(21, lights.Length);
                foreach (var light in lights)
                {
                    int index = light.SupportIndex;
                    var platform = light.transform.parent;
                    var visual = platform.Find("Visual");
                    var renderer = visual.GetComponent<SpriteRenderer>();
                    var suspension = platform.GetComponentInChildren<TheatreSuspensionView>();
                    var spec = TheatreStageLightSpec.ForSupport(index);
                    var housing = TheatreSpotlightHousingSpec.ForSupport(index);
                    bool route = platform.parent.name == "Platforms";
                    float top = TheatreStageLightSpec.AnchorTop(index);
                    float width = route ? Mathf.Min(TheatreRhythmRoute.SupportWidth(index), 1.15f) : 1.15f;
                    Vector3 v412Center = new Vector3(TheatreStageLightSpec.AnchorX(index), route ? top - 0.105f : top + 4.5f, 0f);
                    Vector3 anchor;
                    if (route)
                    {
                        TheatreSupportVisualSpec.ResolveRouteSpotlightSuspensionAnchor(index, out float ax, out float ay);
                        anchor = new Vector3(ax, ay, 0f);
                    }
                    else
                    {
                        anchor = v412Center + Vector3.up * 0.75f;
                    }
                    Assert.Less(Vector3.Distance(anchor, suspension.Attachment), 0.0001f);
                    Assert.AreEqual(44f, suspension.RiggingTopY);
                    Assert.AreEqual(44f, suspension.GetComponent<SpriteRenderer>().bounds.max.y, 0.001f);
                    Assert.AreEqual(spec.Angle, Mathf.DeltaAngle(0f, visual.eulerAngles.z), 0.001f);
                    Assert.AreEqual(0f, Mathf.DeltaAngle(light.transform.eulerAngles.z, visual.eulerAngles.z), 0.001f);
                    Vector3 fixedTop = visual.TransformPoint(new Vector3(0f, renderer.sprite.bounds.size.y * 0.5f, 0f));
                    Assert.Less(Vector3.Distance(anchor, fixedTop), 0.0001f);
                    Vector3 lens = visual.TransformPoint(new Vector3(
                        0.16f / width * renderer.sprite.bounds.size.x,
                        -0.40f / 1.5f * renderer.sprite.bounds.size.y, 0f));
                    Vector3 apex = light.Cone.transform.TransformPoint(new Vector3(0f,
                        light.Cone.sprite.bounds.size.y * 0.5f, 0f));
                    Assert.LessOrEqual(Vector3.Distance(lens, apex), 0.05f);
                    Assert.Less(Vector3.Distance(lens, light.Lens.transform.position), 0.0001f);
                    Assert.AreEqual(housing.Scale, visual.lossyScale.y * renderer.sprite.bounds.size.y / 1.5f, 0.0001f);
                    Assert.AreEqual(new Color(housing.Red, housing.Green, housing.Blue, 1f), renderer.color);
                    Vector3 oldPool = v412Center + new Vector3(0.16f, -0.40f, 0f)
                        + Quaternion.Euler(0f, 0f, spec.Angle) * new Vector3(0f, -spec.Length * 0.90f, 0f);
                    Assert.Less(Vector3.Distance(oldPool, light.Pool.transform.position), 0.0001f);
                    Assert.AreEqual(new Color(spec.Red, spec.Green, spec.Blue, 0.24f), light.Pool.color);
                    Assert.AreEqual(new Color(spec.Red, spec.Green, spec.Blue, 0.90f), light.Lens.color);
                    if (route)
                    {
                        Assert.AreEqual(new Vector3(TheatreRhythmRoute.X(index), top - 0.14f, 0f), platform.position);
                        var box = platform.GetComponent<BoxCollider2D>();
                        Assert.AreEqual(new Vector2(TheatreRhythmRoute.SupportWidth(index), 0.28f), box.size);
                        Assert.AreEqual(Vector2.zero, box.offset);
                        Assert.AreEqual(top, box.bounds.max.y, 0.0001f);
                    }
                }
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
