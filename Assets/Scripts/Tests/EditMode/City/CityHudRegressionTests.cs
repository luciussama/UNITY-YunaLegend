using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.City.Core;
using YunaLegend.City.Runtime;
using YunaLegend.Presentation;

namespace YunaLegend.City.Tests
{
    public sealed class CityHudRegressionTests
    {
        [Test]
        public void NarrowResponsiveSyncKeepsAnalogAndActionWithoutObsoleteDirectionalButtons()
        {
            var root = new GameObject("CityHudResponsiveRegression");
            try
            {
                var hud = new CityHudController(root.transform);
                var canvas = root.GetComponentInChildren<Canvas>();
                canvas.GetComponent<CanvasScaler>().enabled = false;
                // An isolated canvas gives a narrow responsive viewport without changing Editor Screen.
                canvas.renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(390f, 844f);
                canvas.scaleFactor = 0.5f;
                Assert.That(canvas.scaleFactor, Is.LessThan(1f), "Exercise the responsive branch on any Editor resolution");
                Assert.DoesNotThrow(() => hud.Sync(new CityRun()));
                Assert.DoesNotThrow(() => hud.Sync(new CityRun()), "Repeated layout must remain safe");

                var controls = canvas.transform.Find("TouchControls");
                Assert.That(controls, Is.Not.Null);
                var analog = controls.Find("Mobile_Analog");
                Assert.That(analog, Is.Not.Null);
                Assert.That(analog.GetComponent<MobileDirectionalPad>(), Is.Not.Null);
                Assert.That(analog.GetComponent<Image>().sprite, Is.SameAs(MobileControlVisuals.AnalogSprite));
                var action = controls.Find("TouchEarmuffBtn");
                Assert.That(action, Is.Not.Null);
                Assert.That(action.GetComponent<Button>(), Is.Not.Null);
                Assert.That(action.GetComponent<Image>().sprite, Is.SameAs(MobileControlVisuals.ActionSprite));
                foreach (Transform child in controls)
                {
                    Assert.That(child.name.StartsWith("TouchDir_"), Is.False,
                        "The responsive HUD must no longer depend on removed square direction buttons");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ContextualActionButton_BecomesAbrirAtDoor_AndExecutesDoorConfirm()
        {
            var root = new GameObject("CityHudContextualAction");
            try
            {
                var hud = new CityHudController(root.transform);
                var canvas = root.GetComponentInChildren<Canvas>();
                Assert.That(canvas.transform.Find("DoorOpenPrompt"), Is.Null,
                    "The center-screen Abrir prompt must be gone");
                var action = canvas.transform.Find("TouchControls/TouchEarmuffBtn");
                Assert.That(action, Is.Not.Null);
                var label = action.Find("TouchEarmuffLabel").GetComponent<Text>();
                var button = action.GetComponent<Button>();

                var run = new CityRun();
                for (int i = 0; i < 80 && run.Phase == CityPhase.Opening; i++)
                {
                    run.Step(new CityInputFrame(0f, 0f, false, advanceDialogue: i % 2 == 0), 0.25f);
                }
                Assert.That(run.Phase, Is.EqualTo(CityPhase.Exploring));

                hud.Sync(run);
                Assert.That(hud.TouchActionOpensDoor, Is.False);
                Assert.That(label.text, Is.EqualTo("Fome de ouvido"),
                    "Without a door action the button keeps the earmuff trigger");
                button.onClick.Invoke();
                Assert.That(hud.ConsumeTouchEarmuffTrigger(), Is.True,
                    "Earmuff context queues the earmuff trigger");

                var pilot = new CityQaPilot();
                bool atDoor = false;
                for (int step = 0; step < 1200 && !atDoor; step++)
                {
                    if (run.CanOpenDoor)
                    {
                        atDoor = true;
                        break;
                    }
                    run.Step(pilot.Decide(run, 0.05f), 0.05f);
                }
                Assert.That(atDoor, Is.True, "QA pilot must reach Casa 1 door");

                hud.Sync(run);
                Assert.That(hud.TouchActionOpensDoor, Is.True);
                Assert.That(label.text, Is.EqualTo("Abrir"),
                    "At the door the bottom-right button becomes the Abrir action");
                button.onClick.Invoke();
                Assert.That(hud.ConsumeTouchEarmuffTrigger(), Is.False,
                    "Door context must not queue earmuffs");
                Assert.That(NarrativeCommandInput.Confirm("city.door"), Is.True,
                    "Door context executes the door confirm through the bottom-right button");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
