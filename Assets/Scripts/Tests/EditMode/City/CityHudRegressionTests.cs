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
    }
}
