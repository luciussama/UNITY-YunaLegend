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
        private DreamWorldNightmareCinematicView nightmareCinematicView;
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
        private DreamWorldVirtualDPad virtualDPad;
        private RectTransform jumpButtonRect;
        private Text jumpButtonLabel;

        private int lastTutorialTier = -1;
        private int lastSectionIndex = -1;
        private string lastDialogueKey;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea;
        private ScreenOrientation lastOrientation;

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
            Font font = HudTheme.DefaultFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            openingView = new DreamWorldOpeningView(transform);
            nightmareCinematicView = new DreamWorldNightmareCinematicView(transform);
            BuildTopBar(font);
            BuildDialoguePanel(font);
            BuildToastPanel(font);
            BuildGameOverPanel(font);
            BuildMobileTouchControls(font);
            RefreshResponsiveLayout(force: true);
        }

        public void UpdateHud(DreamWorldSimulation sim, float dt)
        {
            EnsureBuilt();
            if (sim == null)
            {
                return;
            }

            EnforceTypographyFloor();
            bool viewportChanged = RefreshResponsiveLayout(force: false);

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
            if ((sim.IsInCockroachZone || sim.Phase == DreamWorldPhase.CockroachAttack) && sectionTitleText != null)
            {
                lastSectionIndex = secIdx;
                if (sim.Phase == DreamWorldPhase.CockroachAttack)
                {
                    sectionTitleText.text = "A BARATA ENCONTROU YUNA!";
                }
                else if (sim.CockroachDetectionLevel > 0.05f)
                {
                    int alertPct = Mathf.RoundToInt(sim.CockroachDetectionLevel * 100f);
                    sectionTitleText.text = $"CUIDADO! HOLOFOTE ({alertPct}%)";
                }
                else if (sim.IsSubmergedInMud)
                {
                    int breathPct = Mathf.RoundToInt(sim.MudBreathNormalized * 100f);
                    sectionTitleText.text = $"Mergulhada na lama — Fôlego {breathPct}%";
                }
                else if (sim.IsHiddenBehindRock)
                {
                    sectionTitleText.text = "Escondida atrás da pedra";
                }
                else if (sim.ActiveMudPoolIndex >= 0)
                {
                    sectionTitleText.text = "Poça de lama — segure S / ↓ para mergulhar";
                }
                else if (secIdx >= 0 && secIdx < sim.Layout.Sections.Count)
                {
                    sectionTitleText.text = sim.Layout.Sections[secIdx].Title;
                }
            }
            else if (secIdx != lastSectionIndex && secIdx >= 0 && secIdx < sim.Layout.Sections.Count)
            {
                lastSectionIndex = secIdx;
                sectionTitleText.text = sim.Layout.Sections[secIdx].Title;
            }

            openingView.Update(sim);
            nightmareCinematicView.Update(sim);
            bool cockroachStrikeGameOver = (sim.Phase == DreamWorldPhase.CockroachAttack && sim.CockroachStrikeCount > 0)
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f);
            bool inCinematic = sim.Phase == DreamWorldPhase.Opening
                || sim.IsInNightmareCinematic
                || sim.Phase == DreamWorldPhase.Finished;
            bool showGameHud = !inCinematic && !cockroachStrikeGameOver;
            sectionTitleText.gameObject.SetActive(showGameHud);
            modeBadgeText.gameObject.SetActive(showGameHud);
            if (touchControlsRoot != null)
            {
                bool showTouch = showGameHud && (Application.isMobilePlatform || forceMobileTouchControls);
                touchControlsRoot.SetActive(showTouch);
            }

            UpdateOpeningDialogue(sim, viewportChanged);
            UpdateContextualTutorials(sim);

            bool showGameOver = sim.Phase == DreamWorldPhase.GameOver
                || sim.Phase == DreamWorldPhase.Finished
                || cockroachStrikeGameOver;
            gameOverPanel.SetActive(showGameOver);
            if (cockroachStrikeGameOver)
            {
                toastRemaining = 0f;
                if (toastPanel != null)
                {
                    toastPanel.SetActive(false);
                }

                var panelBg = gameOverPanel.GetComponent<Image>();
                if (panelBg != null)
                {
                    panelBg.color = new Color(0.10f, 0.02f, 0.03f, 0.78f);
                }

                gameOverTitle.text = "GAME OVER\nA barata alcançou Yuna...\nPressione ESPAÇO ou R para tentar do último checkpoint";
            }
            else if (sim.Phase == DreamWorldPhase.GameOver)
            {
                var panelBg = gameOverPanel.GetComponent<Image>();
                if (panelBg != null)
                {
                    panelBg.color = new Color(0.03f, 0.05f, 0.12f, 0.88f);
                }

                gameOverTitle.text = "O SONHO SE DESFEZ\nPressione ESPAÇO ou R para tentar do último checkpoint";
            }
            else if (sim.Phase == DreamWorldPhase.Finished)
            {
                var panelBg = gameOverPanel.GetComponent<Image>();
                if (panelBg != null)
                {
                    panelBg.color = new Color(0.05f, 0.12f, 0.22f, 0.84f);
                }

                gameOverTitle.text = "ERA APENAS UM SONHO...\nYuna acordou segura no piquenique ao lado de Nanda";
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

        private void UpdateOpeningDialogue(DreamWorldSimulation sim, bool viewportChanged)
        {
            DreamWorldBeat beat = null;
            bool canAdvance = false;
            if (sim.Phase == DreamWorldPhase.Opening)
            {
                beat = sim.Opening.Current;
                canAdvance = sim.Opening.CanAdvance;
            }
            else if (sim.Phase == DreamWorldPhase.NightmareIntro)
            {
                beat = sim.NightmareIntro.Current;
                canAdvance = sim.NightmareIntro.CanAdvance;
            }
            else if (sim.IsNightmareWakeDialogueVisible)
            {
                DreamWorldNightmareWakeTimeline.Beat wakeBeat = sim.NightmareWake.CurrentBeat;
                bool canAdvanceWake = sim.NightmareWake.BeatIndex > 0
                    || sim.NightmareWake.BeatElapsed >= DreamWorldNightmareWakeTimeline.MandatoryScreamHoldSeconds;
                ApplyDialogueContent(wakeBeat.Voice, wakeBeat.Text, canAdvanceWake, viewportChanged);
                return;
            }

            if (beat == null || !beat.HasDialogue)
            {
                dialoguePanel.SetActive(false);
                lastDialogueKey = null;
                return;
            }

            ApplyDialogueContent(beat.Voice, beat.Text, canAdvance, viewportChanged);
        }

        private void ApplyDialogueContent(
            YunaLegend.Dialogue.Core.DialogueVoice voice,
            string body,
            bool canAdvance,
            bool viewportChanged)
        {
            bool wasHidden = !dialoguePanel.activeSelf;
            dialoguePanel.SetActive(true);

            string speaker = YunaLegend.Dialogue.Core.DialogueVoicePolicy.GetDisplayName(voice);
            string key = speaker + "|" + body;
            if (wasHidden || viewportChanged || !string.Equals(key, lastDialogueKey, StringComparison.Ordinal))
            {
                lastDialogueKey = key;
                speakerText.text = speaker;
                speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
                dialogueText.text = body;
                ResizeDialoguePanelToContent();
            }

            if (tapCueIcon != null)
            {
                tapCueIcon.gameObject.SetActive(canAdvance);
            }
        }

        private bool RefreshResponsiveLayout(bool force)
        {
            int w = Screen.width;
            int h = Screen.height;
            Rect safe = Screen.safeArea;
            ScreenOrientation orientation = Screen.orientation;

            if (!force
                && w == lastScreenWidth
                && h == lastScreenHeight
                && safe == lastSafeArea
                && orientation == lastOrientation)
            {
                return false;
            }

            lastScreenWidth = w;
            lastScreenHeight = h;
            lastSafeArea = safe;
            lastOrientation = orientation;

            LayoutTouchControls();
            LayoutTopBar();
            return true;
        }

        private void GetSafeAreaCanvasMetrics(
            out float canvasW,
            out float canvasH,
            out float safeLeft,
            out float safeRight,
            out float safeBottom,
            out float safeTop)
        {
            RectTransform canvasRt = canvas != null ? (RectTransform)canvas.transform : null;
            canvasW = canvasRt != null && canvasRt.rect.width > 1f ? canvasRt.rect.width : ReferenceWidth;
            canvasH = canvasRt != null && canvasRt.rect.height > 1f ? canvasRt.rect.height : ReferenceHeight;

            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            Rect safe = Screen.safeArea;
            if (safe.width <= 1f || safe.height <= 1f)
            {
                safe = new Rect(0f, 0f, sw, sh);
            }

            safeLeft = (safe.xMin / sw) * canvasW;
            safeRight = ((sw - safe.xMax) / sw) * canvasW;
            safeBottom = (safe.yMin / sh) * canvasH;
            safeTop = ((sh - safe.yMax) / sh) * canvasH;
        }

        private void LayoutTopBar()
        {
            GetSafeAreaCanvasMetrics(out float canvasW, out _, out float safeLeft, out float safeRight, out _, out float safeTop);
            float padX = Mathf.Max(24f, canvasW * 0.025f);
            float padTop = safeTop + 20f;
            float usableW = Mathf.Max(200f, canvasW - safeLeft - safeRight - padX * 2f);

            if (sectionTitleText != null)
            {
                RectTransform rt = sectionTitleText.rectTransform;
                rt.anchoredPosition = new Vector2(safeLeft + padX, -padTop);
                rt.sizeDelta = new Vector2(usableW * 0.58f, 48f);
            }

            if (modeBadgeText != null)
            {
                RectTransform rt = modeBadgeText.rectTransform;
                rt.anchoredPosition = new Vector2(-(safeRight + padX), -padTop);
                rt.sizeDelta = new Vector2(usableW * 0.42f, 48f);
            }
        }

        private void LayoutTouchControls()
        {
            if (virtualDPad == null || jumpButtonRect == null)
            {
                return;
            }

            GetSafeAreaCanvasMetrics(out float canvasW, out float canvasH, out float safeLeft, out float safeRight, out float safeBottom, out float safeTop);
            float safeW = Mathf.Max(240f, canvasW - safeLeft - safeRight);
            float safeH = Mathf.Max(240f, canvasH - safeBottom - safeTop);
            float shortSide = Mathf.Min(safeW, safeH);
            bool isPortrait = canvasH > canvasW;

            // D-Pad amplo (+43% conforme feedback de QA mobile: ~57% do lado menor em retrato, ~60% em paisagem)
            // + zona de toque proporcionalmente expandida cobrindo toda a borda esquerda/inferior e halo superior/direito.
            float maxDpadForViewport = isPortrait ? (safeW * 0.56f) : (safeH * 0.62f);
            float dpadSize = Mathf.Clamp(shortSide * (isPortrait ? 0.57f : 0.60f), 425f, Mathf.Max(425f, Mathf.Min(780f, maxDpadForViewport)));
            float marginX = Mathf.Max(22f, safeW * 0.026f);
            float marginBottom = Mathf.Max(24f, safeH * 0.026f);

            Vector2 dpadPos = new Vector2(
                safeLeft + marginX + dpadSize * 0.5f,
                safeBottom + marginBottom + dpadSize * 0.5f);

            float visualRightEdge = dpadPos.x + dpadSize * 0.5f;
            float maxHitRightEdge = canvasW * 0.58f;
            float extraLeft = Mathf.Max(0f, dpadPos.x - dpadSize * 0.5f);
            float extraBottom = Mathf.Max(0f, dpadPos.y - dpadSize * 0.5f);
            float extraRight = Mathf.Clamp(dpadSize * 0.36f, 0f, Mathf.Max(0f, maxHitRightEdge - visualRightEdge));
            float extraTop = dpadSize * 0.38f;
            virtualDPad.ApplySizing(dpadSize, dpadPos, new Vector4(extraLeft, extraBottom, extraRight, extraTop));

            float jumpSize = Mathf.Clamp(shortSide * (isPortrait ? 0.25f : 0.27f), 190f, 340f);
            jumpButtonRect.anchoredPosition = new Vector2(
                -(safeRight + marginX + jumpSize * 0.5f),
                safeBottom + marginBottom + dpadSize * 0.5f);
            jumpButtonRect.sizeDelta = new Vector2(jumpSize, jumpSize);

            Image jumpImg = jumpButtonRect.GetComponent<Image>();
            if (jumpImg != null)
            {
                float jumpPad = jumpSize * 0.26f;
                jumpImg.raycastPadding = new Vector4(
                    -jumpPad,
                    -(safeBottom + marginBottom),
                    -(safeRight + marginX),
                    -jumpPad);
            }

            if (jumpButtonLabel != null)
            {
                jumpButtonLabel.fontSize = Mathf.Max(28, Mathf.RoundToInt(jumpSize * 0.19f));
            }
        }

        private void ResizeDialoguePanelToContent()
        {
            if (dialoguePanelRect == null || speakerText == null || dialogueText == null)
            {
                return;
            }

            GetSafeAreaCanvasMetrics(out float canvasW, out float canvasH, out float safeLeft, out float safeRight, out float safeBottom, out float safeTop);
            float safeW = Mathf.Max(260f, canvasW - safeLeft - safeRight);
            bool isPortrait = canvasH > canvasW;

            // 1. Primeiro resolve a largura util dentro da area segura (com margens laterais).
            float sideMargin = isPortrait ? Mathf.Max(22f, safeW * 0.035f) : Mathf.Max(44f, safeW * 0.055f);
            float panelWidth = Mathf.Clamp(safeW - sideMargin * 2f, 260f, 1180f);
            float padLeft = isPortrait ? 28f : 34f;
            float padRight = isPortrait ? 64f : 76f;
            float padTop = 18f;
            float padBottom = 20f;
            float speakerBodyGap = 8f;

            dialoguePanelRect.anchorMin = new Vector2(0.5f, 0f);
            dialoguePanelRect.anchorMax = new Vector2(0.5f, 0f);
            dialoguePanelRect.pivot = new Vector2(0.5f, 0f);
            dialoguePanelRect.sizeDelta = new Vector2(panelWidth, dialoguePanelRect.sizeDelta.y);

            RectTransform speakerRt = speakerText.rectTransform;
            speakerRt.anchorMin = new Vector2(0f, 1f);
            speakerRt.anchorMax = new Vector2(1f, 1f);
            speakerRt.pivot = new Vector2(0f, 1f);
            speakerRt.anchoredPosition = new Vector2(padLeft, -padTop);
            speakerRt.sizeDelta = new Vector2(-(padLeft + padRight), 40f);

            RectTransform bodyRt = dialogueText.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0f, 1f);
            bodyRt.anchoredPosition = new Vector2(padLeft, -(padTop + 40f));
            bodyRt.sizeDelta = new Vector2(-(padLeft + padRight), 80f);

            // 2. Depois mede a quebra de linha e altura real do conteudo renderizado.
            //    Quando o narrador e implicito (speaker vazio), colapsa a linha de nome sem deixar espaco residual.
            Canvas.ForceUpdateCanvases();
            bool hasSpeaker = !string.IsNullOrEmpty(speakerText.text);
            speakerText.gameObject.SetActive(hasSpeaker);
            float speakerH = hasSpeaker ? Mathf.Max(speakerText.fontSize * 1.25f, speakerText.preferredHeight) : 0f;
            float gap = hasSpeaker ? speakerBodyGap : 0f;
            float bodyH = Mathf.Max(dialogueText.fontSize * 1.32f, dialogueText.preferredHeight);
            float totalH = Mathf.Ceil(padTop + speakerH + gap + bodyH + padBottom);

            dialoguePanelRect.sizeDelta = new Vector2(panelWidth, totalH);
            speakerRt.sizeDelta = new Vector2(-(padLeft + padRight), speakerH);
            bodyRt.anchoredPosition = new Vector2(padLeft, -(padTop + speakerH + gap));
            bodyRt.sizeDelta = new Vector2(-(padLeft + padRight), bodyH);

            // 3. Posiciona junto a borda inferior da ilustracao em retrato (eliminando a faixa preta vazia)
            //    ou acima da area segura inferior em paisagem, sempre preservando os rostos visiveis.
            float centerOffsetX = (safeLeft - safeRight) * 0.5f;
            float targetBottomY = safeBottom + (isPortrait ? 24f : 36f);
            if (isPortrait && TryGetIllustrationBottomInCanvas(canvasH, out float illustrationBottomY))
            {
                float belowIllustrationY = illustrationBottomY - totalH - 18f;
                if (belowIllustrationY >= safeBottom + 16f)
                {
                    targetBottomY = belowIllustrationY;
                }
            }

            dialoguePanelRect.anchoredPosition = new Vector2(centerOffsetX, targetBottomY);
        }

        private bool TryGetIllustrationBottomInCanvas(float canvasH, out float bottomFromCanvasBottom)
        {
            bottomFromCanvasBottom = 0f;
            if (openingView == null || openingView.IllustrationRect == null || canvas == null)
            {
                return false;
            }

            RectTransform illust = openingView.IllustrationRect;
            RectTransform canvasRt = (RectTransform)canvas.transform;
            if (illust.rect.height <= 1f || canvasRt.rect.height <= 1f)
            {
                return false;
            }

            Vector3[] corners = new Vector3[4];
            illust.GetWorldCorners(corners);
            Vector3 localBottom = canvasRt.InverseTransformPoint(corners[0]);
            bottomFromCanvasBottom = localBottom.y + canvasH * 0.5f;
            return true;
        }

        private void EnforceTypographyFloor()
        {
            float scale = ComputeEffectiveCanvasScale();
            int floorPx = Mathf.CeilToInt(DialogueTypographyPolicy.AbsoluteMinLogicalPx / Mathf.Max(0.15f, scale));

            ApplyMinFont(sectionTitleText, 28, floorPx);
            ApplyMinFont(modeBadgeText, 22, floorPx);
            ApplyMinFont(speakerText, 26, floorPx);
            ApplyMinFont(dialogueText, 30, floorPx);
            ApplyMinFont(toastText, 26, floorPx);
            ApplyMinFont(gameOverTitle, 32, floorPx);
            ApplyMinFont(jumpButtonLabel, 28, floorPx);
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
            if (sim.Phase == DreamWorldPhase.Opening || sim.IsInNightmareCinematic)
            {
                if (toastPanel != null && sim.IsInNightmareCinematic)
                {
                    toastPanel.SetActive(false);
                }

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

            virtualDPad = DreamWorldVirtualDPad.Create(rootGo.transform);
            virtualDPad.Bind(axis => inputAdapter?.SetTouchAxis(axis));

            var jumpGo = new GameObject("Touch_Jump", typeof(RectTransform), typeof(Image), typeof(DreamWorldJumpTouchButton));
            jumpGo.transform.SetParent(rootGo.transform, false);
            jumpButtonRect = jumpGo.GetComponent<RectTransform>();
            jumpButtonRect.anchorMin = new Vector2(1f, 0f);
            jumpButtonRect.anchorMax = new Vector2(1f, 0f);
            jumpButtonRect.pivot = new Vector2(0.5f, 0.5f);
            jumpButtonRect.anchoredPosition = new Vector2(-140f, 160f);
            jumpButtonRect.sizeDelta = new Vector2(160f, 160f);

            var jumpImg = jumpGo.GetComponent<Image>();
            jumpImg.sprite = CreateJumpButtonSprite(160);
            jumpImg.raycastTarget = true;

            var jumpBtn = jumpGo.GetComponent<DreamWorldJumpTouchButton>();
            jumpBtn.Configure(jumpImg, () => inputAdapter?.TriggerTouchJump());

            jumpButtonLabel = CreateText(
                jumpGo.transform,
                "Label",
                font,
                28,
                TextAnchor.MiddleCenter,
                new Color(0.96f, 0.98f, 1f, 0.98f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            jumpButtonLabel.fontStyle = FontStyle.Bold;
            jumpButtonLabel.text = "PULAR";
            var jumpShadow = jumpButtonLabel.gameObject.AddComponent<Shadow>();
            jumpShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            jumpShadow.effectDistance = new Vector2(1.5f, -1.5f);

            touchControlsRoot.SetActive(false);
        }

        private static Sprite CreateJumpButtonSprite(int size)
        {
            int s = Mathf.Max(64, size);
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (s - 1) * 0.5f;
            float invHalf = 1f / half;
            var pixels = new Color32[s * s];
            Color fill = new Color(1f, 1f, 1f, 0.94f);
            Color rim = new Color(0.84f, 0.95f, 1f, 1f);

            for (int y = 0; y < s; y++)
            {
                float dy = (y - half) * invHalf;
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) * invHalf;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.99f)
                    {
                        pixels[y * s + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float edgeAlpha = 1f - Mathf.SmoothStep(0.95f, 0.99f, r);
                    float rimMask = Mathf.SmoothStep(0.86f, 0.91f, r);
                    Color col = Color.Lerp(fill, rim, rimMask);
                    col.a *= edgeAlpha;
                    pixels[y * s + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 100f);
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
    }
}
