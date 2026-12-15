using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    /// <summary>Mobile-only presentation of existing narrative content and actions.</summary>
    [DefaultExecutionOrder(30000)]
    public sealed class MobileDialoguePresenter : MonoBehaviour
    {
        private static readonly string[] PanelNames =
        {
            "DialogueBox", "PoeticCard", "PoeticOverlay", "PoeticNarration", "IntroPoeticNarrationCard", "EndingDialogueCard", "HintPanel", "DodgeHintBar", "Status_Hint"
        };
        private static readonly string[] BodyNames =
        {
            "Body", "DialogueBody", "PoeticBody", "PoeticText", "BodyText", "HintText", "DodgeHintText", "Status_Hint"
        };
        private static readonly string[] SuppressedHintNames =
        {
            "DialogueHint", "PoeticHint", "AutoHintText", "ClickHintText", "AdvanceHint", "Footer", "PoeticFooter", "DialogueFooter"
        };
        private static readonly string[] TapAdvancePanelNames =
        {
            "DialogueBox", "PoeticCard", "PoeticOverlay", "PoeticNarration", "IntroPoeticNarrationCard", "EndingDialogueCard"
        };
        private struct DesktopPanelBaseline
        {
            public float BaseHeight;
            public float BaseOffsetMinY;
            public float BaseOffsetMaxY;
            public float BaseSizeDeltaY;
            public bool IsStretchedY;
        }

        private readonly List<RectTransform> panels = new List<RectTransform>();
        private readonly Dictionary<int, DesktopPanelBaseline> desktopBaselines = new Dictionary<int, DesktopPanelBaseline>();
        private readonly Dictionary<int, Vector2> dialogueInsets = new Dictionary<int, Vector2>();
        private Renderer[] actors = Array.Empty<Renderer>();
        private float nextScan;
        private bool hasScanned;
        private float overrideWidth;
        private float overrideHeight;
        private bool? mobileOverride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "TitleScreen")
            {
                return;
            }
            if (FindFirstObjectByType<MobileDialoguePresenter>() == null)
            {
                new GameObject("MobileDialoguePresentation").AddComponent<MobileDialoguePresenter>();
            }
        }

        public void SetMobileViewportOverride(bool mobile, float width, float height)
        {
            mobileOverride = mobile;
            overrideWidth = width;
            overrideHeight = height;
        }

        private void LateUpdate()
        {
            ApplyNow();
        }

        public void ApplyNow()
        {
            if (SceneManager.GetActiveScene().name == "TitleScreen")
            {
                return;
            }
            if (!hasScanned || Time.unscaledTime >= nextScan)
            {
                Scan();
                hasScanned = true;
                nextScan = Time.unscaledTime + (panels.Count == 0 ? 2.0f : 0.75f);
            }
            bool isMobile = mobileOverride ?? Application.isMobilePlatform;
            if (!isMobile)
            {
                ApplyDesktopCardPolish();
                return;
            }
            foreach (RectTransform panel in panels)
            {
                if (panel != null && panel.gameObject.activeInHierarchy)
                {
                    Layout(panel);
                }
            }
            StackSimultaneousPanels();
        }

        private void ApplyDesktopCardPolish()
        {
            Font standardFont = HudTheme.DefaultFont;
            float pulse = 0.58f + 0.18f * Mathf.Sin(Time.unscaledTime * 3.6f);
            Color cueTint = new Color(HudTheme.Plum.r, HudTheme.Plum.g, HudTheme.Plum.b, pulse);

            foreach (RectTransform panel in panels)
            {
                if (panel == null || !panel.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // Standardize font family, alignment, and non-overlapping vertical separation on ALL desktop dialogue panels
                // scaled to each Canvas's reference height (so 1920x1080 canvases like ToyRoom intro never shrink)
                // and strictly enforcing >= 14 logical px everywhere.
                Canvas panelCanvas = panel.GetComponentInParent<Canvas>();
                float canvasHeight = panelCanvas != null
                    ? ((RectTransform)panelCanvas.rootCanvas.transform).rect.height
                    : DialogueTypographyPolicy.DesktopReferenceHeight;
                Text speakerText = null;
                Text bodyText = null;
                bool isDialogue = Array.IndexOf(TapAdvancePanelNames, panel.name) >= 0;
                if (isDialogue)
                {
                    SuppressAdvanceInstructions(panel);
                }
                foreach (Text text in panel.GetComponentsInChildren<Text>(true))
                {
                    if (text == null || !text.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    if (text.name.IndexOf("Portrait", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    if (standardFont != null && text.font != standardFont)
                    {
                        text.font = standardFont;
                    }

                    int rank = Rank(text.name);
                    bool isSpeaker = rank == 0;
                    if (isSpeaker)
                    {
                        text.fontStyle = FontStyle.Bold;
                        text.alignment = TextAnchor.UpperLeft;
                        speakerText = text;
                    }
                    else
                    {
                        if (text.fontStyle == FontStyle.Italic || text.fontStyle == FontStyle.BoldAndItalic)
                        {
                            text.fontStyle = FontStyle.Normal;
                        }
                        if (rank == 1)
                        {
                            text.alignment = TextAnchor.UpperLeft;
                            bodyText = text;
                        }
                    }

                    text.fontSize = DialogueTypographyPolicy.NormalizeDesktopFontSize(isSpeaker, text.fontSize, canvasHeight);
                }

                if (!isDialogue)
                {
                    EnforceDesktopSpeakerBodySeparation(panel, speakerText, bodyText, canvasHeight);
                }

                bool isSpecialCard = panel.name == "IntroPoeticNarrationCard" || panel.name == "EndingDialogueCard";
                if (isSpecialCard)
                {
                    // Suppress ANY verbose "Avança sozinho / Clique/toque no quadro adianta / Toque na tela para adiantar" label on desktop too
                    foreach (Text text in panel.GetComponentsInChildren<Text>(true))
                    {
                        if (Array.IndexOf(SuppressedHintNames, text.name) >= 0 || IsAdvancePromptText(text.text))
                        {
                            text.enabled = false;
                        }
                    }

                    if (panel.name == "EndingDialogueCard")
                    {
                        // Reposition BearChase ending card to top-center ceiling band so it never covers Yuna/Nanda
                        panel.anchorMin = new Vector2(0.5f, 0.96f);
                        panel.anchorMax = new Vector2(0.5f, 0.96f);
                        panel.pivot = new Vector2(0.5f, 1f);
                        panel.anchoredPosition = Vector2.zero;
                        panel.sizeDelta = new Vector2(860f, 156f);

                        Transform body = panel.Find("InnerCreamCard/DialogueBody");
                        if (body != null)
                        {
                            var bodyRt = (RectTransform)body;
                            bodyRt.anchorMin = new Vector2(0.05f, 0.08f);
                            bodyRt.anchorMax = new Vector2(0.92f, 0.74f);
                            bodyRt.offsetMin = Vector2.zero;
                            bodyRt.offsetMax = Vector2.zero;
                        }
                    }
                    else if (panel.name == "IntroPoeticNarrationCard")
                    {
                        // Expand BodyText to fill the entire narration card cleanly
                        Transform body = panel.Find("BodyText");
                        if (body != null)
                        {
                            var bodyRt = (RectTransform)body;
                            float topOffset = bodyRt.anchoredPosition.y;
                            float cardW = panel.sizeDelta.x;
                            float cardH = panel.sizeDelta.y;
                            bodyRt.sizeDelta = new Vector2(Mathf.Max(120f, cardW - 56f), Mathf.Max(36f, cardH + topOffset - 12f));
                        }
                    }

                    HudTheme.EnsureCornerTapCue(panel, 20f, 10f, 8f, cueTint);
                }

                if (isDialogue)
                {
                    LayoutDesktopDialogue(panel, speakerText, bodyText, canvasHeight);
                    HudTheme.EnsureCornerTapCue(panel, 18f * DialogueTypographyPolicy.ComputeDesktopCanvasScale(canvasHeight),
                        10f, 8f, cueTint);
                }
                else
                {
                    FitDesktopPanelToExactText(panel, speakerText, bodyText, canvasHeight);
                }
            }
        }

        private static void SuppressAdvanceInstructions(RectTransform panel)
        {
            foreach (Text text in panel.GetComponentsInChildren<Text>(true))
            {
                if (Array.IndexOf(SuppressedHintNames, text.name) >= 0
                    || (Rank(text.name) == 2 && IsAdvancePromptText(text.text)))
                {
                    text.gameObject.SetActive(false);
                }
            }
            foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            {
                if (button.transform != panel && button.name == "Continue" && panel.GetComponent<Button>() != null)
                {
                    button.gameObject.SetActive(false);
                }
            }
        }

        private void LayoutDesktopDialogue(RectTransform panel, Text speaker, Text body, float canvasHeight)
        {
            Text primary = body != null ? body : speaker;
            if (primary == null || panel.rect.width <= 1f)
            {
                return;
            }
            float scale = DialogueTypographyPolicy.ComputeDesktopCanvasScale(canvasHeight);
            int id = panel.GetInstanceID();
            if (!dialogueInsets.TryGetValue(id, out Vector2 insets))
            {
                var corners = new Vector3[4];
                primary.rectTransform.GetWorldCorners(corners);
                float left = panel.InverseTransformPoint(corners[0]).x - panel.rect.xMin;
                float right = panel.rect.xMax - panel.InverseTransformPoint(corners[2]).x;
                insets = new Vector2(Mathf.Max(0f, left) / panel.rect.width, Mathf.Max(0f, right) / panel.rect.width);
                dialogueInsets[id] = insets;
            }
            float leftInset = Mathf.Max(16f * scale, insets.x * panel.rect.width);
            float rightInset = Mathf.Max(34f * scale, insets.y * panel.rect.width);
            float textWidth = Mathf.Max(40f * scale, panel.rect.width - leftInset - rightInset);
            float top = (panel.name == "IntroPoeticNarrationCard" ? 20f : 12f) * scale;
            float speakerHeight = PrepareDesktopText(speaker, textWidth);
            float bodyHeight = body == speaker ? 0f : PrepareDesktopText(body, textWidth);
            float gap = speakerHeight > 0f && bodyHeight > 0f ? 5f * scale : 0f;
            float height = top + speakerHeight + gap + bodyHeight + 12f * scale;

            // A top anchor makes the required height independent of proportional text anchors and old footers.
            Vector3[] panelCorners = new Vector3[4];
            panel.GetWorldCorners(panelCorners);
            Vector3 topLeft = panelCorners[1];
            panel.anchorMin = new Vector2(panel.anchorMin.x, panel.anchorMax.y);
            panel.pivot = new Vector2(panel.pivot.x, 1f);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);
            panel.position += topLeft - panel.TransformPoint(new Vector3(panel.rect.xMin, panel.rect.yMax, 0f));
            PlaceDesktopText(panel, speaker, leftInset, top, textWidth, speakerHeight);
            if (body != speaker)
            {
                PlaceDesktopText(panel, body, leftInset, top + speakerHeight + gap, textWidth, bodyHeight);
            }
        }

        private static float PrepareDesktopText(Text text, float width)
        {
            if (text == null || !text.gameObject.activeInHierarchy || string.IsNullOrEmpty(text.text))
            {
                return 0f;
            }
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return MeasureExactTextHeight(text, width);
        }

        private static void PlaceDesktopText(RectTransform panel, Text text, float left, float top, float width, float height)
        {
            if (text == null || !text.gameObject.activeInHierarchy)
            {
                return;
            }
            RectTransform rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.position = panel.TransformPoint(new Vector3(panel.rect.xMin + left, panel.rect.yMax - top, 0f));
        }

        private void StackSimultaneousPanels()
        {
            var groups = new Dictionary<Canvas, List<RectTransform>>();
            foreach (RectTransform panel in panels)
            {
                if (panel == null || !panel.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
                if (!groups.TryGetValue(canvas, out var group))
                {
                    group = new List<RectTransform>();
                    groups.Add(canvas, group);
                }
                group.Add(panel);
            }
            foreach (var entry in groups)
            {
                if (entry.Value.Count < 2)
                {
                    continue;
                }
                Canvas canvas = entry.Key;
                float pixelsPerCanvasUnit = overrideWidth > 0f ? overrideWidth / ((RectTransform)canvas.transform).rect.width : canvas.scaleFactor;
                float total = 0f;
                foreach (var panel in entry.Value)
                {
                    total += panel.rect.height * pixelsPerCanvasUnit + 4f;
                }
                float screenHeight = overrideHeight > 0f ? overrideHeight : Screen.height;
                float bottom = Mathf.Clamp(FindHead(canvas).y + 8f, 4f, Mathf.Max(4f, screenHeight - total - 4f));
                foreach (RectTransform panel in entry.Value)
                {
                    Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, panel.position);
                    screen.y = bottom;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)panel.parent, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);
                    panel.localPosition = new Vector3(local.x, local.y, 0f);
                    bottom += panel.rect.height * pixelsPerCanvasUnit + 4f;
                }
            }
        }

        private void Scan()
        {
            panels.Clear();
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (RectTransform rect in canvas.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.GetComponent<DialoguePanelView>() == null && Array.IndexOf(PanelNames, rect.name) >= 0)
                    {
                        panels.Add(rect);
                    }
                }
            }
            var found = new List<Renderer>();
            foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer is ParticleSystemRenderer || renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }
                for (Transform ancestor = renderer.transform; ancestor != null; ancestor = ancestor.parent)
                {
                    if (ancestor.name.IndexOf("Yuna", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found.Add(renderer);
                        break;
                    }
                }
            }
            actors = found.ToArray();
        }

        private void Layout(RectTransform panel)
        {
            Canvas canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform canvasRect = (RectTransform)canvas.transform;
            float logicalWidth = overrideWidth > 0f ? overrideWidth : Screen.width / Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f);
            float logicalHeight = overrideHeight > 0f ? overrideHeight : Screen.height / Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f);
            float unit = canvasRect.rect.width / Mathf.Max(1f, logicalWidth);
            float width = DialogueTypographyPolicy.ComputeMobileMaxBalloonWidth(logicalWidth) * unit;
            float maxBalloonHeight = DialogueTypographyPolicy.ComputeMobileMaxBalloonHeight(logicalWidth, logicalHeight) * unit;
            float padding = 8f * unit;
            bool isTapAdvancePanel = Array.IndexOf(TapAdvancePanelNames, panel.name) >= 0;
            if (isTapAdvancePanel)
            {
                SuppressAdvanceInstructions(panel);
            }
            float tapIconSize = 18f * unit;
            float tapCornerClearance = isTapAdvancePanel ? (tapIconSize + 6f * unit) : 0f;
            Font standardFont = HudTheme.DefaultFont;

            // Suppress ANY verbose "Clique / Toque / Adianta / Avançar / Continuar" label so the message fills the entire balloon
            var texts = new List<Text>();
            foreach (Text text in panel.GetComponentsInChildren<Text>(true))
            {
                if (isTapAdvancePanel && (Array.IndexOf(SuppressedHintNames, text.name) >= 0 || IsAdvancePromptText(text.text)))
                {
                    text.enabled = false;
                    continue;
                }
                if (text.name.IndexOf("Portrait", StringComparison.OrdinalIgnoreCase) >= 0 || text.GetComponentInParent<Button>() != panel.GetComponent<Button>() && text.transform.parent.GetComponent<Button>() != null)
                {
                    continue;
                }
                if (text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text))
                {
                    texts.Add(text);
                }
            }
            texts.Sort((a, b) => Rank(a.name).CompareTo(Rank(b.name)));

            // Pass 1: measure with standardized mobile typography; if balloon would exceed the non-occlusion
            // height cap, iteratively step down font size cleanly so ALL letters fit with zero overlap and
            // without ever inflating the dialogue box over the scene.
            float bodyLogicalPx = DialogueTypographyPolicy.MobileBodyLogicalPx;
            float speakerLogicalPx = DialogueTypographyPolicy.MobileSpeakerLogicalPx;
            float height = MeasureAndLayoutTexts(panel, texts, standardFont, speakerLogicalPx, bodyLogicalPx, unit, width, padding, tapCornerClearance);
            float projectedTotalHeight = height + padding;
            for (int attempt = 0; attempt < 3 && projectedTotalHeight > maxBalloonHeight && texts.Count > 0; attempt++)
            {
                float fittedBodyPx = DialogueTypographyPolicy.ComputeFittedMobileLogicalSize(
                    bodyLogicalPx,
                    projectedTotalHeight / Mathf.Max(0.001f, unit),
                    maxBalloonHeight / Mathf.Max(0.001f, unit));
                if (Mathf.Approximately(fittedBodyPx, bodyLogicalPx))
                {
                    break;
                }
                float ratio = fittedBodyPx / bodyLogicalPx;
                bodyLogicalPx = fittedBodyPx;
                speakerLogicalPx = Mathf.Max(DialogueTypographyPolicy.MobileMinBodyLogicalPx, speakerLogicalPx * ratio);
                height = MeasureAndLayoutTexts(panel, texts, standardFont, speakerLogicalPx, bodyLogicalPx, unit, width, padding, tapCornerClearance);
                projectedTotalHeight = height + padding;
            }
            foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            {
                if (button.transform == panel)
                {
                    continue;
                }
                // Redundant "Continue" child button on tap-advance dialogue balloons is replaced by full-balloon click + discreet corner icon
                if (isTapAdvancePanel && button.name == "Continue")
                {
                    button.gameObject.SetActive(false);
                    continue;
                }
                if (!button.gameObject.activeInHierarchy)
                {
                    continue;
                }
                SetRect((RectTransform)button.transform, width - 106f * unit, -height, 100f * unit, 36f * unit);
                foreach (Text label in button.GetComponentsInChildren<Text>())
                {
                    if (standardFont != null)
                    {
                        label.font = standardFont;
                    }
                    label.fontSize = Mathf.Max(1, Mathf.RoundToInt(DialogueTypographyPolicy.MobileButtonLogicalPx * unit));
                }
                height += 38f * unit;
            }
            float safeMaxHeight = Mathf.Max(maxBalloonHeight, (logicalHeight * 0.46f) * unit);
            height = Mathf.Clamp(
                Mathf.Max(height + padding - 2f * unit, isTapAdvancePanel ? (tapIconSize + padding * 2f) : 0f),
                isTapAdvancePanel ? (tapIconSize + padding * 2f) : 24f * unit,
                safeMaxHeight);
            if (isTapAdvancePanel)
            {
                float pulse = 0.56f + 0.18f * Mathf.Sin(Time.unscaledTime * 3.6f);
                Color cueTint = new Color(HudTheme.Plum.r, HudTheme.Plum.g, HudTheme.Plum.b, pulse);
                HudTheme.EnsureCornerTapCue(panel, tapIconSize, 6f * unit, 5f * unit, cueTint);
            }
            foreach (RectTransform child in panel.GetComponentsInChildren<RectTransform>())
            {
                if (child.name.StartsWith("Portrait", StringComparison.Ordinal) || child.name == "CornerFlower")
                {
                    foreach (Graphic graphic in child.GetComponentsInChildren<Graphic>())
                    {
                        graphic.enabled = false;
                    }
                }
                if (child.name == "InnerBorder" || child.name == "InnerFrame" || child.name == "InnerSageBorder" || child.name == "PoeticInnerBorder")
                {
                    child.anchorMin = Vector2.zero;
                    child.anchorMax = Vector2.one;
                    child.offsetMin = Vector2.one * (2f * unit);
                    child.offsetMax = -Vector2.one * (2f * unit);
                }
            }
            Image background = panel.GetComponent<Image>();
            if (background != null)
            {
                HudTheme.Panel(background);
            }
            Vector2 head = FindHead(canvas);
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            if (overrideWidth > 0f)
            {
                screenSize = new Vector2(overrideWidth, overrideHeight);
            }
            Rect safe = overrideWidth > 0f ? new Rect(Vector2.zero, screenSize) : Screen.safeArea;
            float screenUnit = screenSize.x / Mathf.Max(1f, logicalWidth);
            float screenW = width / unit * screenUnit;
            float screenH = height / unit * screenUnit;
            head.x = Mathf.Clamp(head.x, safe.xMin + screenW * 0.5f + 4f * screenUnit, safe.xMax - screenW * 0.5f - 4f * screenUnit);
            float topHudMargin = ComputeTopOverlayClearance(canvas, safe.yMax, screenUnit);
            head.y = Mathf.Clamp(head.y + 8f * screenUnit, safe.yMin + 4f * screenUnit, Mathf.Max(safe.yMin + 4f * screenUnit, safe.yMax - screenH - topHudMargin));
            RectTransform parent = (RectTransform)panel.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, head, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(width, height);
            panel.localPosition = new Vector3(local.x, local.y, 0f);
        }

        private Vector2 FindHead(Canvas canvas)
        {
            foreach (Image image in canvas.GetComponentsInChildren<Image>())
            {
                if (image.name != "Yuna" && image.name != "GirlStopMotionActor")
                {
                    continue;
                }
                Vector3[] corners = new Vector3[4];
                image.rectTransform.GetWorldCorners(corners);
                return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, (corners[1] + corners[2]) * 0.5f);
            }
            Camera camera = Camera.main;
            if (camera == null)
            {
                foreach (Camera candidate in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                {
                    if (!candidate.name.StartsWith("__Temp", StringComparison.Ordinal))
                    {
                        camera = candidate;
                        break;
                    }
                }
            }
            bool any = false;
            Bounds bounds = new Bounds();
            foreach (Renderer actor in actors)
            {
                if (actor == null || !actor.enabled || !actor.gameObject.activeInHierarchy || actor.bounds.size.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                if (!any)
                {
                    bounds = actor.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(actor.bounds);
                }
            }
            if (camera != null && any)
            {
                Vector3 point = camera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                if (point.z > 0f)
                {
                    return point;
                }
            }
            return new Vector2((overrideWidth > 0f ? overrideWidth : Screen.width) * 0.5f, (overrideHeight > 0f ? overrideHeight : Screen.height) * 0.5f);
        }

        private static float ComputeTopOverlayClearance(Canvas canvas, float safeYMax, float screenUnit)
        {
            float clearance = 4f * screenUnit;
            if (canvas == null)
            {
                return clearance;
            }
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4];
            foreach (Button btn in canvas.GetComponentsInChildren<Button>(false))
            {
                if (btn.name != "Skip" && btn.name != "Pause" && btn.name != "PauseButton")
                {
                    continue;
                }
                ((RectTransform)btn.transform).GetWorldCorners(corners);
                float btnBottomY = RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y;
                float needed = (safeYMax - btnBottomY) + 6f * screenUnit;
                if (needed > clearance && needed < safeYMax * 0.30f)
                {
                    clearance = needed;
                }
            }
            return clearance;
        }

        private static bool IsAdvancePromptText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            string lower = value.ToLowerInvariant();
            return lower.Contains("toque na tela")
                || lower.Contains("toque para")
                || lower.Contains("clique para")
                || lower.Contains("clique ou")
                || lower.Contains("clique/toque")
                || lower.Contains("avança sozinho")
                || lower.Contains("avança automaticamente")
                || lower.Contains("para adiantar")
                || lower.Contains("para avançar")
                || lower.Contains("para continuar");
        }

        private static int Rank(string name)
        {
            if (name.IndexOf("Speaker", StringComparison.OrdinalIgnoreCase) >= 0 || name == "HeadingText")
            {
                return 0;
            }
            return Array.IndexOf(BodyNames, name) >= 0 ? 1 : 2;
        }

        private static void EnforceDesktopSpeakerBodySeparation(RectTransform panel, Text speaker, Text body, float canvasHeight)
        {
            if (panel == null || speaker == null || body == null
                || !speaker.gameObject.activeInHierarchy || !body.gameObject.activeInHierarchy
                || string.IsNullOrEmpty(speaker.text) || string.IsNullOrEmpty(body.text))
            {
                return;
            }

            // Ensure speaker and body live in the same parent coordinate frame or compare via panel-local bounds.
            if (speaker.rectTransform.parent != body.rectTransform.parent)
            {
                return;
            }

            Rect parentRect = ((RectTransform)speaker.rectTransform.parent).rect;
            if (parentRect.height <= 10f)
            {
                return;
            }

            float scale = DialogueTypographyPolicy.ComputeDesktopCanvasScale(canvasHeight);
            float speakerMinH = DialogueTypographyPolicy.ComputeMinimumTextHeight(1, speaker.fontSize, 1.0f);
            float speakerTopDist = parentRect.yMax - (speaker.rectTransform.localPosition.y + speaker.rectTransform.rect.yMax);
            float speakerBottomDist = speakerTopDist + speakerMinH;
            float bodyTopDist = parentRect.yMax - (body.rectTransform.localPosition.y + body.rectTransform.rect.yMax);
            float requiredBodyTopDist = speakerBottomDist + 5f * scale;

            if (bodyTopDist < requiredBodyTopDist)
            {
                float pushDown = requiredBodyTopDist - bodyTopDist;
                RectTransform brt = body.rectTransform;
                if (Mathf.Approximately(brt.anchorMin.y, 0f) && Mathf.Approximately(brt.anchorMax.y, 1f))
                {
                    brt.offsetMax = new Vector2(brt.offsetMax.x, brt.offsetMax.y - pushDown);
                }
                else
                {
                    brt.anchoredPosition = new Vector2(brt.anchoredPosition.x, brt.anchoredPosition.y - pushDown);
                    brt.sizeDelta = new Vector2(brt.sizeDelta.x, Mathf.Max(20f * scale, brt.sizeDelta.y - pushDown));
                }
            }

            // Step body font size down gently if needed, NEVER below the absolute 14 logical px floor.
            int absoluteMinPx = DialogueTypographyPolicy.ComputeDesktopMinimumFontSize(canvasHeight);
            float availBodyH = Mathf.Max(18f * scale, body.rectTransform.rect.height);
            float availBodyW = Mathf.Max(80f * scale, body.rectTransform.rect.width);
            while (body.fontSize > absoluteMinPx)
            {
                float measuredH = MeasureExactTextHeight(body, availBodyW);
                if (measuredH <= availBodyH + 2f * scale)
                {
                    break;
                }
                body.fontSize--;
            }
        }

        private void FitDesktopPanelToExactText(RectTransform panel, Text speaker, Text body, float canvasHeight)
        {
            if (panel == null || !panel.gameObject.activeInHierarchy)
            {
                return;
            }

            Text primaryText = (body != null && body.gameObject.activeInHierarchy && !string.IsNullOrEmpty(body.text))
                ? body
                : (speaker != null && speaker.gameObject.activeInHierarchy && !string.IsNullOrEmpty(speaker.text) ? speaker : null);
            if (primaryText == null)
            {
                return;
            }

            int id = panel.GetInstanceID();
            if (!desktopBaselines.TryGetValue(id, out DesktopPanelBaseline baseline))
            {
                if (panel.rect.height <= 10f)
                {
                    return;
                }

                baseline = new DesktopPanelBaseline
                {
                    BaseHeight = panel.rect.height,
                    BaseOffsetMinY = panel.offsetMin.y,
                    BaseOffsetMaxY = panel.offsetMax.y,
                    BaseSizeDeltaY = panel.sizeDelta.y,
                    IsStretchedY = !Mathf.Approximately(panel.anchorMin.y, panel.anchorMax.y),
                };
                desktopBaselines[id] = baseline;
            }

            float scale = DialogueTypographyPolicy.ComputeDesktopCanvasScale(canvasHeight);
            RectTransform textRt = primaryText.rectTransform;
            float textWidth = Mathf.Max(80f * scale, textRt.rect.width);
            float exactTextHeight = MeasureExactTextHeight(primaryText, textWidth);

            float textTopFromPanelTop;
            if (textRt.parent == panel && textRt.anchorMax.y > 0.01f && textRt.anchorMax.y < 0.99f)
            {
                textTopFromPanelTop = Mathf.Max(0f, (1f - textRt.anchorMax.y) * baseline.BaseHeight - textRt.offsetMax.y);
            }
            else
            {
                var corners = new Vector3[4];
                textRt.GetWorldCorners(corners);
                float textTopLocalY = panel.InverseTransformPoint(corners[1]).y;
                textTopFromPanelTop = Mathf.Max(0f, panel.rect.yMax - textTopLocalY);
            }

            float bottomPadding = 12f * scale;
            float maxPanelHeight = Mathf.Max(baseline.BaseHeight, canvasHeight * 0.45f);
            float targetHeight = DialogueTypographyPolicy.ComputeExactPanelHeight(
                baseline.BaseHeight,
                textTopFromPanelTop + exactTextHeight,
                bottomPadding,
                maxPanelHeight);

            if (baseline.IsStretchedY)
            {
                float delta = targetHeight - baseline.BaseHeight;
                if (panel.anchorMin.y < 0.5f)
                {
                    panel.offsetMin = new Vector2(panel.offsetMin.x, baseline.BaseOffsetMinY);
                    panel.offsetMax = new Vector2(panel.offsetMax.x, baseline.BaseOffsetMaxY + delta);
                }
                else
                {
                    panel.offsetMax = new Vector2(panel.offsetMax.x, baseline.BaseOffsetMaxY);
                    panel.offsetMin = new Vector2(panel.offsetMin.x, baseline.BaseOffsetMinY - delta);
                }
            }
            else
            {
                panel.sizeDelta = new Vector2(panel.sizeDelta.x, targetHeight);
            }

            // Ensure non-stretched body rect is tall enough to hold exactTextHeight without truncation.
            if (Mathf.Approximately(textRt.anchorMin.y, textRt.anchorMax.y) && textRt.sizeDelta.y < exactTextHeight)
            {
                textRt.sizeDelta = new Vector2(textRt.sizeDelta.x, exactTextHeight);
            }
        }

        private static float MeasureExactTextHeight(Text text, float maxWidth)
        {
            if (text == null || string.IsNullOrEmpty(text.text))
            {
                return 0f;
            }

            float measuredH = text.cachedTextGeneratorForLayout.GetPreferredHeight(
                text.text,
                text.GetGenerationSettings(new Vector2(maxWidth, 0f))) / Mathf.Max(0.01f, text.pixelsPerUnit);

            float singleLineFloor = text.fontSize * 1.24f;
            if (measuredH > 0.01f)
            {
                return Mathf.Max(measuredH, singleLineFloor);
            }

            int estLines = DialogueTypographyPolicy.EstimateWrappedLineCount(text.text, text.fontSize, maxWidth);
            return DialogueTypographyPolicy.ComputeMinimumTextHeight(estLines, text.fontSize, text.lineSpacing);
        }

        private static float MeasureAndLayoutTexts(
            RectTransform panel,
            List<Text> texts,
            Font standardFont,
            float speakerLogicalPx,
            float bodyLogicalPx,
            float unit,
            float width,
            float padding,
            float tapCornerClearance)
        {
            // Normalize any intermediate cream-card wrapper (e.g. BearChase InnerCreamCard) to full-bleed
            // so every child Text shares the exact same coordinate origin as the panel.
            for (int i = 0; i < texts.Count; i++)
            {
                Transform parent = texts[i].rectTransform.parent;
                if (parent != null && parent != panel && parent is RectTransform prt)
                {
                    prt.anchorMin = Vector2.zero;
                    prt.anchorMax = Vector2.one;
                    prt.offsetMin = Vector2.zero;
                    prt.offsetMax = Vector2.zero;
                }
            }

            float height = padding;
            for (int i = 0; i < texts.Count; i++)
            {
                Text text = texts[i];
                bool isSpeaker = Rank(text.name) == 0;
                bool isLast = i == texts.Count - 1;
                if (standardFont != null)
                {
                    text.font = standardFont;
                }
                text.fontStyle = isSpeaker ? FontStyle.Bold : FontStyle.Normal;
                float clampedLogicalPx = Mathf.Max(DialogueTypographyPolicy.AbsoluteMinLogicalPx, isSpeaker ? speakerLogicalPx : bodyLogicalPx);
                text.fontSize = Mathf.Max(14, Mathf.CeilToInt(clampedLogicalPx * unit));
                text.resizeTextForBestFit = false;
                text.lineSpacing = DialogueTypographyPolicy.MobileLineSpacing;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.alignment = TextAnchor.UpperLeft;

                float textWidth = Mathf.Max(40f * unit, width - padding * 2f - (isLast ? tapCornerClearance : 0f));
                float h = MeasureExactTextHeight(text, textWidth);

                SetRect(text.rectTransform, padding, -height, textWidth, h);
                float gap = isSpeaker
                    ? (DialogueTypographyPolicy.MobileSpeakerBodyGapLogicalPx * unit)
                    : (4f * unit);
                height += h + gap;
            }

            return height;
        }

        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
