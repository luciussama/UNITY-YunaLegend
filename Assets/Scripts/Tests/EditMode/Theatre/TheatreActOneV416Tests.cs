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
        public void SupportVisualAuditCoversAllElevenKindsAndSplitsOnlyRailingSupports()
        {
            TheatreSupportKind[] allKinds = (TheatreSupportKind[])Enum.GetValues(typeof(TheatreSupportKind));
            Assert.AreEqual(11, allKinds.Length);

            foreach (TheatreSupportKind kind in allKinds)
            {
                TheatreSupportVisualSpec spec = TheatreSupportVisualSpec.ForKind(kind);
                bool expectedRailing = kind == TheatreSupportKind.Scaffold || kind == TheatreSupportKind.GridWalkway;
                Assert.AreEqual(expectedRailing, spec.HasRailing, "HasRailing mismatch for " + kind);

                if (expectedRailing)
                {
                    Assert.Greater(spec.BaseSortingOrder, TheatreStageLightSpec.LightOrder, "Base deck must render above stage light/darkness");
                    Assert.Less(spec.BaseSortingOrder, TheatreSupportVisualSpec.YunaStandingRigSortingOrder, "Base deck must render behind Yuna");
                    Assert.Greater(spec.RailingSortingOrder, TheatreSupportVisualSpec.YunaStandingRigSortingOrder, "Railing must render in front of Yuna");
                    Assert.IsNotEmpty(spec.BaseSpriteFileName);
                    Assert.IsNotEmpty(spec.RailingSpriteFileName);
                    Assert.AreNotEqual(spec.BaseSpriteFileName, spec.RailingSpriteFileName);
                }
                else
                {
                    Assert.AreEqual(12, spec.BaseSortingOrder, "Non-railing supports keep their existing sorting order");
                    Assert.AreEqual(0, spec.RailingSortingOrder);
                    Assert.IsEmpty(spec.RailingSpriteFileName);
                }
            }

            TheatreSupportVisualSpec scaffold = TheatreSupportVisualSpec.ForKind(TheatreSupportKind.Scaffold);
            Assert.AreEqual(120f / 371f, scaffold.TopInset, 0.0001f, "Scaffold landing must align with the wooden plank deck (y=120/371), not the handrail (0.20)");

            TheatreSupportVisualSpec walkway = TheatreSupportVisualSpec.ForKind(TheatreSupportKind.GridWalkway);
            Assert.AreEqual(489f / 611f, walkway.TopInset, 0.0001f, "GridWalkway landing must align with the walkway deck surface (y=489/611)");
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
        public void BuiltTheatreScenePlacesDeckBehindYunaAndRailingInFrontAcrossAll72Supports()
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
                int nonRailingSupportCount = 0;

                for (int i = 0; i < TheatreRhythmRoute.Count; i++)
                {
                    Transform platform = platforms.GetChild(i);
                    TheatreSupportKind kind = TheatreRhythmRoute.Kind(i);
                    TheatreSupportVisualSpec spec = TheatreSupportVisualSpec.ForKind(kind);
                    float top = TheatreRhythmRoute.Top(i);

                    var box = platform.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(box);
                    Assert.AreEqual(top, box.bounds.max.y, 0.0001f, "Collider top must remain untouched on support " + i);

                    Transform visual = platform.Find("Visual");
                    Assert.IsNotNull(visual, "Visual missing on support " + i);
                    var baseRenderer = visual.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(baseRenderer);
                    if (kind != TheatreSupportKind.Spotlight)
                    {
                        Assert.AreEqual(spec.ResolveVisualCenterY(top), visual.position.y, 0.0005f, "Deck center Y mismatch on support " + i);
                    }

                    Transform railing = platform.Find("RailingVisual");
                    if (spec.HasRailing)
                    {
                        railingSupportCount++;
                        Assert.IsNotNull(railing, "RailingVisual missing on railing support " + i + " (" + kind + ")");
                        var railingRenderer = railing.GetComponent<SpriteRenderer>();
                        Assert.IsNotNull(railingRenderer);

                        Assert.Less(baseRenderer.sortingOrder, yunaOrder, "Deck/structure must be behind Yuna on support " + i);
                        Assert.Greater(baseRenderer.sortingOrder, TheatreStageLightSpec.LightOrder, "Deck/structure must stay above StageDarkness/StageLight on support " + i);
                        Assert.Greater(railingRenderer.sortingOrder, yunaOrder, "Railing must be in front of Yuna on support " + i);
                        Assert.Greater(railingRenderer.bounds.max.y, top + 0.15f, "Railing must rise above Yuna's landing deck height on support " + i);

                        Assert.AreEqual(visual.position, railing.position, "RailingVisual must align identically with Visual on support " + i);
                        Assert.AreEqual(visual.lossyScale, railing.lossyScale, "RailingVisual scale must match Visual on support " + i);
                        Assert.AreEqual(0, railing.GetComponentsInChildren<Collider2D>(true).Length, "RailingVisual must remain purely visual");
                    }
                    else
                    {
                        nonRailingSupportCount++;
                        Assert.IsNull(railing, "Non-railing support " + i + " (" + kind + ") must not have RailingVisual");
                        Assert.AreEqual(12, baseRenderer.sortingOrder);
                    }
                }

                Assert.AreEqual(16, railingSupportCount, "5 Scaffolds + 11 GridWalkways = 16 supports with railing");
                Assert.AreEqual(56, nonRailingSupportCount, "Remaining 56 supports have no railing");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
    }
}
