using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.City.Core;
using YunaLegend.Dialogue.Core;
using YunaLegend.Presentation;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// HUD & Dialogue controller for Phase 08 (City_Gameplay).
    /// Adheres strictly to AGENTS.md §10-§12:
    /// - Minimum 14px logical typography floor everywhere.
    /// - Canonical DialogueVoice + DialogueVoicePolicy (no "Narrador" label, collapsed header when implicit).
    /// - No textual advance instructions; discreet corner tap icon via HudTheme.EnsureCornerTapCue only.
    /// - Built-in mobile touch directional controls & "Fome de ouvido" touch trigger.
    /// </summary>
    public sealed class CityHudController
    {
        private readonly Canvas _canvas;
        private readonly Text _earmuffStatusText;
        private readonly Image _earmuffFillImage;
        private readonly Image _overloadFillImage;
        private readonly Text _districtText;

        private readonly GameObject _dialoguePanel;
        private readonly RectTransform _dialogueRect;
        private readonly Text _speakerText;
        private readonly RectTransform _speakerRect;
        private readonly Text _bodyText;
        private readonly RectTransform _bodyRect;

        private readonly GameObject _completePanel;
        private readonly GameObject _doorPromptPanel;
        private readonly GameObject _touchControlsRoot;

        private readonly Dictionary<Text, int> _baseFontSizes = new Dictionary<Text, int>();
        private readonly Dictionary<RectTransform, Vector2[]> _baseRects = new Dictionary<RectTransform, Vector2[]>();
        private float _logicalUnit = 1f;
        private bool _responsiveLayout;
        private readonly RawImage _sensoryVignette;

        private Vector2 _touchMove;
        private bool _touchEarmuffQueued;

        public event Action RestartRequested;
        public event Action MenuRequested;

        public CityHudController(Transform parent)
        {
            Font font = LoadUiFont();

            var canvasGo = new GameObject("CityHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // --- Full-screen non-blocking sensory vignette (warm overload edge -> calm breathing blue halo) ---
            _sensoryVignette = CreateSensoryVignette(canvasGo.transform);

            // --- Top-Left: "Fome de ouvido" & Sensory Calm Pill ---
            var statusCard = CreatePanel(
                "EarmuffStatusCard",
                canvasGo.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -20f),
                new Vector2(310f, 92f),
                new Color(0.07f, 0.10f, 0.18f, 0.86f));

            _earmuffStatusText = CreateText(
                "EarmuffLabel",
                statusCard.transform,
                font,
                "Fome de ouvido • Pronto",
                16,
                FontStyle.Bold,
                new Color(0.62f, 0.90f, 1.0f, 1f),
                TextAnchor.UpperLeft,
                new Vector2(14f, -10f),
                new Vector2(282f, 26f));

            // Earmuff charge bar
            var chargeBg = CreatePanel(
                "ChargeBarBg",
                statusCard.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(14f, -40f),
                new Vector2(282f, 12f),
                new Color(0.14f, 0.18f, 0.28f, 1f));
            _earmuffFillImage = CreateFillBar("ChargeFill", chargeBg.transform, new Color(0.32f, 0.80f, 1.0f, 1f));

            CreateText(
                "NoiseLabel",
                statusCard.transform,
                font,
                "Barulho",
                14,
                FontStyle.Normal,
                new Color(0.95f, 0.78f, 0.68f, 1f),
                TextAnchor.UpperLeft,
                new Vector2(14f, -58f),
                new Vector2(88f, 22f));

            var noiseBg = CreatePanel(
                "NoiseBarBg",
                statusCard.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(96f, -63f),
                new Vector2(200f, 10f),
                new Color(0.18f, 0.14f, 0.20f, 1f));
            _overloadFillImage = CreateFillBar("NoiseFill", noiseBg.transform, new Color(1.0f, 0.45f, 0.26f, 1f));

            // --- Top-Right: District Pill + Menu/Restart ---
            var rightCard = CreatePanel(
                "DistrictCard",
                canvasGo.transform,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-20f, -20f),
                new Vector2(270f, 48f),
                new Color(0.07f, 0.10f, 0.18f, 0.86f));

            _districtText = CreateText(
                "DistrictLabel",
                rightCard.transform,
                font,
                "Beco Humilde",
                16,
                FontStyle.Bold,
                new Color(0.94f, 0.96f, 1.0f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(8f, -4f),
                new Vector2(254f, 40f));

            // --- Bottom Dialogue Panel (AGENTS.md §11 & §12 compliant) ---
            _dialoguePanel = CreatePanel(
                "DialoguePanel",
                canvasGo.transform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 24f),
                new Vector2(760f, 124f),
                new Color(0.06f, 0.09f, 0.17f, 0.92f));
            _dialogueRect = _dialoguePanel.GetComponent<RectTransform>();

            var dlgBtn = _dialoguePanel.AddComponent<Button>();
            dlgBtn.transition = Selectable.Transition.None;
            dlgBtn.onClick.AddListener(() => NarrativeCommandInput.RequestAdvance("city.dialogue"));
            NarrativeCommandInput.RegisterAdvanceSurface(_dialoguePanel.transform);

            _speakerText = CreateText(
                "SpeakerName",
                _dialoguePanel.transform,
                font,
                string.Empty,
                16,
                FontStyle.Bold,
                new Color(0.55f, 0.88f, 1.0f, 1f),
                TextAnchor.UpperLeft,
                new Vector2(22f, -14f),
                new Vector2(680f, 24f));
            _speakerRect = _speakerText.GetComponent<RectTransform>();

            _bodyText = CreateText(
                "DialogueBody",
                _dialoguePanel.transform,
                font,
                string.Empty,
                18,
                FontStyle.Normal,
                new Color(0.96f, 0.97f, 1.0f, 1f),
                TextAnchor.UpperLeft,
                new Vector2(22f, -42f),
                new Vector2(680f, 68f));
            _bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            _bodyRect = _bodyText.GetComponent<RectTransform>();
            DialoguePanelView.Bind(_dialogueRect, _speakerText, _bodyText);

            // Discreet corner tap icon ONLY (no advance text hints!)
            HudTheme.EnsureCornerTapCue(_dialoguePanel.transform, 24f, 14f, 12f, new Color(0.65f, 0.90f, 1.0f, 0.85f));

            // --- Completion Overlay ---
            _completePanel = CreatePanel(
                "CompletePanel",
                canvasGo.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(460f, 210f),
                new Color(0.06f, 0.10f, 0.19f, 0.94f));

            CreateText(
                "CompleteTitle",
                _completePanel.transform,
                font,
                "Silêncio Encontrado",
                24,
                FontStyle.Bold,
                new Color(0.58f, 0.90f, 1.0f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(20f, -22f),
                new Vector2(420f, 38f));

            CreateText(
                "CompleteSubtitle",
                _completePanel.transform,
                font,
                "Yuna atravessou a cidade noturna e chegou em paz à praça da Prefeitura com Nanda.",
                16,
                FontStyle.Normal,
                new Color(0.92f, 0.95f, 1.0f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(24f, -68f),
                new Vector2(412f, 58f));

            CreateActionButton(
                "BtnReplay",
                _completePanel.transform,
                font,
                "Jogar novamente",
                new Vector2(36f, -142f),
                new Vector2(184f, 44f),
                new Color(0.20f, 0.55f, 0.78f, 1f),
                () => RestartRequested?.Invoke());

            CreateActionButton(
                "BtnMenu",
                _completePanel.transform,
                font,
                "Menu inicial",
                new Vector2(240f, -142f),
                new Vector2(184f, 44f),
                new Color(0.24f, 0.28f, 0.40f, 1f),
                () => MenuRequested?.Invoke());

            _completePanel.SetActive(false);

            // --- Door Interaction Prompt ("Abrir") when standing in front of Casa 1 or Casa 2 ---
            _doorPromptPanel = CreatePanel(
                "DoorOpenPrompt",
                canvasGo.transform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 34f),
                new Vector2(180f, 56f),
                new Color(0.08f, 0.13f, 0.24f, 0.94f));

            var doorOutline = _doorPromptPanel.AddComponent<Outline>();
            doorOutline.effectColor = new Color(0.52f, 0.88f, 1.0f, 0.90f);
            doorOutline.effectDistance = new Vector2(2f, -2f);

            var doorBtn = _doorPromptPanel.AddComponent<Button>();
            doorBtn.onClick.AddListener(() => NarrativeCommandInput.RequestConfirm("city.door"));
            NarrativeCommandInput.RegisterAdvanceSurface(_doorPromptPanel.transform);

            CreateText(
                "DoorOpenLabel",
                _doorPromptPanel.transform,
                font,
                "Abrir",
                20,
                FontStyle.Bold,
                new Color(0.95f, 0.97f, 1.0f, 1f),
                TextAnchor.MiddleCenter,
                new Vector2(0f, 0f),
                new Vector2(180f, 56f));

            _doorPromptPanel.SetActive(false);

            // --- Mobile Touch Controls (auto-shown on touch/narrow viewports) ---
            _touchControlsRoot = BuildTouchControls(canvasGo.transform, font);
            foreach (Text text in canvasGo.GetComponentsInChildren<Text>(true))
            {
                _baseFontSizes[text] = text.fontSize;
            }
            foreach (RectTransform rect in canvasGo.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect != canvasGo.transform)
                {
                    _baseRects[rect] = new[] { rect.anchoredPosition, rect.sizeDelta };
                }
            }
        }

        public Vector2 GetTouchMove() => _touchMove;

        public bool ConsumeTouchEarmuffTrigger()
        {
            bool v = _touchEarmuffQueued;
            _touchEarmuffQueued = false;
            return v;
        }

        public bool ConsumeDialogueAdvance()
        {
            return NarrativeCommandInput.Advance("city.dialogue");
        }

        public bool ConsumeDoorOpenTrigger()
        {
            return NarrativeCommandInput.Confirm("city.door");
        }

        public void Sync(CityRun run)
        {
            ApplyResponsiveHud();
            SyncEarmuffLabel(run);
            SyncSensoryVignette(run);

            // WebGL perf: only dirty the canvas when a value visibly changes.
            SetAnchorMaxX(_earmuffFillImage.rectTransform, Mathf.Clamp01(run.EarmuffNormalizedCharge));
            SetAnchorMaxX(_overloadFillImage.rectTransform, Mathf.Clamp01(run.Overload));
            SetColor(_overloadFillImage, run.IsEarmuffActive
                ? new Color(0.38f, 0.78f, 1.0f, 0.85f)
                : Color.Lerp(new Color(0.95f, 0.65f, 0.30f, 1f), new Color(1.0f, 0.28f, 0.22f, 1f), run.Overload));

            SetText(_districtText, GetObjectiveLabel(run));

            // Dialogue visibility & content-sized layout across all 4 acts (AGENTS.md §11 & §12)
            bool showOpening = run.Phase == CityPhase.Opening && run.Opening.HasVisibleDialogue;
            bool showCatRoom = run.Phase == CityPhase.CatRoomMiniStage && run.CatRoom.HasVisibleDialogue;
            bool showFlowerHouse = run.Phase == CityPhase.FlowerHouseCinematic && !run.FlowerHouse.IsComplete;
            bool showEnding = run.Phase == CityPhase.Ending && run.Ending.HasVisibleDialogue;
            bool showDialogue = showOpening || showCatRoom || showFlowerHouse || showEnding;
            SetActive(_dialoguePanel, showDialogue);
            SetActive(_earmuffStatusText.transform.parent.gameObject, !showDialogue);
            SetActive(_districtText.transform.parent.gameObject, !showDialogue);
            if (!showDialogue)
            {
                _lastDialogueKey = null;
            }

            if (showDialogue)
            {
                CityDialogueLine line = showOpening
                    ? run.Opening.CurrentLine
                    : (showCatRoom
                        ? run.CatRoom.CurrentDialogue
                        : (showFlowerHouse ? run.FlowerHouse.CurrentLine : run.Ending.CurrentLine));
                ApplyDialogueLine(line);
            }

            SetActive(_completePanel, run.Phase == CityPhase.Complete);
            SetActive(_doorPromptPanel, run.Phase == CityPhase.Exploring && run.CanOpenDoor);

            bool showTouch = (Input.touchSupported || Screen.width < 900)
                && (run.Phase == CityPhase.Exploring || (run.Phase == CityPhase.CatRoomMiniStage && !run.CatRoom.HasVisibleDialogue));
            SetActive(_touchControlsRoot, showTouch);
        }

        private void SyncEarmuffLabel(CityRun run)
        {
            int tenths = Mathf.RoundToInt(Mathf.Max(0f, run.EarmuffTimer) * 10f);
            int key = ((int)run.EarmuffState * 100000) + (run.EarmuffState == CityEarmuffState.Ready ? (_responsiveLayout ? 1 : 2) : tenths);
            if (key == _lastEarmuffLabelKey)
            {
                return;
            }

            _lastEarmuffLabelKey = key;
            string seconds = (tenths / 10) + "," + (tenths % 10) + "s";
            switch (run.EarmuffState)
            {
                case CityEarmuffState.Active:
                    _earmuffStatusText.text = "Fome de ouvido • " + seconds;
                    _earmuffStatusText.color = new Color(0.45f, 0.92f, 1.0f, 1f);
                    _earmuffFillImage.color = new Color(0.32f, 0.88f, 1.0f, 1f);
                    break;
                case CityEarmuffState.Recharging:
                    _earmuffStatusText.text = "Recarregando • " + seconds;
                    _earmuffStatusText.color = new Color(0.76f, 0.82f, 0.92f, 1f);
                    _earmuffFillImage.color = new Color(0.42f, 0.54f, 0.72f, 1f);
                    break;
                case CityEarmuffState.Ready:
                default:
                    _earmuffStatusText.text = _responsiveLayout ? "Fome de ouvido • Pronto" : "Fome de ouvido • Pronto [Espaço]";
                    _earmuffStatusText.color = new Color(0.65f, 0.92f, 1.0f, 1f);
                    _earmuffFillImage.color = new Color(0.28f, 0.78f, 1.0f, 1f);
                    break;
            }
        }

        private int _lastEarmuffLabelKey = int.MinValue;
        private string _lastDialogueKey;
        private int _lastLayoutWidth = -1;
        private int _lastLayoutHeight = -1;
        private float _lastLayoutScale = -1f;

        private void SyncSensoryVignette(CityRun run)
        {
            if (_sensoryVignette == null)
            {
                return;
            }

            CitySensoryFrame sensory = CitySensoryEvaluator.Evaluate(run);
            Color targetColor;
            if (sensory.ReliefGlow > 0.02f)
            {
                // Calm sky-blue breathing edge during "Fome de ouvido" relief or theater sanctuary.
                float alpha = Mathf.Clamp01(sensory.ReliefGlow * 0.34f);
                targetColor = new Color(0.28f, 0.72f, 0.98f, alpha);
            }
            else if (sensory.OverloadStress > 0.02f)
            {
                // Subtle warm claustrophobic edge under rising noise overload.
                float pulse = 0.88f + 0.12f * Mathf.Sin(run.ElapsedSeconds * 9.5f);
                float alpha = Mathf.Clamp01(sensory.OverloadStress * 0.42f * pulse);
                targetColor = Color.Lerp(
                    new Color(0.88f, 0.42f, 0.16f, alpha),
                    new Color(0.92f, 0.18f, 0.14f, alpha),
                    sensory.OverloadStress);
            }
            else
            {
                targetColor = new Color(0f, 0f, 0f, 0f);
            }

            SetColor(_sensoryVignette, targetColor);
        }

        private static RawImage CreateSensoryVignette(Transform parent)
        {
            var go = new GameObject("SensoryVignette", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
            {
                name = "CitySensoryVignetteTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
            {
                float ny = (y / 127f) * 2f - 1f;
                for (int x = 0; x < 128; x++)
                {
                    float nx = (x / 127f) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((dist - 0.58f) / 0.72f);
                    float a = edge * edge * (3f - 2f * edge);
                    pixels[y * 128 + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);

            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;
            return img;
        }

        private static void SetText(Text text, string value)
        {
            if (!string.Equals(text.text, value))
            {
                text.text = value;
            }
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }

        private static void SetColor(Graphic graphic, Color color)
        {
            Color c = graphic.color;
            if (Mathf.Abs(c.r - color.r) + Mathf.Abs(c.g - color.g) + Mathf.Abs(c.b - color.b) + Mathf.Abs(c.a - color.a) > 0.004f)
            {
                graphic.color = color;
            }
        }

        private static void SetAnchorMaxX(RectTransform rect, float x)
        {
            Vector2 current = rect.anchorMax;
            if (Mathf.Abs(current.x - x) > 0.002f || current.y != 1f)
            {
                rect.anchorMax = new Vector2(x, 1f);
            }
        }

        private void ApplyDialogueLine(CityDialogueLine line)
        {
            string displayName = DialogueVoicePolicy.GetDisplayName(line.Voice, line.ChapterHeader);
            string dialogueKey = displayName + "|" + (int)line.Voice + "|" + line.Text + "|" + _logicalUnit + "|" + Screen.width + "x" + Screen.height;
            if (string.Equals(dialogueKey, _lastDialogueKey))
            {
                return;
            }

            _lastDialogueKey = dialogueKey;
            bool hasHeader = !string.IsNullOrEmpty(displayName);

            _speakerText.gameObject.SetActive(hasHeader);
            _speakerText.text = displayName;
            _bodyText.text = line.Text ?? string.Empty;
            // Shared controller owns narrative typography, size and position.

        }

        private void ApplyResponsiveHud()
        {
            if (Screen.width == _lastLayoutWidth && Screen.height == _lastLayoutHeight
                && Mathf.Approximately(_canvas.scaleFactor, _lastLayoutScale))
            {
                return;
            }

            _lastLayoutWidth = Screen.width;
            _lastLayoutHeight = Screen.height;
            _lastLayoutScale = _canvas.scaleFactor;
            _lastDialogueKey = null;
            bool mobileViewport = Application.isMobilePlatform || Screen.width < 900 || Screen.height < 600;
            _responsiveLayout = mobileViewport || _canvas.scaleFactor < 1f;
            // Match the logical viewport convention used by MobileDialoguePresenter.
            float renderPixelsPerLogicalPixel = mobileViewport
                ? Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f)
                : 1f;
            _logicalUnit = _responsiveLayout
                ? renderPixelsPerLogicalPixel / Mathf.Max(0.01f, _canvas.scaleFactor)
                : 1f;
            foreach (var entry in _baseRects)
            {
                if (entry.Key == _dialogueRect || entry.Key.IsChildOf(_dialogueRect))
                {
                    continue;
                }
                entry.Key.anchoredPosition = entry.Value[0] * _logicalUnit;
                entry.Key.sizeDelta = entry.Value[1] * _logicalUnit;
            }
            foreach (var entry in _baseFontSizes)
            {
                if (entry.Key.transform.IsChildOf(_dialogueRect))
                {
                    continue;
                }
                entry.Key.fontSize = Mathf.CeilToInt(Mathf.Max(DialogueTypographyPolicy.AbsoluteMinLogicalPx, entry.Value) * _logicalUnit);
                entry.Key.resizeTextForBestFit = false;
            }
            if (!_responsiveLayout)
            {
                return;
            }

            float unit = _logicalUnit;
            float width = ((RectTransform)_canvas.transform).rect.width / unit;
            if (width < 650f)
            {
                ((RectTransform)_districtText.transform.parent).anchoredPosition = new Vector2(-20f, -120f) * unit;
            }
            ((RectTransform)_doorPromptPanel.transform).anchoredPosition = new Vector2(0f, 190f) * unit;
            LayoutCompletion(width, unit);
        }

        private void LayoutCompletion(float logicalWidth, float unit)
        {
            float width = Mathf.Min(460f, logicalWidth - 24f) * unit;
            var panel = (RectTransform)_completePanel.transform;
            Text title = _completePanel.transform.Find("CompleteTitle").GetComponent<Text>();
            Text subtitle = _completePanel.transform.Find("CompleteSubtitle").GetComponent<Text>();
            title.rectTransform.sizeDelta = new Vector2(width - 40f * unit, 0f);
            float titleHeight = title.preferredHeight;
            title.rectTransform.anchoredPosition = new Vector2(20f * unit, -22f * unit);
            title.rectTransform.sizeDelta = new Vector2(width - 40f * unit, titleHeight);
            subtitle.rectTransform.sizeDelta = new Vector2(width - 48f * unit, 0f);
            float subtitleHeight = subtitle.preferredHeight;
            float subtitleTop = 22f * unit + titleHeight + 8f * unit;
            subtitle.rectTransform.anchoredPosition = new Vector2(24f * unit, -subtitleTop);
            subtitle.rectTransform.sizeDelta = new Vector2(width - 48f * unit, subtitleHeight);
            float buttonsTop = subtitleTop + subtitleHeight + 18f * unit;
            float buttonWidth = (width - 56f * unit) * 0.5f;
            LayoutCompletionButton("BtnReplay", new Vector2(20f * unit, -buttonsTop), buttonWidth, unit);
            LayoutCompletionButton("BtnMenu", new Vector2(36f * unit + buttonWidth, -buttonsTop), buttonWidth, unit);
            panel.sizeDelta = new Vector2(width, buttonsTop + 64f * unit);
        }

        private void LayoutCompletionButton(string name, Vector2 position, float width, float unit)
        {
            var button = (RectTransform)_completePanel.transform.Find(name);
            button.anchoredPosition = position;
            button.sizeDelta = new Vector2(width, 44f * unit);
            ((RectTransform)button.Find("Label")).sizeDelta = button.sizeDelta;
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

            // Tactile "Fome de ouvido" touch trigger bottom-right
            var earBtn = CreatePanel(
                "TouchEarmuffBtn",
                root.transform,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-28f, 38f),
                new Vector2(164f, 64f),
                new Color(0.22f, 0.64f, 0.92f, 0.90f));
            MobileControlVisuals.StyleAction(earBtn.GetComponent<Image>());
            MobileControlLayout.Attach(earBtn.GetComponent<RectTransform>(), true);
            var btn = earBtn.AddComponent<Button>();
            btn.onClick.AddListener(() => _touchEarmuffQueued = true);
            CreateText(
                "TouchEarmuffLabel",
                earBtn.transform,
                font,
                "Fome de ouvido",
                16,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter,
                new Vector2(6f, -6f),
                new Vector2(152f, 52f));

            return root;
        }

        private static string GetObjectiveLabel(CityRun run)
        {
            if (run.Phase == CityPhase.CatRoomMiniStage)
            {
                return "Casa 1 • Sala dos Gatos";
            }

            if (run.Phase == CityPhase.FlowerHouseCinematic)
            {
                return "Casa 2 • Casa das Flores";
            }

            switch (run.StoryStage)
            {
                case CityStoryStage.GoingToCasa1:
                    return "A Caminho do Teatro";
                case CityStoryStage.GoingToCasa2:
                    return "Procurando o Teatro";
                case CityStoryStage.GoingToTheater:
                default:
                    return "Rumo ao Teatro";
            }
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Image CreateFillBar(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor anchor,
            Vector2 topLeftOffset,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftOffset;
            rt.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = Mathf.Max((int)DialogueTypographyPolicy.AbsoluteMinLogicalPx, fontSize);
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.raycastTarget = false;
            return txt;
        }

        private static void CreateActionButton(
            string name,
            Transform parent,
            Font font,
            string label,
            Vector2 topLeftOffset,
            Vector2 size,
            Color bgColor,
            Action onClick)
        {
            var go = CreatePanel(
                name,
                parent,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                topLeftOffset,
                size,
                bgColor);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            CreateText(
                "Label",
                go.transform,
                font,
                label,
                16,
                FontStyle.Bold,
                Color.white,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                size);
        }

        private static Font LoadUiFont()
        {
            Font f = Resources.Load<Font>("Fonts/Lato-Regular");
            if (f != null) return f;
            f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f != null) return f;
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
