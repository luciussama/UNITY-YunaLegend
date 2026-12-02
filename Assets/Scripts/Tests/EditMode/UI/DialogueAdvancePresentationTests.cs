using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.Tests.UI
{
    public sealed class DialogueAdvancePresentationTests
    {
        [TestCase("DialogueBox", false)]
        [TestCase("PoeticCard", false)]
        [TestCase("PoeticOverlay", false)]
        [TestCase("PoeticNarration", false)]
        [TestCase("IntroPoeticNarrationCard", false)]
        [TestCase("EndingDialogueCard", false)]
        [TestCase("DialogueBox", true)]
        [TestCase("PoeticCard", true)]
        [TestCase("PoeticOverlay", true)]
        [TestCase("PoeticNarration", true)]
        [TestCase("IntroPoeticNarrationCard", true)]
        [TestCase("EndingDialogueCard", true)]
        public void Dialogue_OnlyUsesCornerIconAndFitsContent(string panelName, bool mobile)
        {
            var owner = new GameObject("DialogueRegressionCanvas", typeof(RectTransform), typeof(Canvas));
            var presenterObject = new GameObject("DialogueRegressionPresenter", typeof(MobileDialoguePresenter));
            try
            {
                owner.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                Canvas.ForceUpdateCanvases();
                var panel = new GameObject(panelName, typeof(RectTransform), typeof(Image), typeof(Button));
                panel.transform.SetParent(owner.transform, false);
                var rect = (RectTransform)panel.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .8f);
                rect.sizeDelta = new Vector2(420f, 200f);
                Text speaker = Label(panel.transform, "Speaker", "Nanda");
                Text body = Label(panel.transform, "Body", "Estamos juntas. Vamos seguir.");
                body.rectTransform.anchoredPosition = new Vector2(0f, -30f);
                Text hint = Label(panel.transform, "DialogueFooter", "Clique/toque ou Enter para avançar");
                var presenter = presenterObject.GetComponent<MobileDialoguePresenter>();
                presenter.SetMobileViewportOverride(mobile, 390f, 844f);
                presenter.ApplyNow();
                Canvas.ForceUpdateCanvases();
                Vector2 fitted = rect.sizeDelta;
                presenter.ApplyNow();
                Canvas.ForceUpdateCanvases();

                Assert.That(hint.gameObject.activeInHierarchy, Is.False);
                Assert.That(body.text, Is.EqualTo("Estamos juntas. Vamos seguir."));
                Assert.That(speaker.gameObject.activeInHierarchy, Is.True);
                Assert.That(rect.sizeDelta, Is.EqualTo(fitted));
                Transform cue = panel.transform.Find("TapCueIcon");
                Assert.That(cue, Is.Not.Null);
                Assert.That(cue.GetComponent<Image>().raycastTarget, Is.False);
                Assert.That(body.preferredHeight, Is.LessThanOrEqualTo(body.rectTransform.rect.height + 1f));
                int advances = 0;
                panel.GetComponent<Button>().onClick.AddListener(() => advances++);
                panel.GetComponent<Button>().onClick.Invoke();
                Assert.That(advances, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(presenterObject);
                Object.DestroyImmediate(owner);
            }
        }

        private static Text Label(Transform parent, string name, string content)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = HudTheme.DefaultFont;
            text.fontSize = 18;
            text.text = content;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, 1f);
            text.rectTransform.pivot = new Vector2(.5f, 1f);
            text.rectTransform.sizeDelta = new Vector2(380f, 30f);
            return text;
        }
    }
}
