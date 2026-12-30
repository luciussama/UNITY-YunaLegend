using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.Tests
{
    public sealed class TheatreDanceHudFeedbackTests : InputTestFixture
    {
        private static TheatreDanceRun CreateRun()
        {
            var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
            return new TheatreDanceRun(chart, false);
        }

        [Test]
        public void LastRealInputSelectsPresentationAndChordLightsBothLanes()
        {
            var feedback = new TheatreDanceInputFeedback(true);
            Assert.That(feedback.UsesTouch, Is.True);
            feedback.Receive(TheatreDanceDirection.Left | TheatreDanceDirection.Right, false, 10.0);
            Assert.That(feedback.UsesTouch, Is.False);
            Assert.That(feedback.Intensity(TheatreDanceDirection.Left, 10.0), Is.EqualTo(1f));
            Assert.That(feedback.Intensity(TheatreDanceDirection.Right, 10.0), Is.EqualTo(1f));
            Assert.That(feedback.Intensity(TheatreDanceDirection.Up, 10.0), Is.Zero);
            Assert.That(feedback.Intensity(TheatreDanceDirection.Left, 10.1), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(feedback.Intensity(TheatreDanceDirection.Left, 10.21), Is.Zero);
            feedback.Receive(TheatreDanceDirection.Up, true, 11.0);
            Assert.That(feedback.UsesTouch, Is.True);
            feedback.Receive(TheatreDanceDirection.None, false, 12.0);
            Assert.That(feedback.UsesTouch, Is.True);
        }

        [TestCase(Key.A, TheatreDanceDirection.Left, "A", "Esquerda")]
        [TestCase(Key.S, TheatreDanceDirection.Down, "S", "Baixo")]
        [TestCase(Key.W, TheatreDanceDirection.Up, "W", "Cima")]
        [TestCase(Key.D, TheatreDanceDirection.Right, "D", "Direita")]
        public void ControllerKeyboardPathAcknowledgesEvenAnOutOfWindowPress(Key key, TheatreDanceDirection direction, string label, string name)
        {
            var root = new GameObject("InputHudFixture");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                var controller = root.AddComponent<TheatreDanceController>();
                controller.Bind(run, null, null, hud);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                double uiTime = Time.unscaledTimeAsDouble;
                controller.ProcessKeyboard(keyboard, 0.0, uiTime);
                Assert.That(run.Hits, Is.Zero);
                Assert.That(run.Mistakes, Is.Zero);
                Assert.That(hud.Feedback.UsesTouch, Is.False);
                Assert.That(hud.Feedback.Intensity(direction, uiTime), Is.EqualTo(1f));
                Assert.That(hud.FixedCue(direction).ShowArrow, Is.True);
                var keyLabel = hud.FixedCue(direction).transform.parent.Find("KeyName").GetComponent<Text>();
                Assert.That(keyLabel.gameObject.activeSelf, Is.True);
                Assert.That(keyLabel.text, Is.EqualTo(label));
                Assert.That(TheatreDanceInputFeedback.DirectionName(direction), Is.EqualTo(name));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [TestCase(Key.A, Key.D, 9)]
        [TestCase(Key.W, Key.S, 6)]
        public void ControllerKeyboardChordBothAcknowledgesAndJudges(Key first, Key second, int mask)
        {
            var root = new GameObject("ChordHudFixture");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                var controller = root.AddComponent<TheatreDanceController>();
                controller.Bind(run, null, null, hud);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(first, second));
                InputSystem.Update();
                int note = Array.FindIndex(run.Chart.notes, n => (int)n.directions == mask);
                double uiTime = Time.unscaledTimeAsDouble;
                controller.ProcessKeyboard(keyboard, run.NoteTime(note), uiTime);
                Assert.That(run.Resolved(note), Is.True);
                Assert.That(run.Hits, Is.EqualTo(1));
                for (int bit = 1; bit <= 8; bit <<= 1)
                {
                    if ((mask & bit) != 0)
                    {
                        Assert.That(hud.Feedback.Intensity((TheatreDanceDirection)bit, uiTime), Is.EqualTo(1f));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [Test]
        public void TouchThenKeyboardOnlyChangesFixedKeyLabelAndNeverApproachingArrows()
        {
            var root = new GameObject("TouchHudFixture");
            var events = new GameObject("Events", typeof(EventSystem));
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                hud.Present(0.0);
                var target = hud.FixedCue(TheatreDanceDirection.Up).GetComponentInParent<TheatreDanceTapTarget>();
                target.OnPointerDown(new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = 10 });
                Assert.That(hud.Feedback.UsesTouch, Is.True);
                foreach (var cue in root.GetComponentsInChildren<TheatreDanceArrow>(true))
                {
                    Assert.That(cue.ShowArrow, Is.True);
                    Assert.That(cue.transform.Find("KeyName"), Is.Null, "Falling and fixed arrow graphics never contain a replacement letter.");
                }
                Assert.That(hud.FixedCue(TheatreDanceDirection.Up).transform.parent.Find("KeyName").gameObject.activeSelf, Is.False);
                hud.ReceiveInput(TheatreDanceDirection.Down, false, Time.unscaledTimeAsDouble);
                Assert.That(hud.FixedCue(TheatreDanceDirection.Up).transform.parent.Find("KeyName").gameObject.activeSelf, Is.True);
                foreach (var cue in root.GetComponentsInChildren<TheatreDanceArrow>(true))
                {
                    Assert.That(cue.ShowArrow, Is.True);
                    Assert.That(cue.transform.Find("KeyName"), Is.Null);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(events);
            }
        }

        [Test]
        public void KeyboardPilotRequiresRealInputSystemUpdateThenUsesControllerAndLed()
        {
            var root = new GameObject("KeyboardQaRoute");
            TheatreDanceQaInputBridge bridge = null;
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                var controller = root.AddComponent<TheatreDanceController>();
                controller.Bind(run, null, null, hud);
                bridge = new TheatreDanceQaInputBridge(hud, false);
                int note = Array.FindIndex(run.Chart.notes, n => (int)n.directions == 9);
                double time = run.NoteTime(note);
                bridge.Queue(TheatreDanceDirection.Left | TheatreDanceDirection.Right);
                controller.ProcessKeyboard(bridge.Keyboard, time, Time.unscaledTimeAsDouble);
                Assert.That(run.Hits, Is.Zero, "Pilot must not bypass the input system.");
                InputSystem.Update();
                controller.ProcessKeyboard(bridge.Keyboard, time, Time.unscaledTimeAsDouble);
                Assert.That(run.Hits, Is.EqualTo(1));
                Assert.That(hud.Feedback.UsesTouch, Is.False);
                Assert.That(hud.FixedCue(TheatreDanceDirection.Left).ShowArrow, Is.True);
                bridge.Queue(TheatreDanceDirection.None);
                InputSystem.Update();
                Assert.That(bridge.Keyboard.aKey.isPressed, Is.False);
                Assert.That(bridge.Keyboard.dKey.isPressed, Is.False);
            }
            finally
            {
                bridge?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TouchPilotUsesIndependentUiPointersAndShowsTouchFeedback()
        {
            var root = new GameObject("TouchQaRoute");
            var events = new GameObject("TouchQaEvents", typeof(EventSystem));
            TheatreDanceQaInputBridge bridge = null;
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                int note = Array.FindIndex(run.Chart.notes, n => (int)n.directions == 6);
                double time = run.NoteTime(note);
                int pointers = 0;
                hud.Pressed += direction =>
                {
                    pointers++;
                    run.Press(direction, time);
                };
                bridge = new TheatreDanceQaInputBridge(hud, true);
                bridge.Queue(TheatreDanceDirection.Down | TheatreDanceDirection.Up);
                Assert.That(pointers, Is.EqualTo(2));
                Assert.That(run.Hits, Is.EqualTo(1));
                Assert.That(hud.Feedback.UsesTouch, Is.True);
                Assert.That(hud.FixedCue(TheatreDanceDirection.Up).Illumination, Is.GreaterThan(0.95f));
                bridge.Queue(TheatreDanceDirection.None);
                Assert.That(pointers, Is.EqualTo(2));
            }
            finally
            {
                bridge?.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(events);
            }
        }

        [TestCase(1280, 720, false)]
        [TestCase(390, 844, true)]
        [TestCase(844, 390, true)]
        public void IsolatedEditorProofIdleAndLit(int width, int height, bool touch)
        {
            var root = new GameObject("HudVisualProof");
            var cameraObject = new GameObject("HudProofCamera", typeof(Camera));
            var render = new RenderTexture(width, height, 24);
            Texture2D texture = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                var run = CreateRun();
                var hud = root.AddComponent<TheatreDanceHud>();
                hud.Build(run);
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.targetTexture = render;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.07f, 0.04f, 0.10f);
                camera.orthographic = true;
                camera.orthographicSize = height * 0.5f;
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
                string folder = "Evidence/teatro-danca-refino/hud-delta";
                Directory.CreateDirectory(folder);
                foreach (bool lit in new[] { false, true })
                {
                    double time = Time.unscaledTimeAsDouble;
                    // A fresh state is used for the idle proof; no input pulse is fabricated.
                    if (lit)
                    {
                        hud.ReceiveInput(TheatreDanceDirection.Left | TheatreDanceDirection.Right, touch, time);
                    }
                    else
                    {
                        hud.Feedback.Receive(TheatreDanceDirection.Up, touch, time - 1.0);
                    }
                    hud.Present(0.0, new Rect(0, 0, width, height), 1f);
                    foreach (var cue in root.GetComponentsInChildren<TheatreDanceArrow>(true))
                    {
                        cue.SetAllDirty();
                    }
                    Canvas.ForceUpdateCanvases();
                    if (touch)
                    {
                        Mesh mesh = hud.FixedCue(TheatreDanceDirection.Left).canvasRenderer.GetMesh();
                        Assert.That(mesh, Is.Not.Null);
                        Assert.That(mesh.vertexCount, Is.GreaterThan(0));

                    }
                    camera.Render();
                    RenderTexture.active = render;
                    texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    texture.Apply();
                    File.WriteAllBytes($"{folder}/{width}x{height}-{(touch ? "touch" : "keyboard")}-{(lit ? "lit" : "idle")}.png", texture.EncodeToPNG());
                    Assert.That(hud.FixedCue(TheatreDanceDirection.Left).ShowArrow, Is.True);
                    Assert.That(hud.FixedCue(TheatreDanceDirection.Left).transform.parent.Find("KeyName").gameObject.activeSelf, Is.EqualTo(!touch));
                    UnityEngine.Object.DestroyImmediate(texture);
                    texture = null;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                if (texture != null)
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(cameraObject);
                render.Release();
                UnityEngine.Object.DestroyImmediate(render);
            }
        }
    }
}
