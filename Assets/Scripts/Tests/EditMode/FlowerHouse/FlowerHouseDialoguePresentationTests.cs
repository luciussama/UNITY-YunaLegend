using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.City.Core;
using YunaLegend.Dialogue.Core;
using YunaLegend.FlowerHouse.Runtime;
using YunaLegend.Presentation;

namespace YunaLegend.FlowerHouse.Tests
{
    public sealed class FlowerHouseDialoguePresentationTests
    {
        [TestCase(false, 2940f, 1912f, 2f)]
        [TestCase(true, 1080f, 2400f, 2.7692308f)]
        [TestCase(true, 2400f, 1080f, 2.7692308f)]
        public void EveryNarrativePanelUsesCentralLayoutPreservingVoicesAndChapter(bool mobile, float w, float h, float density)
        {
            var root = new GameObject("FlowerHouseFixture");
            var controllerGo = new GameObject("FlowerHousePresentation", typeof(DialoguePresentationController));
            try
            {
                var hud = new FlowerHouseHudController(root.transform);
                hud.ShowOpeningLine(new CityDialogueLine(DialogueVoice.Narrator,
                    "O caminho guardava flores, e cada flor guardava uma história.", "UM CAMINHO DE FLORES"));
                hud.ShowFairyCallBubble();
                hud.ShowGirlCommentBubble("As flores escutam a gente!");
                DialoguePanelView[] views = root.GetComponentsInChildren<DialoguePanelView>(true);
                Assert.That(views.Length, Is.EqualTo(3));
                foreach (DialoguePanelView view in views)
                {
                    foreach (LayoutGroup layout in view.GetComponentsInChildren<LayoutGroup>(true))
                    {
                        Assert.IsFalse(layout.enabled);
                    }
                    foreach (ContentSizeFitter fitter in view.GetComponentsInChildren<ContentSizeFitter>(true))
                    {
                        Assert.IsFalse(fitter.enabled);
                    }
                }
                Canvas.ForceUpdateCanvases();
                var controller = controllerGo.GetComponent<DialoguePresentationController>();
                controller.SetViewportOverride(mobile, w, h, density);
                controller.ApplyNow();
                bool chapter = false;
                foreach (DialoguePanelView view in views)
                {
                    Canvas canvas = view.GetComponentInParent<Canvas>();
                    float projection = w / ((RectTransform)canvas.transform).rect.width;
                    Assert.That(view.Body.fontSize * view.Body.rectTransform.localScale.x * projection / density,
                        Is.GreaterThanOrEqualTo(14f - 0.001f));
                    Assert.That(view.Speaker.text, Is.Not.EqualTo("Narrador"));
                    chapter |= view.Speaker.text == "UM CAMINHO DE FLORES";
                }
                Assert.IsTrue(chapter);
                hud.ShowOpeningLine(new CityDialogueLine(DialogueVoice.Narrator, "Uma narração sem cabeçalho."));
                controller.ApplyNow();
                var opening = root.transform.Find("FlowerHouseHudCanvas/OpeningDialogueBox").GetComponent<DialoguePanelView>();
                Assert.IsFalse(opening.Speaker.gameObject.activeSelf);
                Assert.IsEmpty(opening.Speaker.text);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(controllerGo);
            }
        }
    }
}
