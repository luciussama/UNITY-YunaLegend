using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YunaLegend.Dialogue.Core;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Presentation
{
    /// <summary>Only narrative hardware reader. Stage adapters consume semantic commands; UI callbacks only enqueue them.</summary>
    [DefaultExecutionOrder(-32000)]
    public sealed class NarrativeCommandInput : MonoBehaviour
    {
        private static NarrativePulseGate gate = new NarrativePulseGate();
        private static NarrativeHeldInputGate heldGate = new NarrativeHeldInputGate();
        private static NarrativePointerGesture gesture = new NarrativePointerGesture();
        private static NarrativeCommandQaPilot auditPilot = new NarrativeCommandQaPilot();
        private static readonly Dictionary<string, int> pending = new Dictionary<string, int>();
        private static readonly HashSet<Transform> advanceSurfaces = new HashSet<Transform>();
        private static readonly List<RaycastResult> hits = new List<RaycastResult>();
        private static int sampledFrame = int.MinValue;
        private static int touchFrame = int.MinValue;
        private static bool advancePulse;
        private static bool retryPulse;
        private static bool submitPulse;
        private static int pointerReleasedFrame = int.MinValue;
        private static bool pointerWasTap;
        private static bool pointerPulse;
        private static string pulseSource;
        public static bool ConsumedThisFrame => gate.WasConsumed(Time.frameCount);
        public static bool GameplayInputBlocked
        {
            get
            {
                Capture();
                return ConsumedThisFrame || heldGate.BlocksGameplay(PhysicalContinuationHeld());
            }
        }

        private static bool PhysicalContinuationHeld()
        {
            Keyboard keyboard = Keyboard.current;
            return (keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed
                    || keyboard.numpadEnterKey.isPressed || keyboard.rKey.isPressed))
                || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed)
                || (Mouse.current != null && Mouse.current.leftButton.isPressed)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            gate = new NarrativePulseGate();
            heldGate = new NarrativeHeldInputGate();
            gesture = new NarrativePointerGesture();
            pending.Clear();
            auditPilot = new NarrativeCommandQaPilot();
            advanceSurfaces.Clear();
            sampledFrame = int.MinValue;
            touchFrame = int.MinValue;
            pointerReleasedFrame = int.MinValue;
            pointerWasTap = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindFirstObjectByType<NarrativeCommandInput>() != null)
            {
                return;
            }
            var owner = new GameObject("NarrativeCommandInput");
            owner.AddComponent<NarrativeCommandInput>();
            DontDestroyOnLoad(owner);
        }

        private void Update()
        {
            // Poll independently of phase/pause so a release is never missed during a transition.
            Capture();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            pending.Clear();
            pointerReleasedFrame = int.MinValue;
            auditPilot = new NarrativeCommandQaPilot();
            advanceSurfaces.RemoveWhere(surface => surface == null);
            gesture = new NarrativePointerGesture();
        }

        public static void RegisterAdvanceSurface(Transform surface)
        {
            if (surface != null)
            {
                advanceSurfaces.Add(surface);
            }
        }

        public static bool Advance(string context, bool qaRequested = false)
        {
            return Consume("Advance", context, qaRequested, true, false);
        }

        public static bool Confirm(string context, bool qaRequested = false)
        {
            return Consume("Confirm", context, qaRequested, true, false);
        }

        public static bool Retry(string context, bool qaRequested = false)
        {
            return Consume("Retry", context, qaRequested, true, true);
        }

        public static void RequestRetry(string context)
        {
            Queue("Retry", context);
        }

        public static bool Skip(string context)
        {
            return Consume("Skip", context, false, false, false);
        }

        public static void RequestAdvance(string context)
        {
            Queue("Advance", context);
        }

        public static void RequestConfirm(string context)
        {
            Queue("Confirm", context);
        }

        public static void RequestSkip(string context)
        {
            Queue("Skip", context);
        }

        private static string Key(string kind, string context)
        {
            return kind + ":" + (context ?? string.Empty);
        }

        private static void Queue(string kind, string context)
        {
            if (Time.timeScale <= 0f && (kind == "Advance" || kind == "Skip"))
            {
                return;
            }
            Capture();
            bool recentRelease = pointerReleasedFrame == Time.frameCount || pointerReleasedFrame == Time.frameCount - 1;
            if (!NarrativePulseGate.IsUiGestureAllowed(recentRelease, pointerWasTap, submitPulse || retryPulse))
            {
                return;
            }
            if (!ConsumedThisFrame)
            {
                pending[Key(kind, context)] = Time.frameCount;
            }
        }

        private static bool Consume(string kind, string context, bool qaRequested, bool hardware, bool retry)
        {
            Capture();
            string key = Key(kind, context);
            if (Time.timeScale <= 0f && (kind == "Advance" || kind == "Skip"))
            {
                pending.Remove(key);
                return false;
            }
            bool ui = pending.TryGetValue(key, out int queuedAt)
                && (queuedAt == Time.frameCount || queuedAt == Time.frameCount - 1);
            pending.Remove(key);
            bool audit = WebQaRuntime.Current.NarrativeInputAudit;
            if (audit)
            {
                string probe = auditPilot.Observe(kind, context, Time.unscaledTimeAsDouble, Application.isMobilePlatform);
                if (probe != null)
                {
                    WebQaRuntime.LogEvent("narrative_probe", $"kind={kind} context={context} input={probe}");
                }
            }
            bool qa = qaRequested && WebQaRuntime.Current.AutoPlay && !audit;
            bool raw = hardware && (advancePulse || (retry && retryPulse));
            if (!gate.TryConsume(Time.frameCount, Time.unscaledTimeAsDouble, ui || raw || qa))
            {
                return false;
            }
            heldGate.Consumed(PhysicalContinuationHeld());
            string source = qa ? "Qa" : raw ? pulseSource : "Ui";
            if (audit && !qa)
            {
                auditPilot.Accepted(kind, context, Time.unscaledTimeAsDouble);
            }
            WebQaRuntime.LogEvent("narrative_command", $"kind={kind} context={context} source={source} frame={Time.frameCount}");
            return true;
        }

        private static void Capture()
        {
            if (sampledFrame == Time.frameCount)
            {
                return;
            }
            sampledFrame = Time.frameCount;
            advancePulse = false;
            retryPulse = false;
            submitPulse = false;
            pointerPulse = false;
            pulseSource = "Keyboard";
            Keyboard keyboard = Keyboard.current;
            bool focusBlocked = IsFocusedControl();
            if (keyboard != null)
            {
                submitPulse = keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                advancePulse = !focusBlocked && submitPulse;
                retryPulse = keyboard.rKey.wasPressedThisFrame;
            }
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)
            {
                submitPulse = true;
                if (!focusBlocked)
                {
                    advancePulse = true;
                    pulseSource = "Gamepad";
                }
            }
            Touchscreen touch = Touchscreen.current;
            if (touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame))
            {
                touchFrame = Time.frameCount;
                Vector2 position = touch.primaryTouch.position.ReadValue();
                SamplePointer(touch.primaryTouch.press.wasPressedThisFrame,
                    touch.primaryTouch.press.wasReleasedThisFrame, touch.primaryTouch.press.isPressed, position,
                    touch.primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled);
                if (pointerPulse)
                {
                    pulseSource = "Touch";
                }
            }
            else
            {
                Mouse mouse = Mouse.current;
                if (mouse != null && (touchFrame == int.MinValue || Time.frameCount - touchFrame > 2))
                {
                    SamplePointer(mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame,
                        mouse.leftButton.isPressed, mouse.position.ReadValue());
                    if (pointerPulse)
                    {
                        pulseSource = "Pointer";
                    }
                }
            }
            advancePulse |= pointerPulse;
            heldGate.BlocksGameplay(PhysicalContinuationHeld());
        }

        private static void SamplePointer(bool down, bool up, bool held, Vector2 position, bool canceled = false)
        {
            float unit = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
            Vector2 normalized = position / unit;
            if (down)
            {
                gesture.Begin(normalized.x, normalized.y, IsBlockedAt(position));
            }
            if (held)
            {
                gesture.Move(normalized.x, normalized.y);
            }
            if (canceled)
            {
                gesture.Cancel();
            }
            if (up || canceled)
            {
                pointerPulse = gesture.End(normalized.x, normalized.y) && !IsBlockedAt(position);
                pointerReleasedFrame = Time.frameCount;
                pointerWasTap = gesture.LastReleaseWasTap;
            }
        }

        private static bool IsFocusedControl()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            return selected != null && selected.activeInHierarchy && !IsAdvanceSurface(selected.transform)
                && selected.GetComponentInParent<Selectable>() != null;
        }

        private static bool IsAdvanceSurface(Transform target)
        {
            if (target.GetComponentInParent<DialoguePanelView>() != null)
            {
                return true;
            }
            for (Transform current = target; current != null; current = current.parent)
            {
                if (advanceSurfaces.Contains(current))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsBlockedAt(Vector2 position)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }
            hits.Clear();
            var pointer = new PointerEventData(events) { position = position };
            events.RaycastAll(pointer, hits);
            foreach (RaycastResult hit in hits)
            {
                if (hit.gameObject == null)
                {
                    continue;
                }
                if (IsAdvanceSurface(hit.gameObject.transform))
                {
                    return false;
                }
                for (Transform current = hit.gameObject.transform; current != null; current = current.parent)
                {
                    foreach (MonoBehaviour component in current.GetComponents<MonoBehaviour>())
                    {
                        if (component is Selectable || component is IDragHandler || component is IPointerDownHandler)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }
    }
}
