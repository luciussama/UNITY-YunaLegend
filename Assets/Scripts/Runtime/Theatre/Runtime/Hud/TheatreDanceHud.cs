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
        private Image warmth;
        private Text title;
        private Text placeholder;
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
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            gameObject.AddComponent<GraphicRaycaster>();
            title = Label("DanceTitle", "A Peça", Color.white);
            placeholder = Label("PlaceholderLabel", "Amiguinhas e passos: placeholders", new Color(0.9f, 0.9f, 1f));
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
                input.Pressed = direction => Pressed?.Invoke(direction);
                targets[lane] = (RectTransform)target.transform;
                MakeArrow("FixedArrow", lane, target.transform);
            }
            Layout();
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
            var go = new GameObject(name, typeof(RectTransform), typeof(TheatreDanceArrow));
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
        private void Layout()
        {
            float density = Density();
            Rect safe = Screen.safeArea;
            float side = Mathf.Min(safe.width * 0.18f, safe.height * 0.18f);
            for (int lane = 0; lane < 4; lane++)
            {
                Place(targets[lane], safe.x + safe.width * TheatreDanceFraming.LaneX(lane), safe.y + side * 0.6f,
                    side, side);
                TheatreDanceArrow arrow = targets[lane].GetComponentInChildren<TheatreDanceArrow>();
                Place(arrow.rectTransform, 0, 0, side * 0.70f, side * 0.70f, false);
            }
            title.fontSize = Mathf.CeilToInt(22f * density);
            placeholder.fontSize = Mathf.CeilToInt(14f * density);
            Place(title.rectTransform, safe.center.x, safe.yMax - 24f * density, safe.width * 0.65f, 32f * density);
            Place(placeholder.rectTransform, safe.center.x, safe.yMax - 82f * density, safe.width, 26f * density);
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
            Layout();
            bool dancing = run.Phase == TheatreDancePhase.Entrance || run.Phase == TheatreDancePhase.Dancing;
            for (int lane = 0; lane < 4; lane++)
            {
                targets[lane].gameObject.SetActive(dancing);
            }
            title.text = run.Phase == TheatreDancePhase.Complete ? "A Peça — concluída"
                : run.Phase == TheatreDancePhase.Bow ? "A Peça — reverência" : "A Peça  ·  Calor da plateia";
            for (int i = 0; i < run.Chart.notes.Length; i++)
            {
                float approach = TheatreDanceFraming.Approach(run.NoteTime(i), time);
                bool visible = dancing && !run.Resolved(i) && approach >= -0.12f && approach <= 1f;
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
                    float size = target.rect.width * 0.82f;
                    Place(row[lane].rectTransform, target.anchoredPosition.x,
                        target.anchoredPosition.y + approach * Screen.safeArea.height * 0.65f, size, size);
                }
            }
        }
    }
}
