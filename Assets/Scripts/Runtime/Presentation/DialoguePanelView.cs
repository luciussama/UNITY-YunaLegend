using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.Presentation
{
    /// <summary>Explicit adapter for a stage-owned panel. Content, visibility and advance actions stay with the stage.</summary>
    [DisallowMultipleComponent]
    public sealed class DialoguePanelView : MonoBehaviour
    {
        public RectTransform Panel { get; private set; }
        public Text Speaker { get; private set; }
        public Text Body { get; private set; }
        public DialoguePresentationRole Role { get; private set; }
        private Image background;
        private Graphic[] decorations;
        private RectTransform scrollViewport;
        private ScrollRect scroll;
        private Transform originalBodyParent;
        private string lastReported;

        [System.Serializable]
        private sealed class LayoutReport
        {
            public string scene;
            public string panel;
            public string role;
            public string body;
            public string speaker;
            public float bodyLogicalPx;
            public float speakerLogicalPx;
            public float bodyPhysicalPx;
            public float speakerPhysicalPx;
            public float widthPhysicalPx;
            public float widthLogicalPx;
            public float heightLogicalPx;
            public bool scrollable;
        }
        private string measuredSpeaker;
        private string measuredBody;
        private float measuredWidth = -1f;
        private int measuredSpeakerSize;
        private int measuredBodySize;
        private float speakerHeight;
        private float bodyHeight;
        private bool centerBody;

        public static DialoguePanelView Bind(RectTransform panel, Text speaker, Text body)
        {
            return Bind(panel, speaker, body, DialoguePresentationRole.Dialogue);
        }

        public static DialoguePanelView Bind(RectTransform panel, Text speaker, Text body,
            DialoguePresentationRole role)
        {
            if (panel == null || body == null)
            {
                return null;
            }
            DialoguePanelView view = panel.GetComponent<DialoguePanelView>();
            if (view == null)
            {
                view = panel.gameObject.AddComponent<DialoguePanelView>();
            }
            view.Panel = panel;
            view.Speaker = speaker;
            view.Body = body;
            view.Role = role;
            view.originalBodyParent = body.transform.parent;
            view.background = panel.GetComponent<Image>();
            view.NormalizeChrome();
            DialoguePresentationController.Register(view);
            return view;
        }

        private void OnEnable()
        {
            if (Panel != null)
            {
                DialoguePresentationController.Register(this);
            }
        }

        private void OnDestroy()
        {
            DialoguePresentationController.Unregister(this);
        }

        private void NormalizeChrome()
        {
            foreach (LayoutGroup layout in Panel.GetComponentsInChildren<LayoutGroup>(true))
            {
                layout.enabled = false;
            }
            foreach (ContentSizeFitter fitter in Panel.GetComponentsInChildren<ContentSizeFitter>(true))
            {
                fitter.enabled = false;
            }
            // Decoration from legacy cards cannot compete with the shared paper card.
            decorations = Panel.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic graphic in decorations)
            {
                if (graphic == background || graphic == Speaker || graphic == Body || graphic.name == "TapCueIcon")
                {
                    continue;
                }
                graphic.enabled = false;
                if (graphic is Text)
                {
                    graphic.gameObject.SetActive(false);
                }
            }
            foreach (Shadow shadow in Panel.GetComponentsInChildren<Shadow>(true))
            {
                shadow.enabled = false;
            }
            if (background != null)
            {
                HudTheme.Panel(background);
            }
        }

        internal float Apply(float logicalWidth, float unit, bool mobile, Vector3 topCenter, float maxLogicalHeight)
        {
            if (Speaker != null && System.Enum.TryParse(Speaker.text.Trim(), true, out DialogueVoice voice)
                && !int.TryParse(Speaker.text.Trim(), out _))
            {
                Speaker.text = DialogueVoicePolicy.GetDisplayName(voice);
            }
            bool showSpeaker = Speaker != null && Speaker.gameObject.activeSelf
                && !string.IsNullOrWhiteSpace(Speaker.text)
                && !string.Equals(Speaker.text.Trim(), "Narrador", System.StringComparison.OrdinalIgnoreCase);
            // Narrator is implicit. Never reserve a hidden header row.
            if (Speaker != null && string.Equals(Speaker.text.Trim(), "Narrador", System.StringComparison.OrdinalIgnoreCase))
            {
                Speaker.text = string.Empty;
            }
            float width = DialoguePresentationContract.Width(logicalWidth, mobile) * unit;
            float textWidth = width - (DialoguePresentationContract.Padding * 2f + DialoguePresentationContract.CueClearance) * unit;
            centerBody = DialoguePresentationContract.CenterBody(Role, showSpeaker);
            ConfigureText(Speaker, DialoguePresentationContract.SpeakerSize(mobile), unit, true);
            ConfigureText(Body, DialoguePresentationContract.BodySize(mobile), unit, false);
            string speakerContent = showSpeaker ? Speaker.text : string.Empty;
            if (measuredSpeaker != speakerContent || measuredBody != Body.text
                || !Mathf.Approximately(measuredWidth, textWidth)
                || measuredSpeakerSize != (Speaker != null ? Speaker.fontSize : 0)
                || measuredBodySize != Body.fontSize)
            {
                speakerHeight = showSpeaker ? Measure(Speaker, textWidth) : 0f;
                bodyHeight = Measure(Body, textWidth);
                measuredSpeaker = speakerContent;
                measuredBody = Body.text;
                measuredWidth = textWidth;
                measuredSpeakerSize = Speaker != null ? Speaker.fontSize : 0;
                measuredBodySize = Body.fontSize;
            }
            float desiredHeight = DialoguePresentationContract.Height(speakerHeight / unit, bodyHeight / unit) * unit;
            float height = Mathf.Min(desiredHeight, maxLogicalHeight * unit);
            Panel.localScale = Vector3.one;
            Panel.localRotation = Quaternion.identity;
            Panel.anchorMin = Panel.anchorMax = new Vector2(0.5f, 1f);
            Panel.pivot = new Vector2(0.5f, 1f);
            Panel.sizeDelta = new Vector2(width, height);
            Panel.position = topCenter;
            float left = DialoguePresentationContract.Padding * unit;
            float top = DialoguePresentationContract.Padding * unit;
            Place(Speaker, left, top, textWidth, speakerHeight);
            float bodyTop = top + speakerHeight + (speakerHeight > 0f ? DialoguePresentationContract.SpeakerGap * unit : 0f);
            bool overflowing = desiredHeight > height + 0.5f;
            LayoutBody(left, bodyTop, textWidth, height - bodyTop - top, overflowing);
            if (background != null)
            {
                HudTheme.Panel(background);
                Canvas canvas = Panel.GetComponentInParent<Canvas>();
                float referencePixels = canvas != null ? canvas.referencePixelsPerUnit : 100f;
                float borderUnits = background.sprite.border.x * referencePixels / background.sprite.pixelsPerUnit;
                background.pixelsPerUnitMultiplier = borderUnits / (DialoguePresentationContract.CornerRadius * unit);
            }
            Transform previousCue = Panel.Find("TapCueIcon");
            bool cueVisible = previousCue == null || previousCue.gameObject.activeSelf;
            Image cue = HudTheme.EnsureCornerTapCue(Panel, DialoguePresentationContract.CueSize * unit,
                8f * unit, 8f * unit, new Color(HudTheme.Plum.r, HudTheme.Plum.g, HudTheme.Plum.b, 0.62f));
            cue.gameObject.SetActive(cueVisible);
            ReportLayout(width / unit, height / unit, unit, overflowing);
            return height;
        }

        private void ConfigureText(Text text, float logicalSize, float unit, bool speaker)
        {
            if (text == null)
            {
                return;
            }
            text.font = HudTheme.DefaultFont;
            float size = Mathf.Max(DialoguePresentationContract.MinimumFontSize, logicalSize);
            text.fontSize = Mathf.Max(1, Mathf.CeilToInt(size * unit));
            text.rectTransform.localScale = Vector3.one * DialoguePresentationContract.TextScale(size, unit, text.fontSize);
            text.fontStyle = speaker ? FontStyle.Bold : FontStyle.Normal;
            text.color = speaker ? HudTheme.Plum : HudTheme.Ink;
            text.alignment = centerBody && !speaker
                ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            text.lineSpacing = DialoguePresentationContract.LineSpacing;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            // Stage animation may temporarily hide a label; do not reactivate its GameObject.
            text.enabled = true;
        }

        private void LayoutBody(float left, float top, float width, float availableHeight, bool overflowing)
        {
            if (!overflowing)
            {
                if (scrollViewport != null)
                {
                    Body.transform.SetParent(originalBodyParent, false);
                    scrollViewport.gameObject.SetActive(false);
                }
                Place(Body, left, top, width, bodyHeight);
                return;
            }
            if (scrollViewport == null)
            {
                var viewportObject = new GameObject("DialogueTextViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
                viewportObject.transform.SetParent(Panel, false);
                scrollViewport = (RectTransform)viewportObject.transform;
                viewportObject.GetComponent<Image>().color = Color.clear;
                scroll = viewportObject.GetComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.viewport = scrollViewport;
                scroll.content = Body.rectTransform;
            }
            bool reset = Body.transform.parent != scrollViewport || measuredBody != lastScrolledBody;
            scrollViewport.gameObject.SetActive(true);
            scrollViewport.anchorMin = scrollViewport.anchorMax = new Vector2(0f, 1f);
            scrollViewport.pivot = new Vector2(0f, 1f);
            scrollViewport.sizeDelta = new Vector2(width, Mathf.Max(1f, availableHeight));
            scrollViewport.anchoredPosition = new Vector2(left, -top);
            Body.transform.SetParent(scrollViewport, false);
            RectTransform content = Body.rectTransform;
            content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
            float textScale = Body.rectTransform.localScale.x;
            content.sizeDelta = new Vector2(width / textScale, bodyHeight / textScale);
            content.anchoredPosition = new Vector2(0f, content.anchoredPosition.y);
            if (reset)
            {
                scroll.StopMovement();
                content.anchoredPosition = Vector2.zero;
            }
            lastScrolledBody = measuredBody;
        }

        private string lastScrolledBody;

        private void ReportLayout(float width, float height, float unit, bool overflowing)
        {
            if (!YunaLegend.Qa.Runtime.WebQaRuntime.Current.Enabled)
            {
                return;
            }
            var report = new LayoutReport
            {
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                panel = Panel.name,
                role = Role.ToString(),
                body = Body.text,
                speaker = measuredSpeaker,
                bodyLogicalPx = Body.fontSize * Body.rectTransform.localScale.x / unit,
                speakerLogicalPx = string.IsNullOrEmpty(measuredSpeaker) ? 0f
                    : Speaker.fontSize * Speaker.rectTransform.localScale.x / unit,
                bodyPhysicalPx = ScreenLength(Body.rectTransform, Vector3.up * Body.fontSize),
                speakerPhysicalPx = string.IsNullOrEmpty(measuredSpeaker) ? 0f
                    : ScreenLength(Speaker.rectTransform, Vector3.up * Speaker.fontSize),
                widthPhysicalPx = ScreenLength(Panel, Vector3.right * Panel.rect.width),
                widthLogicalPx = width,
                heightLogicalPx = height,
                scrollable = overflowing
            };
            string json = JsonUtility.ToJson(report);
            if (json != lastReported)
            {
                lastReported = json;
                YunaLegend.Qa.Runtime.WebQaRuntime.LogEvent("dialogue_layout", json);
            }
        }

        private static float ScreenLength(RectTransform target, Vector3 localVector)
        {
            Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, target.position);
            Vector2 end = RectTransformUtility.WorldToScreenPoint(camera, target.TransformPoint(localVector));
            return Vector2.Distance(origin, end);
        }

        private static float Measure(Text text, float width)
        {
            if (text == null || string.IsNullOrEmpty(text.text))
            {
                return 0f;
            }
            float textScale = text.rectTransform.localScale.x;
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(width / textScale, 0f));
            return Mathf.Max(text.fontSize * 1.3f,
                text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit) * textScale;
        }

        private void Place(Text text, float left, float top, float width, float height)
        {
            if (text == null)
            {
                return;
            }
            // Flatten legacy inner-card wrappers so all text uses the same canvas units.
            for (Transform current = text.transform.parent; current != null && current != Panel; current = current.parent)
            {
                if (current is RectTransform rect)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    rect.localScale = Vector3.one;
                }
            }
            RectTransform target = text.rectTransform;
            float textScale = target.localScale.x;
            target.anchorMin = target.anchorMax = new Vector2(0f, 1f);
            target.pivot = new Vector2(0f, 1f);
            target.sizeDelta = new Vector2(width / textScale, height / textScale);
            target.position = Panel.TransformPoint(new Vector3(Panel.rect.xMin + left, Panel.rect.yMax - top));
        }
    }
}
