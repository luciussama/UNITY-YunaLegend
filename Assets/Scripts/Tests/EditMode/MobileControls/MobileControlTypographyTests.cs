using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.MobileControls.Tests
{
    public sealed class MobileControlTypographyTests
    {
        [TestCase("ESPECIAL")]
        [TestCase("ESPADA")]
        public void StackedActionLabelsFitWithoutSplittingWordsOrShrinkingBelowTypographyFloor(string caption)
        {
            var root = new GameObject("ControlTypography", typeof(Canvas));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var action = new GameObject("Action", typeof(RectTransform), typeof(Image));
                action.transform.SetParent(root.transform, false);
                var label = new GameObject("MainLabel", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(action.transform, false);
                Text text = label.GetComponent<Text>();
                text.font = HudTheme.DefaultFont;
                text.fontStyle = FontStyle.Bold;
                text.text = caption;
                Canvas.ForceUpdateCanvases();
                MobileControlLayout.Attach(action.GetComponent<RectTransform>(), true, 1, 2);
                Canvas.ForceUpdateCanvases();

                float density = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f);
                float logicalFont = text.fontSize * canvas.scaleFactor / density;
                Assert.That(logicalFont, Is.GreaterThanOrEqualTo(14f - 0.001f), "Integer rounding must preserve the 14px floor.");
                Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width),
                    "The whole action name must fit on one line, including its horizontal padding.");
                Assert.IsFalse(text.resizeTextForBestFit);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
