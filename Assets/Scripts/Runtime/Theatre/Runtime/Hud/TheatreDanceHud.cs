using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreDanceHud : MonoBehaviour
    {
        private static readonly TheatreDanceDirection[] Directions = { TheatreDanceDirection.Left, TheatreDanceDirection.Down, TheatreDanceDirection.Up, TheatreDanceDirection.Right };
        private static readonly Color[] Colors = { new Color(1f, 0.85f, 0.12f), new Color(0.04f, 0.04f, 0.07f), new Color(0.22f, 0.58f, 1f), new Color(1f, 0.25f, 0.29f) };
        private readonly Dictionary<int, TheatreDanceArrow[]> arrows = new Dictionary<int, TheatreDanceArrow[]>();
        private readonly RectTransform[] targets = new RectTransform[4];
        private readonly TheatreDanceArrow[] fixedCues = new TheatreDanceArrow[4];
        private readonly Text[] directionLabels = new Text[4];
        private readonly Outline[] targetOutlines = new Outline[4];
        private readonly bool[] laneInReceptorZone = new bool[4];
        private static readonly Color TargetRest = new Color(0.20f, 0.16f, 0.25f, 0.92f);
        private TheatreDanceInputFeedback feedback;
        private float logicalPixelDensity = 1f;
        public TheatreDanceInputFeedback Feedback => feedback;
        public TheatreDanceArrow FixedCue(TheatreDanceDirection direction) => fixedCues[TheatreDanceInputFeedback.Lane(direction)];
        private Image warmth;
        private Text title;
        private Canvas canvas;
        private TheatreDanceRun run;
        public event Action<TheatreDanceDirection> Pressed;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int emscripten_get_element_css_size(string target, out double width, out double height);
#endif
        public void Build(TheatreDanceRun model)
        {
            run = model;
            feedback = new TheatreDanceInputFeedback(TouchControlVisibility.HasTouch);
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            gameObject.AddComponent<GraphicRaycaster>();
            title = Label("DanceTitle", "A Peça", Color.white);
            var bar = new GameObject("AudienceWarmth", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(transform, false);
            bar.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.15f, 0.9f);
            warmth = new GameObject("WarmthFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            warmth.transform.SetParent(bar.transform, false);
            warmth.color = new Color(1f, 0.55f, 0.38f);
            for (int lane = 0; lane < 4; lane++)
            {
                var target = new GameObject("DanceTarget_" + Directions[lane], typeof(RectTransform), typeof(Image), typeof(Button), typeof(TheatreDanceTapTarget));
                target.transform.SetParent(transform, false);
                var button = target.GetComponent<Button>();
                HudTheme.Button(button);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                target.GetComponent<Image>().color = new Color(0.20f, 0.16f, 0.25f, 0.92f);
                var input = target.GetComponent<TheatreDanceTapTarget>();
                input.Direction = Directions[lane];
                input.InputPressed = (direction, touch) =>
                {
                    if (Time.timeScale <= 0)
                    {
                        return;
                    }
                    ReceiveInput(direction, touch, Time.unscaledTimeAsDouble);
                    Pressed?.Invoke(direction);
                };
                targets[lane] = (RectTransform)target.transform;
                targetOutlines[lane] = target.AddComponent<Outline>();
                targetOutlines[lane].effectColor = Color.clear;
                targetOutlines[lane].useGraphicAlpha = false;
                fixedCues[lane] = MakeArrow("FixedArrow", lane, target.transform);
                directionLabels[lane] = Label("KeyName", TheatreDanceInputFeedback.KeyName(Directions[lane]), Color.white, target.transform);
            }
            Layout(Screen.safeArea, Density());
            ApplyInputPresentation(Time.unscaledTimeAsDouble);
        }

        public void ReceiveInput(TheatreDanceDirection directions, bool touch, double uiTime)
        {
            feedback.Receive(directions, touch, uiTime);
            ApplyInputPresentation(uiTime);
        }

        public void PulseDirections(TheatreDanceDirection directions, double uiTime)
        {
            feedback.Pulse(directions, uiTime);
            ApplyInputPresentation(uiTime);
        }

        private void LateUpdate()
        {
            if (feedback != null)
            {
                ApplyInputPresentation(Time.unscaledTimeAsDouble);
            }
        }

        private void ApplyInputPresentation(double uiTime)
        {
            for (int lane = 0; lane < 4; lane++)
            {
                float pressIntensity = feedback.Intensity(Directions[lane], uiTime);
                float zoneGlow = laneInReceptorZone[lane] ? 0.38f : 0f;
                float visualIntensity = Mathf.Max(pressIntensity, zoneGlow);
                ApplyCue(fixedCues[lane], visualIntensity);
                directionLabels[lane].gameObject.SetActive(!feedback.UsesTouch);
                Color lit = Color.Lerp(Colors[lane], Color.white, 0.55f);
                targets[lane].GetComponent<Image>().color = Color.Lerp(TargetRest, lit, visualIntensity * 0.85f);
                targetOutlines[lane].effectColor = new Color(1f, 0.96f, 0.83f, visualIntensity * 0.9f);
            }
            foreach (var pair in arrows)
            {
                foreach (TheatreDanceArrow cue in pair.Value)
                {
                    if (cue != null)
                    {
                        ApplyCue(cue, 0f);
                    }
                }
            }
        }

        private void ApplyCue(TheatreDanceArrow cue, float intensity)
        {
            cue.ShowArrow = true;
            cue.Illumination = intensity;
        }

        private Text Label(string name, string content, Color color, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent != null ? parent : transform, false);
            Text text = go.GetComponent<Text>();
            text.text = content;
            text.font = HudTheme.DefaultFont;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            return text;
        }
        private TheatreDanceArrow MakeArrow(string name, int lane, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TheatreDanceArrow));
            go.transform.SetParent(parent != null ? parent : transform, false);
            var arrow = go.GetComponent<TheatreDanceArrow>();
            arrow.Direction = Directions[lane];
            arrow.color = Colors[lane];
            arrow.raycastTarget = false;
            return arrow;
        }
        private float Density()
        {
            float density = LogicalPixelDensity.Resolve(TouchControlVisibility.HasTouch, new Vector2(Screen.width, Screen.height));
#if UNITY_WEBGL && !UNITY_EDITOR
            if (emscripten_get_element_css_size("#unity-canvas", out double width, out double height) == 0 && width > 0)
            {
                density = Screen.width / (float)width;
            }
#endif
            return Mathf.Max(1f, density);
        }
        private void Layout(Rect safe, float density)
        {
            logicalPixelDensity = density;
            float side = Mathf.Min(safe.width * TheatreDanceFraming.ReceptorSideHeightFraction,
                safe.height * TheatreDanceFraming.ReceptorSideHeightFraction);
            for (int lane = 0; lane < 4; lane++)
            {
                Place(targets[lane], safe.x + safe.width * TheatreDanceFraming.LaneX(lane), safe.y + side * 0.6f,
                    side, side);
                float cueY = feedback.UsesTouch ? 0f : side * 0.10f;
                Place(fixedCues[lane].rectTransform, 0, cueY, side * 0.70f, side * 0.70f, false);
                Text direction = directionLabels[lane];
                direction.fontSize = Mathf.CeilToInt(14f * density);
                Place(direction.rectTransform, 0, -side * 0.30f, side * 0.94f, 20f * density, false);
                targetOutlines[lane].effectDistance = Vector2.one * 3f * density;
            }
            title.fontSize = Mathf.CeilToInt(22f * density);
            Place(title.rectTransform, safe.center.x, safe.yMax - 24f * density, safe.width * 0.65f, 32f * density);
            RectTransform bar = (RectTransform)warmth.transform.parent;
            Place(bar, safe.center.x, safe.yMax - 54f * density, safe.width * 0.45f, 10f * density);
            warmth.rectTransform.anchorMin = Vector2.zero;
            warmth.rectTransform.anchorMax = new Vector2(run.Warmth, 1f);
            warmth.rectTransform.offsetMin = warmth.rectTransform.offsetMax = Vector2.zero;
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height, bool screen = true)
        {
            rect.anchorMin = rect.anchorMax = screen ? Vector2.zero : new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
        public void Present(double time)
        {
            Present(time, Screen.safeArea, Density());
        }

        public void Present(double time, Rect safeArea, float pixelDensity)
        {
            Layout(safeArea, pixelDensity);
            bool dancing = run.Phase == TheatreDancePhase.Entrance || run.Phase == TheatreDancePhase.Dancing;
            for (int lane = 0; lane < 4; lane++)
            {
                targets[lane].gameObject.SetActive(dancing);
                laneInReceptorZone[lane] = false;
            }
            title.text = run.Phase == TheatreDancePhase.Complete ? "A Peça — concluída"
                : run.Phase == TheatreDancePhase.Bow ? "A Peça — reverência" : "A Peça  ·  Calor da plateia";
            float minVisibleApproach = -TheatreDanceFraming.ReceptorOverlapApproach() - 0.02f;
            for (int i = 0; i < run.Chart.notes.Length; i++)
            {
                double noteTime = run.NoteTime(i);
                float approach = TheatreDanceFraming.Approach(noteTime, time);
                bool unresolved = !run.Resolved(i);
                bool visible = dancing && unresolved && approach >= minVisibleApproach && approach <= 1f;
                bool inZone = dancing && unresolved && TheatreDanceFraming.IsArrowOverlappingReceptor(noteTime, time);
                if (inZone)
                {
                    TheatreDanceDirection remaining = run.Remaining(i);
                    for (int lane = 0; lane < 4; lane++)
                    {
                        if ((remaining & Directions[lane]) != 0)
                        {
                            laneInReceptorZone[lane] = true;
                        }
                    }
                }
                if (!arrows.TryGetValue(i, out TheatreDanceArrow[] row))
                {
                    if (!visible)
                    {
                        continue;
                    }
                    row = new TheatreDanceArrow[4];
                    for (int lane = 0; lane < 4; lane++)
                    {
                        if ((run.Chart.notes[i].directions & Directions[lane]) == 0)
                        {
                            continue;
                        }
                        row[lane] = MakeArrow("Note_" + i + "_" + lane, lane);
                    }
                    arrows.Add(i, row);
                }
                for (int lane = 0; lane < 4; lane++)
                {
                    if (row[lane] == null)
                    {
                        continue;
                    }
                    bool active = visible && (run.Remaining(i) & Directions[lane]) != 0;
                    row[lane].gameObject.SetActive(active);
                    if (!active)
                    {
                        continue;
                    }
                    RectTransform target = targets[lane];
                    float size = target.rect.width * TheatreDanceFraming.ArrowToReceptorScale;
                    Place(row[lane].rectTransform, target.anchoredPosition.x,
                        target.anchoredPosition.y + approach * safeArea.height * TheatreDanceFraming.ApproachTravelHeightFraction, size, size);
                }
            }
            ApplyInputPresentation(Time.unscaledTimeAsDouble);
        }
    }
}
