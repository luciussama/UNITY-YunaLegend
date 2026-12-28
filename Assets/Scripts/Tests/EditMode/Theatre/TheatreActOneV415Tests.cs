using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreActOneV415Tests
    {
        [Test]
        public void OpeningExplicitlyRegistersWithCentralPresentationAndTouchGateCoversContainer()
        {
            var canvas = new GameObject("TheatreCanvas", typeof(Canvas), typeof(CanvasScaler));
            var host = new GameObject("Opening", typeof(TheatreOpeningDialogueView));
            try
            {
                host.GetComponent<TheatreOpeningDialogueView>().Bind(canvas.transform);
                Assert.IsNotNull(canvas.GetComponentInChildren<DialoguePanelView>(true));
                canvas.AddComponent<TheatreHudController>().RebuildControls();
                Transform controls = canvas.transform.Find("Theatre_MobileControls");
                Assert.IsNotNull(controls.GetComponent<TouchControlVisibility>());
                foreach (MobileControlLayout layout in controls.GetComponentsInChildren<MobileControlLayout>(true))
                {
                    Assert.IsNotNull(layout.GetComponent<TouchControlVisibility>());
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void ApprovedTopArtIsImportedAsSpriteWithoutChangingSourcePixels()
        {
            const string path = "Assets/Art/Theatre/Sprites/theatre_curtain_top_rope.png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.IsNotNull(sprite);
            Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(1600, 512)));
        }

        [Test]
        public void ClothExtendsBelowFinalCameraAndTopGripIsOnGoldenRope()
        {
            Mesh body = TheatreCurtainView.CreateClothMesh();
            Mesh top = TheatreCurtainView.CreateTopMesh();
            try
            {
                Assert.That(body.bounds.min.y, Is.LessThan(-10f));
                Assert.That(body.bounds.min.y, Is.EqualTo(TheatreCurtainView.ClothBottomY));
                Assert.That(top.vertices[0].y - TheatreCurtainView.RopeFromTop,
                    Is.EqualTo(TheatreCurtainSlide.EntryY).Within(0.001f));
                Assert.That(TheatreCurtainSlide.EndY, Is.LessThan(2f));
                Assert.That(TheatreCurtainSlide.EndY, Is.GreaterThan(TheatreCurtainSlide.StageFloorY));
                Assert.That(TheatreCurtainSlide.DurationSeconds, Is.InRange(9f, 12f));
                Assert.That(TheatreCurtainSlide.SpeedAt(TheatreCurtainSlide.DurationSeconds),
                    Is.GreaterThanOrEqualTo(TheatreCurtainSlide.SpeedAt(0) * 3));
                for (int i = 0; i <= 100; i++)
                {
                    Assert.That(TheatreCurtainSlide.AtParameter(i / 100f).TangentY, Is.LessThanOrEqualTo(0f));
                }
            }
            finally
            {
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(top);
            }
        }
    }
}
