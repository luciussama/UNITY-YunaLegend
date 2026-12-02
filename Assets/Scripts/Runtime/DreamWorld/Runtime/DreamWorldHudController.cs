using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Presentation;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// HUD atmosferico do Jardim dos Sonhos em conformidade com AGENTS.md §10/§11:
    /// - Sem instrucoes textuais de avanco nos dialogos; apenas icone discreto (HudTheme.EnsureCornerTapCue).
    /// - Caixa de dialogo dimensionada pelo conteudo real, nome em negrito alinhado a esquerda com o corpo.
    /// - Piso absoluto de tipografia >= 14px logicos considerando a escala efetiva do CanvasScaler.
    /// - Controles multitouch mobile opcionais/automaticos sem interferir no desktop.
    /// </summary>
    public sealed class DreamWorldHudController : MonoBehaviour
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;
        private const float MatchWidthOrHeight = 0.5f;

        [SerializeField] private bool forceMobileTouchControls;

        private Canvas canvas;
        private DreamWorldOpeningView openingView;
        private DreamWorldInputAdapter inputAdapter;

        private GameObject dialoguePanel;
        private RectTransform dialoguePanelRect;
        private Text speakerText;
        private Text dialogueText;
        private Image tapCueIcon;

        private GameObject toastPanel;
        private Text toastText;
        private float toastRemaining;

        private Text sectionTitleText;
        private Text modeBadgeText;
        private GameObject gameOverPanel;
        private Text gameOverTitle;
        private GameObject touchControlsRoot;

        private int lastTutorialTier = -1;
        private int lastSectionIndex = -1;
        private string lastDialogueKey;

        public void BindInput(DreamWorldInputAdapter adapter)
        {
            inputAdapter = adapter;
        }

        public void EnsureBuilt()
        {
            if (canvas != null)
            {
                return;
            }

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            gameObject.AddComponent<GraphicRaycaster>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            openingView = new DreamWorldOpeningView(transform);
            BuildTopBar(font);
            BuildDialoguePanel(font);
            BuildToastPanel(font);
            BuildGameOverPanel(font);
            BuildMobileTouchControls(font);
        }

        public void UpdateHud(DreamWorldSimulation sim, float dt)
        {
            EnsureBuilt();
            if (sim == null)
            {
                return;
            }

            EnforceTypographyFloor();

            if (toastRemaining > 0f)
            {
                toastRemaining = Mathf.Max(0f, toastRemaining - dt);
                toastPanel.SetActive(toastRemaining > 0f);
            }

            if (modeBadgeText != null)
            {
                modeBadgeText.text = sim.EasyMode ? "MODO FÁCIL (F2)" : "MODO NORMAL (F2)";
            }

            int secIdx = sim.SectionIndex;
            if (secIdx != lastSectionIndex && secIdx >= 0 && secIdx < sim.Layout.Sections.Count)
            {
                lastSectionIndex = secIdx;
                sectionTitleText.text = sim.Layout.Sections[secIdx].Title;
            }

            openingView.Update(sim);
            bool showGameHud = sim.Phase != DreamWorldPhase.Opening;
            sectionTitleText.gameObject.SetActive(showGameHud);
            modeBadgeText.gameObject.SetActive(showGameHud);
            if (touchControlsRoot != null)
            {
                bool showTouch = showGameHud && (Application.isMobilePlatform || forceMobileTouchControls);
                touchControlsRoot.SetActive(showTouch);
            }

            UpdateOpeningDialogue(sim);
            UpdateContextualTutorials(sim);

            bool showGameOver = sim.Phase == DreamWorldPhase.GameOver || sim.Phase == DreamWorldPhase.Finished;
            gameOverPanel.SetActive(showGameOver);
            if (sim.Phase == DreamWorldPhase.GameOver)
            {
                gameOverTitle.text = "O SONHO SE DESFEZ\nPressione ESPAÇO ou R para tentar do último checkpoint";
            }
            else if (sim.Phase == DreamWorldPhase.Finished)
            {
                gameOverTitle.text = "O VENTO CESSOU...\nYuna cai nas profundezas do sonho (Capítulo 2 — Parte 3)";
            }
        }

        public void ShowToast(string message, float duration = 4.2f)
        {
            EnsureBuilt();
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            toastText.text = message;
            toastRemaining = duration;
            toastPanel.SetActive(true);
        }

        private void UpdateOpeningDialogue(DreamWorldSimulation sim)
        {
            if (sim.Phase != DreamWorldPhase.Opening || sim.Opening.Current == null || !sim.Opening.Current.HasDialogue)
            {
                dialoguePanel.SetActive(false);
                lastDialogueKey = null;
                return;
            }

            DreamWorldBeat beat = sim.Opening.Current;
            dialoguePanel.SetActive(true);

            string speaker = beat.Speaker.ToUpperInvariant();
            string body = beat.Text;
            string key = speaker + "|" + body;
            if (!string.Equals(key, lastDialogueKey, StringComparison.Ordinal))
            {
                lastDialogueKey = key;
                speakerText.text = speaker;
                dialogueText.text = body;
                ResizeDialoguePanelToContent();
            }

            if (tapCueIcon != null)
            {
                tapCueIcon.gameObject.SetActive(sim.Opening.CanAdvance);
            }
        }

        private void ResizeDialoguePanelToContent()
        {
            if (dialoguePanelRect == null || speakerText == null || dialogueText == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            const float padTop = 20f;
            const float padBottom = 22f;
            const float speakerBodyGap = 8f;

            float speakerH = Mathf.Max(speakerText.fontSize * 1.25f, speakerText.preferredHeight);
            float bodyH = Mathf.Max(dialogueText.fontSize * 1.30f, dialogueText.preferredHeight);
            float totalH = padTop + speakerH + speakerBodyGap + bodyH + padBottom;

            dialoguePanelRect.sizeDelta = new Vector2(dialoguePanelRect.sizeDelta.x, Mathf.Ceil(totalH));

            RectTransform speakerRt = speakerText.rectTransform;
            speakerRt.anchoredPosition = new Vector2(34f, -padTop);
            speakerRt.sizeDelta = new Vector2(-92f, speakerH);

            RectTransform bodyRt = dialogueText.rectTransform;
            bodyRt.anchoredPosition = new Vector2(34f, -(padTop + speakerH + speakerBodyGap));
            bodyRt.sizeDelta = new Vector2(-92f, bodyH);
        }

        private void EnforceTypographyFloor()
        {
            float scale = ComputeEffectiveCanvasScale();
            int floorPx = Mathf.CeilToInt(DialogueTypographyPolicy.AbsoluteMinLogicalPx / Mathf.Max(0.15f, scale));

            ApplyMinFont(sectionTitleText, 28, floorPx);
            ApplyMinFont(modeBadgeText, 22, floorPx);
            ApplyMinFont(speakerText, 24, floorPx);
            ApplyMinFont(dialogueText, 30, floorPx);
            ApplyMinFont(toastText, 26, floorPx);
            ApplyMinFont(gameOverTitle, 32, floorPx);
        }

        private float ComputeEffectiveCanvasScale()
        {
            if (canvas != null && canvas.scaleFactor > 0.05f)
            {
                return canvas.scaleFactor;
            }

            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            float logW = Mathf.Log(w / ReferenceWidth, 2f);
            float logH = Mathf.Log(h / ReferenceHeight, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(logW, logH, MatchWidthOrHeight));
        }

        private static void ApplyMinFont(Text text, int preferredSize, int floorPx)
        {
            if (text == null)
            {
                return;
            }

            int target = Mathf.Max(preferredSize, floorPx);
            if (text.fontSize != target)
            {
                text.fontSize = target;
            }
        }

        private void UpdateContextualTutorials(DreamWorldSimulation sim)
        {
            if (sim.Phase == DreamWorldPhase.Opening)
            {
                return;
            }

            if (lastTutorialTier < 0 && sim.X >= 280f)
            {
                lastTutorialTier = 0;
                ShowToast("O jardim cresceu por dentro do sono.\nUma folha podia esconder a lua.", 4.5f);
            }
            else if (lastTutorialTier < 1 && sim.X >= 410f)
            {
                lastTutorialTier = 1;
                ShowToast("Ao tocar as gramas, Yuna se agarra.\nW/S ou ▲/▼ escala; ESPAÇO salta.", 5.0f);
            }
            else if (lastTutorialTier < 2 && sim.X >= 13900f)
            {
                lastTutorialTier = 2;
                ShowToast("Suba no lombo do besouro e espere o voo.\nSalte quando o próximo apoio estiver perto.", 5.0f);
            }
        }

        private void BuildTopBar(Font font)
        {
            sectionTitleText = CreateText(
                transform,
                "SectionTitle",
                font,
                28,
                TextAnchor.UpperLeft,
                new Color(0.84f, 0.93f, 1f, 0.92f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(44f, -32f),
                new Vector2(760f, 48f));

            modeBadgeText = CreateText(
                transform,
                "ModeBadge",
                font,
                22,
                TextAnchor.UpperRight,
                new Color(0.72f, 0.86f, 0.98f, 0.85f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-44f, -34f),
                new Vector2(400f, 44f));
        }

        private void BuildDialoguePanel(Font font)
        {
            dialoguePanel = CreatePanel(
                transform,
                "OpeningDialoguePanel",
                new Color(0.05f, 0.08f, 0.16f, 0.86f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 84f),
                new Vector2(1180f, 128f));
            dialoguePanelRect = dialoguePanel.GetComponent<RectTransform>();

            // Area de avanco clicavel/tocavel preservando interacao sem texto de instrucao (§11).
            Image panelImg = dialoguePanel.GetComponent<Image>();
            panelImg.raycastTarget = true;
            var btn = dialoguePanel.AddComponent<Button>();
            btn.targetGraphic = panelImg;
            btn.onClick.AddListener(() => inputAdapter?.TriggerTouchAdvance());

            speakerText = CreateText(
                dialoguePanel.transform,
                "Speaker",
                font,
                24,
                TextAnchor.UpperLeft,
                new Color(0.62f, 0.86f, 1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(34f, -20f),
                new Vector2(-92f, 34f));
            speakerText.fontStyle = FontStyle.Bold;
            speakerText.rectTransform.pivot = new Vector2(0f, 1f);

            dialogueText = CreateText(
                dialoguePanel.transform,
                "Body",
                font,
                30,
                TextAnchor.UpperLeft,
                new Color(0.95f, 0.97f, 1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(34f, -62f),
                new Vector2(-92f, 64f));
            dialogueText.rectTransform.pivot = new Vector2(0f, 1f);
            dialogueText.lineSpacing = 1.08f;

            // Contrato permanente §11: apenas icone discreto no canto (raycastTarget = false).
            tapCueIcon = HudTheme.EnsureCornerTapCue(
                dialoguePanel.transform,
                24f,
                18f,
                14f,
                new Color(0.72f, 0.88f, 1f, 0.88f));

            dialoguePanel.SetActive(false);
        }

        private void BuildToastPanel(Font font)
        {
            toastPanel = CreatePanel(
                transform,
                "ToastPanel",
                new Color(0.06f, 0.11f, 0.22f, 0.82f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -110f),
                new Vector2(960f, 94f));

            toastText = CreateText(
                toastPanel.transform,
                "ToastText",
                font,
                26,
                TextAnchor.MiddleCenter,
                new Color(0.90f, 0.96f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-40f, -16f));

            toastPanel.SetActive(false);
        }

        private void BuildGameOverPanel(Font font)
        {
            gameOverPanel = CreatePanel(
                transform,
                "GameOverPanel",
                new Color(0.03f, 0.05f, 0.12f, 0.88f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(980f, 220f));

            gameOverTitle = CreateText(
                gameOverPanel.transform,
                "GameOverTitle",
                font,
                32,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.96f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-48f, -32f));

            gameOverPanel.SetActive(false);
        }

        private void BuildMobileTouchControls(Font font)
        {
            var rootGo = new GameObject("DreamWorld_TouchControls", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            touchControlsRoot = rootGo;

            CreateTouchHoldButton(rootGo.transform, "Touch_Left", "◀", font,
                new Vector2(0f, 0f), new Vector2(48f, 52f), new Vector2(126f, 126f),
                held => inputAdapter?.SetTouchLeft(held));
            CreateTouchHoldButton(rootGo.transform, "Touch_Right", "▶", font,
                new Vector2(0f, 0f), new Vector2(194f, 52f), new Vector2(126f, 126f),
                held => inputAdapter?.SetTouchRight(held));
            CreateTouchHoldButton(rootGo.transform, "Touch_Up", "▲", font,
                new Vector2(0f, 0f), new Vector2(121f, 194f), new Vector2(118f, 118f),
                held => inputAdapter?.SetTouchUp(held));
            CreateTouchHoldButton(rootGo.transform, "Touch_Down", "▼", font,
                new Vector2(0f, 0f), new Vector2(121f, 326f), new Vector2(118f, 118f),
                held => inputAdapter?.SetTouchDown(held));

            CreateTouchHoldButton(rootGo.transform, "Touch_Jump", "PULAR", font,
                new Vector2(1f, 0f), new Vector2(-190f, 64f), new Vector2(150f, 150f),
                held =>
                {
                    if (held)
                    {
                        inputAdapter?.TriggerTouchJump();
                    }
                });

            touchControlsRoot.SetActive(false);
        }

        private static void CreateTouchHoldButton(
            Transform parent,
            string name,
            string label,
            Font font,
            Vector2 anchor,
            Vector2 anchoredPos,
            Vector2 size,
            Action<bool> onStateChanged)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TouchHoldButton));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.08f, 0.16f, 0.28f, 0.58f);
            img.raycastTarget = true;

            var hold = go.GetComponent<TouchHoldButton>();
            hold.Bind(onStateChanged);

            Text txt = CreateText(
                go.transform,
                "Label",
                font,
                32,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.97f, 1f, 0.95f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            txt.fontStyle = FontStyle.Bold;
            txt.text = label;
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return text;
        }

        private sealed class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            private Action<bool> callback;

            public void Bind(Action<bool> onStateChanged)
            {
                callback = onStateChanged;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                callback?.Invoke(true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                callback?.Invoke(false);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                callback?.Invoke(false);
            }

            private void OnDisable()
            {
                callback?.Invoke(false);
            }
        }
    }
}
