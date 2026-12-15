using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Dialogue.Core;
using YunaLegend.Presentation;

namespace YunaLegend.Tests.EditMode.Dialogue
{
    public sealed class DialoguePresentationContractTests
    {
        [TestCase(390f, true, 366f)]
        [TestCase(844f, true, 440f)]
        [TestCase(1280f, false, 640f)]
        [TestCase(480f, false, 456f)]
        public void WidthUsesSingleResponsiveContract(float viewport, bool mobile, float expected)
        {
            Assert.That(DialoguePresentationContract.Width(viewport, mobile), Is.EqualTo(expected));
            Assert.That(DialoguePresentationContract.BodySize(mobile), Is.GreaterThanOrEqualTo(14f));
            Assert.That(DialoguePresentationContract.SpeakerSize(mobile), Is.GreaterThanOrEqualTo(14f));
        }

        [TestCase(DialoguePresentationRole.Dialogue, true, false)]
        [TestCase(DialoguePresentationRole.Dialogue, false, false)]
        [TestCase(DialoguePresentationRole.PoeticNarration, true, false)]
        [TestCase(DialoguePresentationRole.PoeticNarration, false, true)]
        public void NamedSpeechAlwaysSharesLeftAxis(DialoguePresentationRole role, bool hasHeader, bool centered)
        {
            Assert.That(DialoguePresentationContract.CenterBody(role, hasHeader), Is.EqualTo(centered));
        }

        [TestCase(18f, 0.9486833f, 18)]
        [TestCase(18f, 1.5f, 27)]
        [TestCase(16f, 2.76923f, 45)]
        [TestCase(14f, 0.527f, 8)]
        public void FractionalCanvasScaleKeepsExactLogicalFont(float size, float unit, int rasterSize)
        {
            float scale = DialoguePresentationContract.TextScale(size, unit, rasterSize);
            Assert.That(rasterSize * scale / unit, Is.EqualTo(size).Within(0.0001f));
        }

        [Test]
        public void HiddenSpeakerHasNoHeaderOrGapAndLongTextIsNeverHeightCapped()
        {
            Assert.That(DialoguePresentationContract.Height(0f, 40f), Is.EqualTo(68f));
            Assert.That(DialoguePresentationContract.Height(20f, 40f), Is.EqualTo(93f));
            Assert.That(DialoguePresentationContract.Height(0f, 700f), Is.EqualTo(728f));
        }

        [TestCase(false, 1280f, 720f)]
        [TestCase(true, 390f, 844f)]
        [TestCase(true, 844f, 390f)]
        public void DifferentStageStylesConvergeAndAdvanceActionsSurvive(bool mobile, float width, float height)
        {
            var owner = new GameObject("ContractCanvas", typeof(RectTransform), typeof(Canvas));
            var controllerObject = new GameObject("ContractController", typeof(DialoguePresentationController));
            try
            {
                var canvas = owner.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                Canvas.ForceUpdateCanvases();
                var a = Panel(owner.transform, "ArbitraryStageName", 40, FontStyle.Italic);
                var b = Panel(owner.transform, "OtherStageName", 11, FontStyle.Bold);
                var controller = controllerObject.GetComponent<DialoguePresentationController>();
                controller.SetViewportOverride(mobile, width, height);
                controller.ApplyNow();
                Canvas.ForceUpdateCanvases();
                Assert.That(a.Body.fontSize, Is.EqualTo(b.Body.fontSize));
                Assert.That(a.Body.font, Is.SameAs(b.Body.font));
                Assert.That(a.Body.fontStyle, Is.EqualTo(FontStyle.Normal));
                Assert.That(a.Body.color, Is.EqualTo(b.Body.color));
                Assert.That(a.Panel.rect.size, Is.EqualTo(b.Panel.rect.size));
                float unit = ((RectTransform)canvas.transform).rect.width / width;
                Assert.That(a.Body.fontSize * a.Body.rectTransform.localScale.x / unit,
                    Is.EqualTo(DialoguePresentationContract.BodySize(mobile)).Within(0.001f));
                var paper = a.GetComponent<Image>();
                float corner = paper.sprite.border.x * canvas.referencePixelsPerUnit
                    / paper.sprite.pixelsPerUnit / paper.pixelsPerUnitMultiplier / unit;
                Assert.That(corner, Is.EqualTo(DialoguePresentationContract.CornerRadius).Within(0.01f));
                Assert.That(a.Body.preferredHeight, Is.LessThanOrEqualTo(a.Body.rectTransform.rect.height + 1f));
                Assert.That(a.Panel.pivot, Is.EqualTo(new Vector2(0.5f, 1f)));
                Assert.That(a.Panel.position.y, Is.GreaterThan(b.Panel.position.y));
                Vector2 original = a.Panel.sizeDelta;
                controller.ApplyNow();
                Assert.That(a.Panel.sizeDelta, Is.EqualTo(original));
                var cue = a.Panel.Find("TapCueIcon").GetComponent<Image>();
                Assert.That(cue.raycastTarget, Is.False);
                int advances = 0;
                a.GetComponent<Button>().onClick.AddListener(() => advances++);
                a.GetComponent<Button>().onClick.Invoke();
                Assert.That(advances, Is.EqualTo(1));
                a.Speaker.text = "Narrador";
                controller.ApplyNow();
                Assert.That(a.Speaker.text, Is.Empty);
                Assert.That(a.Speaker.rectTransform.rect.height, Is.EqualTo(0f));
                Assert.That(a.Panel.rect.height, Is.LessThan(original.y));
                string longText = string.Join(" ", new string[20]).Replace(" ", "Uma fala longa com acentos e leitura integral. ");
                a.Body.text = longText;
                controller.ApplyNow();
                Assert.That(a.Body.text, Is.EqualTo(longText));
                Assert.That(a.Body.preferredHeight, Is.LessThanOrEqualTo(a.Body.rectTransform.rect.height + 1f));
                var scroll = a.GetComponentInChildren<ScrollRect>();
                Assert.That(scroll, Is.Not.Null, "Overflow keeps full content available by scrolling.");
                Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
                scroll.verticalNormalizedPosition = 0f;
                float scrolledY = scroll.content.anchoredPosition.y;
                controller.ApplyNow();
                Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(scrolledY).Within(0.1f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(controllerObject);
                foreach (var controller in Object.FindObjectsByType<DialoguePresentationController>(FindObjectsSortMode.None))
                {
                    Object.DestroyImmediate(controller.gameObject);
                }
            }
        }

        private static DialoguePanelView Panel(Transform parent, string name, int size, FontStyle style)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            panel.transform.SetParent(parent, false);
            var speaker = Label(panel.transform, "AnySpeaker", "NANDA", size, style);
            var body = Label(panel.transform, "AnyBody", "Estamos juntas. Uma fala completa, com acentos e mais palavras para testar a quebra de linha.", size, style);
            return DialoguePanelView.Bind((RectTransform)panel.transform, speaker, body);
        }

        private static Text Label(Transform parent, string name, string content, int size, FontStyle style)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = HudTheme.DefaultFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.text = content;
            return text;
        }
    }
}
