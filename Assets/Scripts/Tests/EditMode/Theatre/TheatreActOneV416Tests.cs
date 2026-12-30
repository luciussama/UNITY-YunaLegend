using System;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    [TestFixture]
    public sealed class TheatreActOneV416Tests
    {
        private const string ScenePath = "Assets/Scenes/Theatre_Gameplay.unity";

        [Test]
        public void SupportVisualAuditCoversAllElevenKindsWithBaseBehindYunaAndRailingInFront()
        {
            TheatreSupportKind[] allKinds = (TheatreSupportKind[])Enum.GetValues(typeof(TheatreSupportKind));
            Assert.AreEqual(11, allKinds.Length);

            foreach (TheatreSupportKind kind in allKinds)
            {
                TheatreSupportVisualSpec spec = TheatreSupportVisualSpec.ForKind(kind);
                bool expectedRailing = kind == TheatreSupportKind.Scaffold || kind == TheatreSupportKind.GridWalkway;
                Assert.AreEqual(expectedRailing, spec.HasRailing, "HasRailing mismatch for " + kind);
                Assert.Greater(spec.BaseSortingOrder, TheatreStageLightSpec.LightOrder, "Base support must render above StageLight/StageDarkness for " + kind);
                Assert.Less(spec.BaseSortingOrder, TheatreSupportVisualSpec.YunaStandingRigSortingOrder, "Base support must render behind Yuna so feet/legs are never occluded for " + kind);

                if (expectedRailing)
                {
                    Assert.Greater(spec.RailingSortingOrder, TheatreSupportVisualSpec.YunaStandingRigSortingOrder, "Railing must render in front of Yuna");
                    Assert.IsNotEmpty(spec.BaseSpriteFileName);
                    Assert.IsNotEmpty(spec.RailingSpriteFileName);
                    Assert.AreNotEqual(spec.BaseSpriteFileName, spec.RailingSpriteFileName);
                }
                else
                {
                    Assert.AreEqual(0, spec.RailingSortingOrder);
                    Assert.IsEmpty(spec.RailingSpriteFileName);
                }
            }

            Assert.AreEqual(120f / 371f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.Scaffold).TopInset, 0.0001f);
            Assert.AreEqual(323f / 757f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.Lantern).TopInset, 0.0001f);
            Assert.AreEqual(52f / 566f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.LightBox).TopInset, 0.0001f);
            Assert.AreEqual(313f / 736f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.SceneryBar).TopInset, 0.0001f);
            Assert.AreEqual(489f / 611f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.GridWalkway).TopInset, 0.0001f);
            Assert.AreEqual(284f / 749f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.GridDeck).TopInset, 0.0001f);
            Assert.AreEqual(196f / 823f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.Drum).TopInset, 0.0001f);
            Assert.AreEqual(92f / 559f, TheatreSupportVisualSpec.ForKind(TheatreSupportKind.RopeBar).TopInset, 0.0001f);
        }

        [Test]
        public void SpotlightRotatedLandingSurfaceTracksHousingTiltAndScaleAcrossAll15RouteSpotlights()
        {
            for (int index = 10; index <= 24; index++)
            {
                Assert.AreEqual(TheatreSupportKind.Spotlight, TheatreRhythmRoute.Kind(index));
                TheatreStageLightSpec lightSpec = TheatreStageLightSpec.ForSupport(index);
                TheatreSpotlightHousingSpec housingSpec = TheatreSpotlightHousingSpec.ForSupport(index);

                TheatreSupportVisualSpec.ResolveRouteSpotlightVisualCenter(index, out float cx, out float cy);
                TheatreSupportVisualSpec.GetSpotlightRotatedContactOffset(lightSpec.Angle, housingSpec.Scale, out float dx, out float dy);

                // Rotated housing top contact point (cx + dx, cy + dy) must coincide with Yuna's exact landing feet point (X, Top).
                Assert.AreEqual(TheatreRhythmRoute.X(index), cx + dx, 0.0001f, "Spotlight landing X mismatch at " + index);
                Assert.AreEqual(TheatreRhythmRoute.Top(index), cy + dy, 0.0001f, "Spotlight landing Y mismatch at " + index);

                if (lightSpec.Angle < -10f)
                {
                    Assert.Greater(cx, TheatreRhythmRoute.X(index), "Negative tilt swings housing left, so visual center shifts right to keep housing under Yuna at " + index);
                }
                else if (lightSpec.Angle > 10f)
                {
                    Assert.Less(cx, TheatreRhythmRoute.X(index), "Positive tilt swings housing right, so visual center shifts left to keep housing under Yuna at " + index);
                }
            }
        }

        [TestCase("support_scaffold.png", "support_scaffold_base.png", "support_scaffold_railing.png", 954, 371)]
        [TestCase("support_gridwalkway.png", "support_gridwalkway_base.png", "support_gridwalkway_railing.png", 1750, 611)]
        public void SplitRailingSpritesPreserveSourceCanvasDimensionsAndFullRectRegistration(
            string sourceFile,
            string baseFile,
            string railingFile,
            int expectedWidth,
            int expectedHeight)
        {
            const string folder = "Assets/Art/Theatre/Sprites/";
            Sprite source = AssetDatabase.LoadAssetAtPath<Sprite>(folder + sourceFile);
            Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + baseFile);
            Sprite railingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + railingFile);

            Assert.IsNotNull(source, sourceFile);
            Assert.IsNotNull(baseSprite, baseFile);
            Assert.IsNotNull(railingSprite, railingFile);

            Vector2 expectedSize = new Vector2(expectedWidth, expectedHeight);
            Assert.AreEqual(expectedSize, source.rect.size);
            Assert.AreEqual(expectedSize, baseSprite.rect.size);
            Assert.AreEqual(expectedSize, railingSprite.rect.size);
            Assert.AreEqual(source.bounds.size, baseSprite.bounds.size);
            Assert.AreEqual(source.bounds.size, railingSprite.bounds.size);

            foreach (string file in new[] { baseFile, railingFile })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(folder + file);
                Assert.IsNotNull(importer);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, file + " must use FullRect for exact layer registration");
            }
        }

        [Test]
        public void BuiltTheatreSceneAlignsLandingSurfaceAndSortingAcrossAll72Supports()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                var player = UnityEngine.Object.FindFirstObjectByType<TheatrePlayerController>();
                Assert.IsNotNull(player);
                Assert.IsTrue(player.EnsureRigReady());
                var yunaSortingGroup = player.RigView.GetComponent<SortingGroup>();
                int yunaOrder = yunaSortingGroup != null
                    ? yunaSortingGroup.sortingOrder
                    : TheatreSupportVisualSpec.YunaStandingRigSortingOrder;
                Assert.AreEqual(TheatreSupportVisualSpec.YunaStandingRigSortingOrder, yunaOrder);

                Transform platforms = GameObject.Find("Platforms").transform;
                Assert.AreEqual(TheatreRhythmRoute.Count, platforms.childCount);

                int railingSupportCount = 0;
                int spotlightCount = 0;

                for (int i = 0; i < TheatreRhythmRoute.Count; i++)
                {
                    Transform platform = platforms.GetChild(i);
                    TheatreSupportKind kind = TheatreRhythmRoute.Kind(i);
                    TheatreSupportVisualSpec spec = TheatreSupportVisualSpec.ForKind(kind);
                    float x = TheatreRhythmRoute.X(i);
                    float top = TheatreRhythmRoute.Top(i);

                    var box = platform.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(box);
                    Assert.AreEqual(top, box.bounds.max.y, 0.0001f, "Collider top must remain untouched on support " + i);

                    Transform visual = platform.Find("Visual");
                    Assert.IsNotNull(visual, "Visual missing on support " + i);
                    var baseRenderer = visual.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(baseRenderer);
                    Assert.Less(baseRenderer.sortingOrder, yunaOrder, "Base structure/deck must render behind Yuna on support " + i);
                    Assert.Greater(baseRenderer.sortingOrder, TheatreStageLightSpec.LightOrder, "Base structure/deck must render above StageLight/StageDarkness on support " + i);

                    if (kind == TheatreSupportKind.Spotlight)
                    {
                        spotlightCount++;
                        TheatreSupportVisualSpec.ResolveRouteSpotlightVisualCenter(i, out float expectedCx, out float expectedCy);
                        Assert.AreEqual(expectedCx, visual.position.x, 0.0005f, "Spotlight rotated center X mismatch on support " + i);
                        Assert.AreEqual(expectedCy, visual.position.y, 0.0005f, "Spotlight rotated center Y mismatch on support " + i);
                    }
                    else
                    {
                        Assert.AreEqual(x, visual.position.x, 0.0005f, "Support center X mismatch on support " + i);
                        Assert.AreEqual(spec.ResolveVisualCenterY(top), visual.position.y, 0.0005f, "Deck center Y mismatch on support " + i);
                    }

                    Transform railing = platform.Find("RailingVisual");
                    if (spec.HasRailing)
                    {
                        railingSupportCount++;
                        Assert.IsNotNull(railing, "RailingVisual missing on railing support " + i + " (" + kind + ")");
                        var railingRenderer = railing.GetComponent<SpriteRenderer>();
                        Assert.IsNotNull(railingRenderer);
                        Assert.Greater(railingRenderer.sortingOrder, yunaOrder, "Railing must render in front of Yuna on support " + i);
                        Assert.Greater(railingRenderer.bounds.max.y, top + 0.15f, "Railing must rise above Yuna's landing deck height on support " + i);
                        Assert.AreEqual(visual.position, railing.position);
                        Assert.AreEqual(visual.lossyScale, railing.lossyScale);
                        Assert.AreEqual(0, railing.GetComponentsInChildren<Collider2D>(true).Length);
                    }
                    else
                    {
                        Assert.IsNull(railing, "Non-railing support " + i + " (" + kind + ") must not have RailingVisual");
                    }
                }

                Assert.AreEqual(16, railingSupportCount, "5 Scaffolds + 11 GridWalkways = 16 supports with railing");
                Assert.AreEqual(15, spotlightCount, "Supports 10..24 = 15 tilted route spotlights");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
