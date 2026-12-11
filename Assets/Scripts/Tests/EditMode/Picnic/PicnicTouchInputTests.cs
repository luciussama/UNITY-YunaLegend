using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using YunaLegend.Picnic.Core;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Presentation;

namespace YunaLegend.Picnic.Tests
{
    public sealed class PicnicTouchInputTests
    {
        [Test]
        public void DirectionAndJumpBelongToIndependentFingers()
        {
            var input = new PicnicTouchInput();
            input.PressDirection(10, 1f);
            input.PressJump(20);
            Assert.That(input.Axis, Is.EqualTo(1f));
            Assert.That(input.ReadJump(), Is.True);
            Assert.That(input.ReadJump(), Is.True, "Holding supports the existing variable jump height");
            input.Release(20);
            Assert.That(input.Axis, Is.EqualTo(1f));
            Assert.That(input.ReadJump(), Is.False);
            input.PressJump(21);
            input.Release(10);
            Assert.That(input.Axis, Is.Zero);
            Assert.That(input.ReadJump(), Is.True);
        }

        [Test]
        public void QuickTapBetweenFramesIsNotLost()
        {
            var input = new PicnicTouchInput();
            input.PressJump(5);
            input.Release(5);
            Assert.That(input.ReadJump(), Is.True);
            Assert.That(input.ReadJump(), Is.False);
        }

        [Test]
        public void ReleasingOneOfTwoDirectionFingersKeepsTheOther()
        {
            var input = new PicnicTouchInput();
            input.PressDirection(1, 1f);
            input.PressDirection(2, 1f);
            input.Release(1);
            input.Release(99);
            Assert.That(input.Axis, Is.EqualTo(1f));
            input.PressJump(3);
            input.Clear();
            Assert.That(input.Axis, Is.Zero);
            Assert.That(input.ReadJump(), Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void TwoFingersMoveAndJumpInActualSimulation(int hz)
        {
            var input = new PicnicTouchInput();
            var sim = new PicnicSimulation();
            sim.SkipStory();
            sim.Step(1f / hz, new PicnicInput(0f, false));
            float start = sim.PlayerX;
            input.PressDirection(1, 1f);
            input.PressJump(2);
            for (int i = 0; i < hz / 5; i++)
            {
                sim.Step(1f / hz, new PicnicInput(input.Axis, input.ReadJump()));
            }
            Assert.That(sim.Jumps, Is.EqualTo(1));
            Assert.That(sim.PlayerX, Is.GreaterThan(start));
            Assert.That(sim.OnGround, Is.False);
        }

        [Test]
        public void HudPointerEventsStartJumpBeforeReleaseAndKeepDirectionDuringThumbDrift()
        {
            var root = new GameObject("TouchHudTest");
            var hud = root.AddComponent<PicnicNarrativeAndHudController>();
            GameObject events = null;
            try
            {
                hud.Build();
                events = Object.FindFirstObjectByType<EventSystem>().gameObject;
                var sim = new PicnicSimulation();
                sim.SkipStory();
                hud.Apply(sim, false);
                var module = events.GetComponent<InputSystemUIInputModule>();
                Assert.That(module.pointerBehavior, Is.EqualTo(UIPointerBehavior.AllPointersAsIs));
                var right = root.GetComponentInChildren<MobileDirectionalPad>();
                var padRect = right.GetComponent<RectTransform>();
                Vector2 rightPosition = RectTransformUtility.WorldToScreenPoint(null,
                    padRect.TransformPoint(new Vector3(padRect.rect.width * 0.4f, 0f, 0f)));
                var jump = root.transform.Find("PicnicHudCanvas/SafeArea/Jump").GetComponent<PicnicTouchButton>();
                var first = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 11, position = rightPosition };
                var second = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 22 };
                right.OnPointerDown(first);
                jump.OnPointerDown(second);
                Assert.That(hud.TouchAxis, Is.EqualTo(1f));
                Assert.That(hud.ConsumeTouchJump(), Is.True, "Pulo must fire on press, before finger lift");
                jump.OnPointerUp(second);
                Assert.That(hud.ConsumeTouchJump(), Is.False);
                Assert.That(hud.TouchAxis, Is.EqualTo(1f));
                right.OnPointerUp(second);
                Assert.That(hud.TouchAxis, Is.EqualTo(1f), "Another finger cannot release movement");
                right.gameObject.SetActive(false);
                Assert.That(hud.TouchAxis, Is.Zero, "Disabling a held button must release its fingers");
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (events != null) Object.DestroyImmediate(events);
            }
        }

