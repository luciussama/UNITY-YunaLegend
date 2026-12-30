using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.Tests.EditMode.Dialogue
{
    public sealed class DialogueRetinaTests
    {
        [TestCase(2560, 1600, 2f, false, 1920, 1080)]
        [TestCase(2880, 1800, 2f, false, 1280, 720)]
        [TestCase(2914, 1768, 2f, false, 1920, 1080)]
        [TestCase(1458, 884, 2f, false, 1280, 720)]
        [TestCase(2560, 1664, 2f, false, 1920, 1080)]
        [TestCase(1470, 956, 1f, false, 1920, 1080)]
        [TestCase(1920, 1080, 1f, false, 1920, 1080)]
        [TestCase(1080, 2400, 2.7692308f, true, 1920, 1080)]
        [TestCase(2400, 1080, 2.7692308f, true, 1920, 1080)]
        public void RenderedFontPreservesLogicalFloorWithIndependentFramebufferDensity(
            int width, int height, float density, bool mobile, int referenceWidth, int referenceHeight)
        {
            var root = new GameObject("RetinaCanvas", typeof(Canvas), typeof(CanvasScaler));
            var controllerGo = new GameObject("RetinaController", typeof(DialoguePresentationController));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(referenceWidth, referenceHeight);
                scaler.matchWidthOrHeight = 0.5f;
                var panel = new GameObject("Dialogue", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(root.transform, false);
                var name = new GameObject("Name", typeof(RectTransform), typeof(Text));
                var body = new GameObject("Body", typeof(RectTransform), typeof(Text));
                name.transform.SetParent(panel.transform, false);
                body.transform.SetParent(panel.transform, false);
                name.GetComponent<Text>().text = "Yuna";
                body.GetComponent<Text>().text = "A cortina é de veludo. Uma fala longa preserva acentos e conteúdo integral.";
                DialoguePanelView.Bind((RectTransform)panel.transform, name.GetComponent<Text>(), body.GetComponent<Text>());
                Canvas.ForceUpdateCanvases();
                var controller = controllerGo.GetComponent<DialoguePresentationController>();
                controller.SetViewportOverride(mobile, width, height, density);
                controller.ApplyNow();
                // Independent render projection: rect units -> framebuffer -> logical pixels.
                float framebufferScale = width / ((RectTransform)canvas.transform).rect.width;
                if (!mobile && width / density >= 664f)
                {
                    float physicalCardWidth = ((RectTransform)panel.transform).rect.width * framebufferScale;
                    Assert.That(physicalCardWidth, Is.EqualTo(640f * density).Within(0.01f));
                }
                foreach (Text text in new[] { name.GetComponent<Text>(), body.GetComponent<Text>() })
                {
                    float logicalFont = text.fontSize * text.rectTransform.localScale.x * framebufferScale / density;
                    Assert.That(logicalFont, Is.GreaterThanOrEqualTo(14f - 0.001f));
                    Assert.That(logicalFont, Is.EqualTo(mobile ? (text == body.GetComponent<Text>() ? 16f : 14f)
                        : (text == body.GetComponent<Text>() ? 18f : 16f)).Within(0.001f));
                    Assert.IsFalse(text.resizeTextForBestFit);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(controllerGo);
            }
        }
    }
}
