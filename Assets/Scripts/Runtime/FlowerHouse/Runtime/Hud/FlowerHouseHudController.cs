using UnityEngine;
using UnityEngine.UI;
using YunaLegend.City.Core;
using YunaLegend.Dialogue.Core;
using YunaLegend.Presentation;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// UI presentation for "A Casa de Flores":
    /// 1) Opening dialogue box reusing the exact lines of CityFlowerHouseCinematic (AGENTS.md §10/§11/§12:
    ///    >= 14px logical typography, implicit Narrator with collapsed header, no advancement text, subtle corner cue).
    /// 2) Floating Fairy Call speech bubble anchored over Nanda whenever she calls Yuna:
    ///    "Tudo bem, Yuna, as flores são lindas, mas vamos, senão você não chega ao teatro a tempo."
    /// </summary>
    public sealed class FlowerHouseHudController
    {
        public const string FairyCallLine =
            "Tudo bem, Yuna, as flores são lindas, mas vamos, senão você não chega ao teatro a tempo.";

        public const string ExitBlockedLine = "Ainda há flores dormindo…";

        private const float BubbleDurationSeconds = 2.6f;
        private const float GirlBubbleDurationSeconds = 2.8f;

        private readonly Canvas _canvas;
        private readonly RectTransform _canvasRect;
        private readonly GameObject _dialogueBox;
        private readonly Text _subtitleText;
        private readonly Text _speakerText;
        private readonly Text _bodyText;
        private readonly Button _advanceButton;

        private readonly RectTransform _bubbleRect;
        private readonly CanvasGroup _bubbleGroup;
        private readonly Text _bubbleText;
        private readonly RectTransform _girlBubbleRect;
        private readonly CanvasGroup _girlBubbleGroup;
        private readonly Text _girlBubbleText;
        private readonly RectTransform _counterRect;
        private readonly Text _counterText;
        private readonly Image _fadeOverlay;
        private readonly GameObject _touchControlsRoot;
        private float _bubbleTimer;
        private float _bubbleDuration = BubbleDurationSeconds;
        private float _girlBubbleTimer;
        private float _counterPopTimer;
        private int _awakenedShown = -1;
        private bool _advanceClicked;
        private Vector2 _touchMove;
        private bool _touchCallQueued;

        // Estado visual do cooldown do chamado (refinamento 2026-12-20:
        // 9 s no Normal após um acerto). Alimentado por
        // SetCallCooldownRemaining/TickBubble.
        private Button _callButton;
        private Image _callButtonImage;
        private Text _callLabel;
        private Image _callCooldownFill;
        private float _callCooldownRemaining;
        private float _callCooldownTotal;
        private bool _callBeatWindowActive;
        private bool _callButtonCooling;

        public FlowerHouseHudController(Transform parent)
        {
            var canvasGo = new GameObject("FlowerHouseHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 18);

            // --- 1. Opening Dialogue Box (bottom-centered, content-sized, AGENTS.md §11 & §12) ---
            _dialogueBox = new GameObject("OpeningDialogueBox", typeof(RectTransform), typeof(Image), typeof(Button), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            _dialogueBox.transform.SetParent(canvasGo.transform, false);
            var boxRect = _dialogueBox.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0f);
            boxRect.anchorMax = new Vector2(0.5f, 0f);
            boxRect.pivot = new Vector2(0.5f, 0f);
            boxRect.anchoredPosition = new Vector2(0f, 26f);
            boxRect.sizeDelta = new Vector2(760f, 0f);

            var boxImg = _dialogueBox.GetComponent<Image>();
            boxImg.color = new Color(0.08f, 0.06f, 0.05f, 0.90f);
            var boxOutline = _dialogueBox.AddComponent<Outline>();
            boxOutline.effectColor = new Color(0.86f, 0.74f, 0.48f, 0.55f);
            boxOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var vlg = _dialogueBox.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(26, 36, 16, 18);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = _dialogueBox.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _advanceButton = _dialogueBox.GetComponent<Button>();
            _advanceButton.transition = Selectable.Transition.None;
            _advanceButton.onClick.AddListener(() => _advanceClicked = true);

            _subtitleText = CreateText("ChapterSubtitle", _dialogueBox.transform, font, 16, FontStyle.Bold,
                new Color(0.88f, 0.78f, 0.56f), TextAnchor.MiddleLeft);
            _speakerText = CreateText("SpeakerName", _dialogueBox.transform, font, 20, FontStyle.Bold,
                new Color(1.0f, 0.88f, 0.58f), TextAnchor.MiddleLeft);
            _bodyText = CreateText("DialogueBody", _dialogueBox.transform, font, 21, FontStyle.Normal,
                new Color(0.96f, 0.93f, 0.87f), TextAnchor.MiddleLeft);
            _bodyText.lineSpacing = 1.18f;

            HudTheme.EnsureCornerTapCue(boxRect, 24f, 14f, 12f, new Color(0.65f, 0.90f, 1.0f, 0.85f));

            // --- 2. Floating Fairy Call Speech Bubble (non-blocking, follows Nanda on screen!) ---
            var bubbleGo = new GameObject("FairyCallSpeechBubble", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            bubbleGo.transform.SetParent(canvasGo.transform, false);
            _bubbleRect = bubbleGo.GetComponent<RectTransform>();
            _bubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
            _bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
            _bubbleRect.pivot = new Vector2(0.5f, 0f);
            _bubbleRect.sizeDelta = new Vector2(330f, 0f);

            var bubbleImg = bubbleGo.GetComponent<Image>();
            bubbleImg.color = new Color(0.10f, 0.16f, 0.26f, 0.92f);
            bubbleImg.raycastTarget = false;
            var bubbleOutline = bubbleGo.AddComponent<Outline>();
            bubbleOutline.effectColor = new Color(0.56f, 0.88f, 1.0f, 0.85f);
            bubbleOutline.effectDistance = new Vector2(1.8f, -1.8f);

            var bubbleVlg = bubbleGo.GetComponent<VerticalLayoutGroup>();
            bubbleVlg.padding = new RectOffset(18, 18, 12, 12);
            bubbleVlg.spacing = 4f;
            bubbleVlg.childControlWidth = true;
            bubbleVlg.childControlHeight = true;
            bubbleVlg.childForceExpandWidth = true;
            bubbleVlg.childForceExpandHeight = false;

            var bubbleCsf = bubbleGo.GetComponent<ContentSizeFitter>();
            bubbleCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bubbleName = CreateText("NandaLabel", bubbleGo.transform, font, 16, FontStyle.Bold,
                new Color(0.62f, 0.90f, 1.0f), TextAnchor.MiddleLeft);
            bubbleName.text = DialogueVoicePolicy.GetDisplayName(DialogueVoice.Nanda);

            _bubbleText = CreateText("NandaBubbleBody", bubbleGo.transform, font, 18, FontStyle.Normal,
                new Color(0.95f, 0.97f, 1.0f), TextAnchor.MiddleLeft);
            _bubbleText.text = FairyCallLine;
            _bubbleText.lineSpacing = 1.15f;

            _bubbleGroup = bubbleGo.GetComponent<CanvasGroup>();
            _bubbleGroup.alpha = 0f;
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.interactable = false;
            bubbleGo.SetActive(false);

            // --- 2b. Yuna's poetic comment bubble (ambient bark, non-blocking) ---
            // Mesmo padrão visual do balão da Nanda, em tom quente: comentários
            // curtos da Yuna ao pular de flor em flor (GirlCommented). Não é
            // diálogo — sem avanço, sem capturar entrada.
            var girlBubbleGo = new GameObject("YunaCommentBubble", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            girlBubbleGo.transform.SetParent(canvasGo.transform, false);
            _girlBubbleRect = girlBubbleGo.GetComponent<RectTransform>();
            _girlBubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
            _girlBubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
            _girlBubbleRect.pivot = new Vector2(0.5f, 0f);
            _girlBubbleRect.sizeDelta = new Vector2(300f, 0f);

            var girlBubbleImg = girlBubbleGo.GetComponent<Image>();
            girlBubbleImg.color = new Color(0.24f, 0.14f, 0.10f, 0.92f);
            girlBubbleImg.raycastTarget = false;
            var girlBubbleOutline = girlBubbleGo.AddComponent<Outline>();
            girlBubbleOutline.effectColor = new Color(1.0f, 0.80f, 0.62f, 0.85f);
            girlBubbleOutline.effectDistance = new Vector2(1.8f, -1.8f);

            var girlBubbleVlg = girlBubbleGo.GetComponent<VerticalLayoutGroup>();
            girlBubbleVlg.padding = new RectOffset(18, 18, 12, 12);
            girlBubbleVlg.spacing = 4f;
            girlBubbleVlg.childControlWidth = true;
            girlBubbleVlg.childControlHeight = true;
            girlBubbleVlg.childForceExpandWidth = true;
            girlBubbleVlg.childForceExpandHeight = false;

            var girlBubbleCsf = girlBubbleGo.GetComponent<ContentSizeFitter>();
            girlBubbleCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var girlBubbleName = CreateText("YunaLabel", girlBubbleGo.transform, font, 16, FontStyle.Bold,
                new Color(1.0f, 0.86f, 0.56f), TextAnchor.MiddleLeft);
            girlBubbleName.text = DialogueVoicePolicy.GetDisplayName(DialogueVoice.Yuna);

            _girlBubbleText = CreateText("YunaBubbleBody", girlBubbleGo.transform, font, 18, FontStyle.Normal,
                new Color(0.98f, 0.95f, 0.90f), TextAnchor.MiddleLeft);
            _girlBubbleText.lineSpacing = 1.15f;

            _girlBubbleGroup = girlBubbleGo.GetComponent<CanvasGroup>();
            _girlBubbleGroup.alpha = 0f;
            _girlBubbleGroup.blocksRaycasts = false;
            _girlBubbleGroup.interactable = false;
            girlBubbleGo.SetActive(false);

            // --- 2c. Awakened-flowers counter (discreet, top center) ---
            var counterGo = new GameObject("AwakenedFlowersCounter", typeof(RectTransform), typeof(Image));
            counterGo.transform.SetParent(canvasGo.transform, false);
            _counterRect = counterGo.GetComponent<RectTransform>();
            _counterRect.anchorMin = new Vector2(0.5f, 1f);
            _counterRect.anchorMax = new Vector2(0.5f, 1f);
            _counterRect.pivot = new Vector2(0.5f, 1f);
            _counterRect.anchoredPosition = new Vector2(0f, -18f);
            _counterRect.sizeDelta = new Vector2(312f, 44f);

            var counterImg = counterGo.GetComponent<Image>();
            counterImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f);
            counterImg.raycastTarget = false;
            var counterOutline = counterGo.AddComponent<Outline>();
            counterOutline.effectColor = new Color(0.86f, 0.74f, 0.48f, 0.45f);
            counterOutline.effectDistance = new Vector2(1.2f, -1.2f);

            _counterText = CreateText("AwakenedFlowersLabel", counterGo.transform, font, 16, FontStyle.Bold,
                new Color(0.96f, 0.93f, 0.87f), TextAnchor.MiddleCenter);
            var counterTextRect = _counterText.GetComponent<RectTransform>();
            counterTextRect.anchorMin = Vector2.zero;
            counterTextRect.anchorMax = Vector2.one;
            counterTextRect.offsetMin = new Vector2(8f, 4f);
            counterTextRect.offsetMax = new Vector2(-8f, -4f);

            // --- 3. Fullscreen night-blue fade curtain for smooth exit door transition ---
            var fadeGo = new GameObject("ExitFadeCurtain", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fadeRect = fadeGo.GetComponent<RectTransform>();
            fadeRect.anchorMin = Vector2.zero;
            fadeRect.anchorMax = Vector2.one;
            fadeRect.offsetMin = Vector2.zero;
            fadeRect.offsetMax = Vector2.zero;
            _fadeOverlay = fadeGo.GetComponent<Image>();
            _fadeOverlay.color = new Color(0.06f, 0.08f, 0.14f, 0f);
            _fadeOverlay.raycastTarget = false;

            // --- 4. Touch controls (AGENTS.md §10/§15): analog pad + fairy call, City pattern ---
            _touchControlsRoot = BuildTouchControls(canvasGo.transform, font);
            _touchControlsRoot.SetActive(false);
        }

        private GameObject BuildTouchControls(Transform canvasRoot, Font font)
        {
            var root = new GameObject("TouchControls", typeof(RectTransform));
            root.transform.SetParent(canvasRoot, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            MobileDirectionalPad.Create(root.transform, direction => _touchMove = direction, true);

            var callGo = new GameObject("TouchCallBtn", typeof(RectTransform), typeof(Image));
            callGo.transform.SetParent(root.transform, false);
            var callRect = callGo.GetComponent<RectTransform>();
            callRect.anchorMin = new Vector2(1f, 0f);
            callRect.anchorMax = new Vector2(1f, 0f);
            callRect.pivot = new Vector2(1f, 0f);
            callRect.anchoredPosition = new Vector2(-28f, 38f);
            callRect.sizeDelta = new Vector2(164f, 64f);
            var callImg = callGo.GetComponent<Image>();
            callImg.color = new Color(0.22f, 0.64f, 0.92f, 0.90f);
            MobileControlVisuals.StyleAction(callImg);
            MobileControlLayout.Attach(callRect, true);
            _callButtonImage = callImg;
            _callButton = callGo.AddComponent<Button>();
            _callButton.onClick.AddListener(() => _touchCallQueued = true);

            var label = CreateText("TouchCallLabel", callGo.transform, font, 16, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter);
            label.text = "Chamar Nanda";
            _callLabel = label;
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(6f, 12f);
            labelRect.offsetMax = new Vector2(-6f, -6f);

            // Barra fina do compasso do chamado sob o texto: enche conforme
            // o relaxamento termina e brilha na janela do bônus rítmico.
            var barTrackGo = new GameObject("CallCooldownBarTrack", typeof(RectTransform), typeof(Image));
            barTrackGo.transform.SetParent(callGo.transform, false);
            var barTrackRect = barTrackGo.GetComponent<RectTransform>();
            barTrackRect.anchorMin = new Vector2(0f, 0f);
            barTrackRect.anchorMax = new Vector2(1f, 0f);
            barTrackRect.pivot = new Vector2(0.5f, 0f);
            barTrackRect.offsetMin = new Vector2(12f, 5f);
            barTrackRect.offsetMax = new Vector2(-12f, 11f);
            var barTrackImg = barTrackGo.GetComponent<Image>();
            barTrackImg.color = new Color(0.05f, 0.08f, 0.12f, 0.55f);
            barTrackImg.raycastTarget = false;

            var barFillGo = new GameObject("CallCooldownBarFill", typeof(RectTransform), typeof(Image));
            barFillGo.transform.SetParent(barTrackGo.transform, false);
            var barFillRect = barFillGo.GetComponent<RectTransform>();
            barFillRect.anchorMin = Vector2.zero;
            barFillRect.anchorMax = Vector2.one;
            barFillRect.offsetMin = Vector2.zero;
            barFillRect.offsetMax = Vector2.zero;
            _callCooldownFill = barFillGo.GetComponent<Image>();
            _callCooldownFill.color = new Color(0.55f, 0.90f, 1.0f, 0.95f);
            _callCooldownFill.type = Image.Type.Filled;
            _callCooldownFill.fillMethod = Image.FillMethod.Horizontal;
            _callCooldownFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _callCooldownFill.fillAmount = 0f;
            _callCooldownFill.raycastTarget = false;
            barTrackGo.SetActive(false);

            return root;
        }

        public Vector2 GetTouchMove() => _touchMove;

        public bool ConsumeTouchCall()
        {
            if (!_touchCallQueued)
            {
                return false;
            }

            _touchCallQueued = false;

            // Durante o cooldown o toque é descartado (a simulação também
            // ignora o chamado); evita um chamado "velho" disparar sozinho
            // no instante em que o cooldown zera.
            return _callCooldownRemaining <= 0f;
        }

        /// <summary>
        /// Reflete o cooldown do chamado no botão touch: desabilitado e
        /// esmaecido com a contagem regressiva enquanto restar tempo.
        /// Quem chama deve passar FlowerHouseSimulation.CallCooldownRemaining
        /// (via TickBubble ou diretamente); o HUD também decrementa o valor
        /// local entre atualizações.
        /// </summary>
        public void SetCallCooldownRemaining(float seconds)
        {
            _callCooldownRemaining = Mathf.Max(0f, seconds);
            RefreshCallButton();
        }

        private void RefreshCallButton()
        {
            if (_callButton == null)
            {
                return;
            }

            bool cooling = _callCooldownRemaining > 0f;
            if (cooling != _callButtonCooling)
            {
                _callButtonCooling = cooling;
                _callButton.interactable = !cooling;
                _callButtonImage.color = cooling
                    ? new Color(0.34f, 0.42f, 0.50f, 0.55f)
                    : new Color(0.22f, 0.64f, 0.92f, 0.90f);
                if (_callCooldownFill != null)
                {
                    _callCooldownFill.transform.parent.gameObject.SetActive(cooling);
                }
            }

            if (_callLabel != null)
            {
                _callLabel.text = cooling
                    ? $"Chamar ({Mathf.CeilToInt(_callCooldownRemaining)}s)"
                    : "Chamar Nanda";
            }

            if (cooling && _callCooldownFill != null)
            {
                float total = _callCooldownTotal > 0.01f ? _callCooldownTotal : _callCooldownRemaining;
                _callCooldownFill.fillAmount = Mathf.Clamp01(1f - _callCooldownRemaining / total);
                // Na janela do bônus rítmico a barra acende: é o pulso final
                // do compasso, em que chamar devolve parte do relaxamento.
                _callCooldownFill.color = _callBeatWindowActive
                    ? new Color(0.85f, 0.98f, 1.0f, 1.0f)
                    : new Color(0.55f, 0.90f, 1.0f, 0.95f);
            }
        }

        /// <summary>
        /// Contador discreto de flores despertadas ("Flores despertadas N/12").
        /// Um pequeno pulso de escala marca cada flor nova.
        /// </summary>
        public void SetAwakenedFlowers(int awakened, int total)
        {
            if (_counterText != null)
            {
                _counterText.text = $"Flores despertadas {awakened}/{total}";
            }

            if (_awakenedShown >= 0 && awakened > _awakenedShown)
            {
                _counterPopTimer = 0.35f;
            }

            _awakenedShown = awakened;
        }

        public void SetTouchControlsVisible(bool visible)
        {
            if (_touchControlsRoot.activeSelf != visible)
            {
                _touchControlsRoot.SetActive(visible);
            }

            if (!visible)
            {
                _touchMove = Vector2.zero;
                _touchCallQueued = false;
            }
        }

        public static bool ShouldShowTouchControls()
        {
            return Input.touchSupported || Screen.width < 900;
        }

        public void SetFadeAlpha(float alpha)
        {
            if (_fadeOverlay != null)
            {
                _fadeOverlay.color = new Color(0.06f, 0.08f, 0.14f, Mathf.Clamp01(alpha));
            }
        }

        public bool ConsumeAdvanceClick()
        {
            if (!_advanceClicked)
            {
                return false;
            }

            _advanceClicked = false;
            return true;
        }

        public void ShowOpeningLine(CityDialogueLine line)
        {
            if (!_dialogueBox.activeSelf)
            {
                _dialogueBox.SetActive(true);
            }

            bool hasSubtitle = !string.IsNullOrEmpty(line.ChapterHeader);
            _subtitleText.gameObject.SetActive(hasSubtitle);
            if (hasSubtitle)
            {
                _subtitleText.text = line.ChapterHeader;
            }

            // Implicit Narrator contract (AGENTS.md §12): never display "Narrador", collapse header completely.
            bool showSpeaker = line.Voice != DialogueVoice.Narrator;
            _speakerText.gameObject.SetActive(showSpeaker);
            if (showSpeaker)
            {
                _speakerText.text = DialogueVoicePolicy.GetDisplayName(line.Voice);
                _speakerText.color = line.Voice == DialogueVoice.Nanda
                    ? new Color(0.60f, 0.90f, 1.0f)
                    : new Color(1.0f, 0.86f, 0.56f);
            }

            _bodyText.text = line.Text ?? string.Empty;
        }

        public void HideOpeningDialogue()
        {
            if (_dialogueBox.activeSelf)
            {
                _dialogueBox.SetActive(false);
            }
        }

        public void ShowFairyCallBubble()
        {
            ShowFairyBubble(FairyCallLine, BubbleDurationSeconds);
        }

        /// <summary>
        /// Balão flutuante da Nanda com fala e duração próprias (chamado,
        /// saída bloqueada). Não bloqueia entrada; some sozinho.
        /// </summary>
        public void ShowFairyBubble(string line, float durationSeconds)
        {
            _bubbleText.text = line;
            _bubbleDuration = Mathf.Max(0.5f, durationSeconds);
            _bubbleTimer = _bubbleDuration;
            if (!_bubbleRect.gameObject.activeSelf)
            {
                _bubbleRect.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Comentário poético da Yuna (bark ambiente de 2,8 s sobre ela,
        /// sem bloquear entrada nem capturar toques).
        /// </summary>
        public void ShowGirlCommentBubble(string line)
        {
            _girlBubbleText.text = line;
            _girlBubbleTimer = GirlBubbleDurationSeconds;
            if (!_girlBubbleRect.gameObject.activeSelf)
            {
                _girlBubbleRect.gameObject.SetActive(true);
            }
        }

        public void HideGirlCommentBubble()
        {
            _girlBubbleTimer = 0f;
            if (_girlBubbleRect.gameObject.activeSelf)
            {
                _girlBubbleRect.gameObject.SetActive(false);
            }
        }

        public void TickGirlCommentBubble(Camera cam, Vector3 girlWorldPos, float dt)
        {
            if (_girlBubbleTimer <= 0f)
            {
                if (_girlBubbleRect.gameObject.activeSelf)
                {
                    _girlBubbleRect.gameObject.SetActive(false);
                }

                return;
            }

            _girlBubbleTimer = Mathf.Max(0f, _girlBubbleTimer - dt);
            float fadeIn = Mathf.Clamp01((GirlBubbleDurationSeconds - _girlBubbleTimer) / 0.18f);
            float fadeOut = Mathf.Clamp01(_girlBubbleTimer / 0.45f);
            _girlBubbleGroup.alpha = Mathf.Min(fadeIn, fadeOut);

            if (cam != null && _canvasRect != null)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(girlWorldPos + new Vector3(0f, 1.95f, 0f));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPt))
                {
                    float halfW = _canvasRect.rect.width * 0.5f - 170f;
                    float halfH = _canvasRect.rect.height * 0.5f - 115f;
                    // Acima e levemente à esquerda da Yuna, longe da zona do
                    // balão da Nanda (que desloca para a direita).
                    localPt.x = Mathf.Clamp(localPt.x - 55f, -halfW, halfW);
                    localPt.y = Mathf.Clamp(localPt.y + 105f, -halfH, halfH);
                    _girlBubbleRect.anchoredPosition = localPt;
                }
            }
        }

        public void TickBubble(
            Camera cam,
            Vector3 fairyWorldPos,
            float dt,
            float callCooldownRemaining = -1f,
            float callCooldownTotal = -1f,
            bool callBeatWindowActive = false)
        {
            if (callCooldownRemaining >= 0f)
            {
                _callCooldownRemaining = callCooldownRemaining;
            }
            else if (_callCooldownRemaining > 0f)
            {
                _callCooldownRemaining = Mathf.Max(0f, _callCooldownRemaining - dt);
            }

            if (callCooldownTotal > 0f)
            {
                _callCooldownTotal = callCooldownTotal;
            }
            else if (_callCooldownRemaining > _callCooldownTotal)
            {
                // Sem total explícito, o pico observado vira a referência da barra.
                _callCooldownTotal = _callCooldownRemaining;
            }

            _callBeatWindowActive = callBeatWindowActive;
            RefreshCallButton();
            TickCounterPop(dt);

            if (_bubbleTimer <= 0f)
            {
                if (_bubbleRect.gameObject.activeSelf)
                {
                    _bubbleRect.gameObject.SetActive(false);
                }

                return;
            }

            _bubbleTimer = Mathf.Max(0f, _bubbleTimer - dt);
            float fadeIn = Mathf.Clamp01((_bubbleDuration - _bubbleTimer) / 0.18f);
            float fadeOut = Mathf.Clamp01(_bubbleTimer / 0.45f);
            _bubbleGroup.alpha = Mathf.Min(fadeIn, fadeOut);

            if (cam != null && _canvasRect != null)
            {
                Vector3 screenPos = cam.WorldToScreenPoint(fairyWorldPos + new Vector3(0f, 1.55f, 0f));
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, null, out Vector2 localPt))
                {
                    float halfW = _canvasRect.rect.width * 0.5f - 185f;
                    float halfH = _canvasRect.rect.height * 0.5f - 115f;
                    // Nudge neatly toward the upper-right of Nanda so it never obscures Yuna's face or the exit door!
                    localPt.x = Mathf.Clamp(localPt.x + 125f, -halfW, halfW);
                    localPt.y = Mathf.Clamp(localPt.y + 115f, -halfH, halfH);
                    _bubbleRect.anchoredPosition = localPt;
                }
            }
        }

        private void TickCounterPop(float dt)
        {
            if (_counterRect == null)
            {
                return;
            }

            if (_counterPopTimer > 0f)
            {
                _counterPopTimer = Mathf.Max(0f, _counterPopTimer - dt);
                float t = 1f - _counterPopTimer / 0.35f;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
                _counterRect.localScale = new Vector3(scale, scale, 1f);
            }
            else if (_counterRect.localScale.x != 1f)
            {
                _counterRect.localScale = Vector3.one;
            }
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.Max(14, fontSize);
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