        [Test]
        public void TouchTargetsAreLargeAndSeparate()
        {
            var root = new GameObject("TouchBoundsTest");
            GameObject events = null;
            try
            {
                var hud = root.AddComponent<PicnicNarrativeAndHudController>();
                hud.Build();
                events = Object.FindFirstObjectByType<EventSystem>().gameObject;
                Canvas.ForceUpdateCanvases();
                var safe = root.transform.Find("PicnicHudCanvas/SafeArea");
                var canvas = root.transform.Find("PicnicHudCanvas").GetComponent<RectTransform>();
                float density = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f);
                float scale = canvas.rect.width / Screen.width * density;
                var pad = root.GetComponentInChildren<MobileDirectionalPad>(true).GetComponent<RectTransform>();
                var jump = safe.Find("Jump").GetComponent<RectTransform>();
                MobileControlLayout.Attach(pad, false);
                MobileControlLayout.Attach(jump, true);
                Canvas.ForceUpdateCanvases();
                Vector3[] padCorners = new Vector3[4];
                Vector3[] jumpCorners = new Vector3[4];
                pad.GetWorldCorners(padCorners);
                jump.GetWorldCorners(jumpCorners);
                float middle = ((RectTransform)safe).TransformPoint(((RectTransform)safe).rect.center).x;
                Assert.That(padCorners[3].x, Is.LessThanOrEqualTo(middle + 0.1f));
                Assert.That(jumpCorners[0].x, Is.GreaterThanOrEqualTo(middle - 0.1f));
                Assert.That(pad.rect.width, Is.EqualTo(pad.rect.height).Within(0.1f));
                Assert.That(jump.rect.width, Is.EqualTo(jump.rect.height).Within(0.1f));
                Assert.That(pad.rect.width / scale, Is.GreaterThanOrEqualTo(100f));
                Assert.That(jump.rect.width / scale, Is.GreaterThanOrEqualTo(100f));
                Assert.That(jump.GetComponent<PicnicTouchButton>().targetGraphic.raycastTarget, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
                if (events != null) Object.DestroyImmediate(events);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DirectionalPadReleasesOwnerOnFocusLossOrCancel(bool cancel)
        {
            var canvasRoot = new GameObject("PadResetTest", typeof(Canvas));
            var eventRoot = new GameObject("PadResetEvents", typeof(EventSystem));
            try
            {
                canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                Vector2 observed = Vector2.zero;
                var pad = MobileDirectionalPad.Create(canvasRoot.transform, value => observed = value);
                Canvas.ForceUpdateCanvases();
                var rect = pad.GetComponent<RectTransform>();
                Vector2 pressedPosition = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(new Vector3(rect.rect.width * 0.4f, 0f, 0f)));
                var first = new PointerEventData(eventRoot.GetComponent<EventSystem>())
                {
                    pointerId = 11,
                    position = pressedPosition
                };
                pad.OnPointerDown(first);
                Assert.That(observed.x, Is.EqualTo(1f));
                if (cancel)
                {
                    pad.OnCancel(new BaseEventData(eventRoot.GetComponent<EventSystem>()));
                }
                else
                {
                    pad.SendMessage("OnApplicationFocus", false);
                }
                Assert.That(pad.Direction, Is.EqualTo(Vector2.zero));
                Assert.That(observed, Is.EqualTo(Vector2.zero), "The consumer must receive release too");
                var second = new PointerEventData(eventRoot.GetComponent<EventSystem>())
                {
                    pointerId = 22,
                    position = pressedPosition
                };
                pad.OnPointerDown(second);
                Assert.That(observed.x, Is.EqualTo(1f), "A new finger must acquire the released pad");
                pad.OnPointerUp(first);
                Assert.That(observed.x, Is.EqualTo(1f), "An old finger must not cancel the new owner");
                pad.OnPointerUp(second);
                Assert.That(observed, Is.EqualTo(Vector2.zero));
            }
            finally
            {
                Object.DestroyImmediate(canvasRoot);
                Object.DestroyImmediate(eventRoot);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeldActionKeepsOtherFingerAndClearsOnFocusLossOrDisable(bool disable)
        {
            var root = new GameObject("HeldActionResetTest", typeof(RectTransform), typeof(MobileHoldButton));
            var eventRoot = new GameObject("HeldActionEvents", typeof(EventSystem));
            try
            {
                var button = root.GetComponent<MobileHoldButton>();
                bool held = false;
                int pressTransitions = 0;
                int releaseTransitions = 0;
                button.HeldChanged = value =>
                {
                    held = value;
                    if (value) pressTransitions++;
                    else releaseTransitions++;
                };
                var first = new PointerEventData(eventRoot.GetComponent<EventSystem>()) { pointerId = 11 };
                var second = new PointerEventData(eventRoot.GetComponent<EventSystem>()) { pointerId = 22 };
                button.OnPointerDown(first);
                button.OnPointerDown(second);
                Assert.That(held, Is.True);
                Assert.That(pressTransitions, Is.EqualTo(1));
                button.OnPointerUp(first);
                Assert.That(held, Is.True, "One remaining finger keeps the action held");
                Assert.That(releaseTransitions, Is.Zero);
                if (disable) root.SetActive(false);
                else button.SendMessage("OnApplicationFocus", false);
                Assert.That(held, Is.False);
                Assert.That(releaseTransitions, Is.EqualTo(1));
                if (disable) root.SetActive(true);
                button.OnPointerDown(first);
                Assert.That(held, Is.True, "Reset must allow a fresh press");
                button.OnPointerUp(second);
                Assert.That(held, Is.True, "A stale finger release cannot stop the fresh press");
                button.OnPointerUp(first);
                Assert.That(held, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(eventRoot);
            }
        }

    }
}
