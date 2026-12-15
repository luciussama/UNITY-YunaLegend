using UnityEngine;
using UnityEngine.UI;
using YunaLegend.City.Core;
using YunaLegend.Presentation;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the 2.5D illustrated interior sequences on a dedicated overlay canvas:
    /// - Casa 1 ("Sala de Brinquedo dos Gatos"): Yuna walks grounded on the foreground wooden floor
    ///   (zero floating, contact shadow directly under her shoes) to a hand-painted foreground wooden ladder
    ///   rising in her exact plane up into the moonlit ceiling skylight, climbing rung-by-rung with dedicated
    ///   4-frame climbing sprites while animated 8-frame blue fairy Nanda guides her upward.
    /// - Casa 2 ("A Casa das Flores"): serene breathing interior cinematic with animated idle Yuna & Nanda.
    /// </summary>
    public sealed class CityInteriorOverlayView
    {
        private readonly GameObject _root;
        private readonly RectTransform _canvasRect;
        private readonly RectTransform _interiorRect;
        private readonly Image _letterboxImage;
        private readonly RawImage _backdropImage;
        private readonly RectTransform _backdropRect;
        private readonly Texture2D _yunaHomeTex;
        private readonly Texture2D _catRoomTex;
        private readonly Texture2D _flowerHouseTex;

        private readonly Texture2D _yunaRunAtlas;
        private readonly Texture2D _yunaIdleJumpAtlas;
        private readonly Texture2D _yunaClimbAtlas;
        private readonly Texture2D _yunaFallbackTex;
        private readonly Texture2D _nandaFlightAtlas;
        private readonly Texture2D _foregroundLadderTex;

        private readonly GameObject _ladderGroup;
        private readonly RectTransform _skylightBeamRect;
        private readonly RawImage _skylightBeamImg;

        private readonly RectTransform _yunaShadowRect;
        private readonly RawImage _yunaShadowImg;
        private readonly RectTransform _yunaRect;
        private readonly RawImage _yunaImg;

        private readonly RectTransform _nandaGlowRect;
        private readonly RawImage _nandaGlowImg;
        private readonly RectTransform _nandaRect;
        private readonly RawImage _nandaImg;
        private readonly Image _fadeCurtainImg;
        private readonly ChapterTitleCardOverlay _chapterCardOverlay;

        private Vector2 _nandaAnchorPos = new Vector2(0.56f, 0.24f);
        private bool _nandaInitialized;

        public CityInteriorOverlayView(Transform parent)
        {
            _yunaHomeTex = Resources.Load<Texture2D>("CityInteriors/casa_yuna_interior");
            _catRoomTex = Resources.Load<Texture2D>("CityInteriors/casa1_cat_toy_room");
            _flowerHouseTex = Resources.Load<Texture2D>("CityInteriors/casa2_flower_house");
            _yunaRunAtlas = Resources.Load<Texture2D>("CityInteriors/yuna_5anos_run_atlas");
            _yunaIdleJumpAtlas = Resources.Load<Texture2D>("CityInteriors/yuna_5anos_idle_jump_atlas");
            _yunaClimbAtlas = Resources.Load<Texture2D>("CityInteriors/yuna_5anos_climb_atlas");
            _yunaFallbackTex = Resources.Load<Texture2D>("CityInteriors/yuna_5anos_2d");
            _nandaFlightAtlas = Resources.Load<Texture2D>("CityInteriors/nanda_flight_atlas");
            _foregroundLadderTex = Resources.Load<Texture2D>("CityInteriors/catroom_foreground_ladder");

            Texture2D radialGlowTex = CreateRadialGlowTexture(128, power: 2.2f);

            var canvasGo = new GameObject("CityInteriorCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25; // Behind CityHudCanvas (sortingOrder = 40) so dialogue stays on top!

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _root = canvasGo;
            _canvasRect = canvasGo.GetComponent<RectTransform>();

            var letterboxGo = new GameObject("InteriorLetterbox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            letterboxGo.transform.SetParent(canvasGo.transform, false);
            var letterboxRect = letterboxGo.GetComponent<RectTransform>();
            letterboxRect.anchorMin = Vector2.zero;
            letterboxRect.anchorMax = Vector2.one;
            letterboxRect.offsetMin = Vector2.zero;
            letterboxRect.offsetMax = Vector2.zero;
            _letterboxImage = letterboxGo.GetComponent<Image>();
            _letterboxImage.color = new Color(0.03f, 0.05f, 0.11f, 1f);
            _letterboxImage.raycastTarget = false;

            // Every illustrated element shares the original 16:9 coordinate space.
            // Scaling this one frame preserves feet, shadows, ladder and skylight alignment.
            var interiorGo = new GameObject("InteriorComposition", typeof(RectTransform), typeof(RectMask2D));
            interiorGo.transform.SetParent(canvasGo.transform, false);
            _interiorRect = interiorGo.GetComponent<RectTransform>();
            _interiorRect.anchorMin = new Vector2(0.5f, 0.5f);
            _interiorRect.anchorMax = new Vector2(0.5f, 0.5f);
            _interiorRect.pivot = new Vector2(0.5f, 0.5f);
            _interiorRect.anchoredPosition = Vector2.zero;
            _interiorRect.sizeDelta = new Vector2(CityInteriorFraming.ReferenceWidth, CityInteriorFraming.ReferenceHeight);

            // 1. Illustrated room backdrop
            var bgGo = new GameObject("InteriorBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            bgGo.transform.SetParent(_interiorRect, false);
            _backdropRect = bgGo.GetComponent<RectTransform>();
            _backdropRect.anchorMin = Vector2.zero;
            _backdropRect.anchorMax = Vector2.one;
            _backdropRect.offsetMin = Vector2.zero;
            _backdropRect.offsetMax = Vector2.zero;
            _backdropImage = bgGo.GetComponent<RawImage>();
            _backdropImage.color = Color.white;

            // 2. Soft radial moonbeam streaming down from the ceiling skylight onto the foreground wooden ladder
            var beamGo = new GameObject("SkylightMoonbeam", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            beamGo.transform.SetParent(_interiorRect, false);
            _skylightBeamRect = beamGo.GetComponent<RectTransform>();
            _skylightBeamRect.anchorMin = new Vector2(0.68f, 0.84f);
            _skylightBeamRect.anchorMax = new Vector2(0.68f, 0.84f);
            _skylightBeamRect.sizeDelta = new Vector2(300f, 300f);
            _skylightBeamImg = beamGo.GetComponent<RawImage>();
            _skylightBeamImg.texture = radialGlowTex;
            _skylightBeamImg.color = new Color(0.55f, 0.90f, 1.0f, 0.48f);
            _skylightBeamImg.raycastTarget = false;

            // 3. Foreground storybook wooden ladder in Yuna's exact plane (from floorboards Y=0.05 up into skylight Y=0.95)
            _ladderGroup = new GameObject("ForegroundLadderGroup", typeof(RectTransform));
            _ladderGroup.transform.SetParent(_interiorRect, false);
            var lgRt = _ladderGroup.GetComponent<RectTransform>();
            lgRt.anchorMin = Vector2.zero;
            lgRt.anchorMax = Vector2.one;
            lgRt.offsetMin = Vector2.zero;
            lgRt.offsetMax = Vector2.zero;

            // Ground shadow under the base of the wooden ladder so it sits solidly on the floorboards
            var ladderShadowGo = new GameObject("LadderBaseShadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            ladderShadowGo.transform.SetParent(_ladderGroup.transform, false);
            var lsRt = ladderShadowGo.GetComponent<RectTransform>();
            lsRt.anchorMin = new Vector2(0.68f, 0.052f);
            lsRt.anchorMax = new Vector2(0.68f, 0.052f);
            lsRt.sizeDelta = new Vector2(150f, 28f);
            var lsImg = ladderShadowGo.GetComponent<RawImage>();
            lsImg.texture = radialGlowTex;
            lsImg.color = new Color(0.05f, 0.03f, 0.02f, 0.60f);
            lsImg.raycastTarget = false;

            // Rustic wooden ladder sprite rising straight from the floorboards into the moonlit ceiling skylight
            var ladderGo = new GameObject("ForegroundWoodenLadder", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            ladderGo.transform.SetParent(_ladderGroup.transform, false);
            var ladRt = ladderGo.GetComponent<RectTransform>();
            ladRt.anchorMin = new Vector2(0.68f, 0.045f);
            ladRt.anchorMax = new Vector2(0.68f, 0.965f);
            ladRt.pivot = new Vector2(0.5f, 0.0f);
            ladRt.offsetMin = new Vector2(-68f, 0f);
            ladRt.offsetMax = new Vector2(68f, 0f);
            var ladImg = ladderGo.GetComponent<RawImage>();
            ladImg.texture = _foregroundLadderTex;
            ladImg.color = new Color(0.96f, 0.94f, 0.92f, 1f);
            ladImg.raycastTarget = false;

            // 4. Soft grounded contact shadow oval directly beneath Yuna's feet
            var shadowGo = new GameObject("YunaContactShadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            shadowGo.transform.SetParent(_interiorRect, false);
            _yunaShadowRect = shadowGo.GetComponent<RectTransform>();
            _yunaShadowRect.sizeDelta = new Vector2(78f, 20f);
            _yunaShadowImg = shadowGo.GetComponent<RawImage>();
            _yunaShadowImg.texture = radialGlowTex;
            _yunaShadowImg.color = new Color(0.05f, 0.03f, 0.02f, 0.58f);
            _yunaShadowImg.raycastTarget = false;

            // 5. Real animated 5-year-old Yuna 2D sprite (run + idle/blink/jump/fall + 4-frame ladder climb!)
            var yunaGo = new GameObject("Yuna2DSprite", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            yunaGo.transform.SetParent(_interiorRect, false);
            _yunaRect = yunaGo.GetComponent<RectTransform>();
            _yunaRect.pivot = new Vector2(0.5f, 0.0f);
            _yunaRect.sizeDelta = new Vector2(146f, 146f);
            _yunaImg = yunaGo.GetComponent<RawImage>();
            _yunaImg.texture = _yunaIdleJumpAtlas != null ? _yunaIdleJumpAtlas : _yunaFallbackTex;
            _yunaImg.color = Color.white;
            _yunaImg.raycastTarget = false;

            // 6. Soft cerulean fairy aura behind Nanda
            var nandaGlowGo = new GameObject("NandaAuraGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            nandaGlowGo.transform.SetParent(_interiorRect, false);
            _nandaGlowRect = nandaGlowGo.GetComponent<RectTransform>();
            _nandaGlowRect.sizeDelta = new Vector2(118f, 118f);
            _nandaGlowImg = nandaGlowGo.GetComponent<RawImage>();
            _nandaGlowImg.texture = radialGlowTex;
            _nandaGlowImg.color = new Color(0.42f, 0.85f, 1.0f, 0.45f);
            _nandaGlowImg.raycastTarget = false;

            // 7. Real 8-frame animated glowing blue fairy Nanda
            var nandaGo = new GameObject("Nanda2DSprite", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            nandaGo.transform.SetParent(_interiorRect, false);
            _nandaRect = nandaGo.GetComponent<RectTransform>();
            _nandaRect.sizeDelta = new Vector2(88f, 102f);
            _nandaImg = nandaGo.GetComponent<RawImage>();
            _nandaImg.texture = _nandaFlightAtlas != null ? _nandaFlightAtlas : radialGlowTex;
            _nandaImg.color = Color.white;
            _nandaImg.raycastTarget = false;

            // 8. Full-screen smooth nocturnal indigo crossfade curtain (doorway exit -> 3D street reveal)
            var fadeGo = new GameObject("CinematicFadeCurtain", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fadeRt = fadeGo.GetComponent<RectTransform>();
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.offsetMin = Vector2.zero;
            fadeRt.offsetMax = Vector2.zero;
            _fadeCurtainImg = fadeGo.GetComponent<Image>();
            _fadeCurtainImg.color = new Color(0.03f, 0.05f, 0.11f, 0f);
            _fadeCurtainImg.raycastTarget = false;

            _chapterCardOverlay = new ChapterTitleCardOverlay(canvasGo.transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), "Chapter2TitleCard");

            _root.SetActive(false);
        }

        private CityPhase _activeInteriorPhase = CityPhase.Exploring;
        private float _interiorSceneStartTime;
        private float _smoothedFocusX = 0.5f;
        private float _smoothedFocusY = 0.3f;
        private bool _focusInitialized;

        /// <summary>True on mobile during the opening wide-to-close push-in so room dialogue waits for zoom-in.</summary>
        public bool IsHoldingDialogueForMobilePushIn { get; private set; }

        public void Sync(CityRun run)
        {
            bool isOpening = run.Phase == CityPhase.Opening;
            bool isCatRoom = run.Phase == CityPhase.CatRoomMiniStage;
            bool isFlowerHouse = run.Phase == CityPhase.FlowerHouseCinematic;
            bool isStreetFade = run.Phase == CityPhase.Exploring && run.StreetRevealFade > 0.005f;
            bool active = isOpening || isCatRoom || isFlowerHouse || isStreetFade;
            _root.SetActive(active);

            if (!active)
            {
                _chapterCardOverlay.Hide();
                _nandaInitialized = false;
                _focusInitialized = false;
                _activeInteriorPhase = CityPhase.Exploring;
                IsHoldingDialogueForMobilePushIn = false;
                return;
            }

            if (isOpening && run.Opening.IsShowingChapterCard)
            {
                IsHoldingDialogueForMobilePushIn = false;
                SyncInteriorFraming(0.5f, 0.5f, 0f);
                // Seamless handoff from dark fade-out -> full-screen "Capítulo 2" card -> fade-out into live 3D street
                SetInteriorElementsVisible(false);
                bool holdDarkBehindFadeIn = run.Opening.ChapterCardProgress < 0.25f;
                _fadeCurtainImg.gameObject.SetActive(holdDarkBehindFadeIn);
                if (holdDarkBehindFadeIn)
                {
                    _fadeCurtainImg.color = new Color(0.03f, 0.04f, 0.09f, 1f);
                }

                _chapterCardOverlay.Apply(run.Opening.ChapterTitle, run.Opening.ChapterCardAlpha);
                return;
            }

            _chapterCardOverlay.Hide();

            if (isStreetFade)
            {
                IsHoldingDialogueForMobilePushIn = false;
                SyncInteriorFraming(0.5f, 0.5f, 0f);
                // Keep only the dissolving nocturnal indigo curtain over the live 3D street
                SetInteriorElementsVisible(false);
                _fadeCurtainImg.gameObject.SetActive(true);
                _fadeCurtainImg.color = new Color(0.03f, 0.05f, 0.11f, Mathf.Clamp01(run.StreetRevealFade));
                return;
            }

            // Start the establishing-shot timer only once the room itself is actually visible on screen.
            if (run.Phase != _activeInteriorPhase)
            {
                _activeInteriorPhase = run.Phase;
                _interiorSceneStartTime = run.ElapsedSeconds;
                _focusInitialized = false;
            }

            SetInteriorElementsVisible(true);
            float t = run.ElapsedSeconds;
            AnimateNandaSprite(t);

            if (isOpening)
            {
                SyncOpening(run.Opening, t);
            }
            else if (isCatRoom)
            {
                _fadeCurtainImg.gameObject.SetActive(false);
                SyncCatRoom(run.CatRoom, t);
            }
            else
            {
                _fadeCurtainImg.gameObject.SetActive(false);
                SyncFlowerHouse(run.FlowerHouse, t);
            }

            // Mobile establishing-shot -> push-in + smooth pan following Yuna (desktop remains untouched 16:9).
            float targetFocusX = _yunaRect != null ? _yunaRect.anchorMin.x : 0.5f;
            float targetFocusY = _yunaRect != null ? Mathf.Clamp01(_yunaRect.anchorMin.y + 0.14f) : 0.35f;
            float dt = Time.deltaTime > 0f ? Mathf.Min(Time.deltaTime, 0.05f) : 0.016f;
            if (!_focusInitialized)
            {
                _smoothedFocusX = targetFocusX;
                _smoothedFocusY = targetFocusY;
                _focusInitialized = true;
            }
            else
            {
                float follow = Mathf.Clamp01(dt * 4.5f);
                _smoothedFocusX = Mathf.Lerp(_smoothedFocusX, targetFocusX, follow);
                _smoothedFocusY = Mathf.Lerp(_smoothedFocusY, targetFocusY, follow);
            }

            float sceneElapsed = Mathf.Max(0f, t - _interiorSceneStartTime);
            SyncInteriorFraming(_smoothedFocusX, _smoothedFocusY, sceneElapsed);
        }

        private void SyncInteriorFraming(float focusNormX, float focusNormY, float sceneElapsed)
        {
            Vector2 viewport = _canvasRect.rect.size;
            bool isMobileViewport = Application.isMobilePlatform || Screen.width < 900 || Screen.height < 600;
            IsHoldingDialogueForMobilePushIn = CityInteriorFraming.ShouldHoldDialogueForPushIn(sceneElapsed, isMobileViewport);
            CityInteriorCameraTransform cam = CityInteriorFraming.EvaluateMobileCamera(
                viewport.x,
                viewport.y,
                focusNormX,
                focusNormY,
                sceneElapsed,
                isMobileViewport);
            _interiorRect.localScale = new Vector3(cam.Scale, cam.Scale, 1f);
            _interiorRect.anchoredPosition = new Vector2(cam.OffsetX, cam.OffsetY);
        }

        private void SetInteriorElementsVisible(bool visible)
        {
            _letterboxImage.gameObject.SetActive(visible);
            _interiorRect.gameObject.SetActive(visible);
            _backdropImage.gameObject.SetActive(visible);
            _yunaShadowRect.gameObject.SetActive(visible);
            _yunaRect.gameObject.SetActive(visible);
            _nandaGlowRect.gameObject.SetActive(visible);
            _nandaRect.gameObject.SetActive(visible);
            if (!visible)
            {
                _skylightBeamRect.gameObject.SetActive(false);
                _ladderGroup.SetActive(false);
            }
        }

        private void SyncOpening(CityOpening opening, float elapsed)
        {
            _backdropImage.texture = _yunaHomeTex != null ? _yunaHomeTex : _flowerHouseTex;
            float zoom = 1.0f + Mathf.Clamp01(opening.ElapsedSeconds * 0.006f) * 0.04f;
            _backdropRect.localScale = new Vector3(zoom, zoom, 1f);
            _skylightBeamRect.gameObject.SetActive(false);
            _ladderGroup.SetActive(false);

            // Yuna grounded on her home's wooden floorboards: breathing/blinking during dialogue -> running out the door!
            const float homeFloorY = 0.072f;
            bool walkingOut = opening.IsWalkingOut;
            float breathScaleY = walkingOut ? 1.0f : (1.0f + Mathf.Sin(elapsed * 2.5f) * 0.018f);

            _yunaRect.anchorMin = new Vector2(opening.YunaX, homeFloorY);
            _yunaRect.anchorMax = new Vector2(opening.YunaX, homeFloorY);
            _yunaRect.anchoredPosition = new Vector2(0f, -6f);
            _yunaRect.localScale = new Vector3(1.12f, 1.12f * breathScaleY, 1f);
            UpdateYunaSpriteFrame(false, true, walkingOut, 0f, opening.WalkCycle, 0f, elapsed);

            _yunaShadowRect.anchorMin = new Vector2(opening.YunaX, homeFloorY);
            _yunaShadowRect.anchorMax = new Vector2(opening.YunaX, homeFloorY);
            _yunaShadowRect.anchoredPosition = Vector2.zero;
            _yunaShadowRect.localScale = new Vector3(1.12f, 1.12f, 1f);
            _yunaShadowImg.color = new Color(0.05f, 0.03f, 0.02f, 0.52f);

            // Nanda hovers warmly in front of Yuna during dialogue, then flies ahead through the open front door!
            Vector2 targetNanda = walkingOut
                ? new Vector2(
                    Mathf.Lerp(0.52f, 0.90f, Mathf.Clamp01(opening.WalkOutProgress * 1.45f)),
                    0.34f + Mathf.Sin(elapsed * 3.8f) * 0.025f)
                : new Vector2(
                    0.50f + Mathf.Sin(elapsed * 1.6f) * 0.018f,
                    0.31f + Mathf.Sin(elapsed * 2.8f) * 0.022f);

            if (!_nandaInitialized)
            {
                _nandaAnchorPos = targetNanda;
                _nandaInitialized = true;
            }
            else
            {
                _nandaAnchorPos = Vector2.Lerp(_nandaAnchorPos, targetNanda, Mathf.Clamp01(Time.deltaTime * 5.0f));
            }

            PlaceNanda(_nandaAnchorPos, faceRight: walkingOut, elapsed: elapsed);

            // Smooth crossfade to nocturnal indigo as Yuna steps through the doorway into the 3D street
            float fadeAlpha = walkingOut ? Mathf.InverseLerp(0.62f, 1.0f, opening.WalkOutProgress) : 0f;
            _fadeCurtainImg.gameObject.SetActive(fadeAlpha > 0.005f);
            _fadeCurtainImg.color = new Color(0.03f, 0.05f, 0.11f, fadeAlpha);
        }

        private void SyncCatRoom(CityCatRoomMiniStage cr, float elapsed)
        {
            _backdropImage.texture = _catRoomTex;
            _backdropRect.localScale = Vector3.one;
            _skylightBeamRect.gameObject.SetActive(true);
            _ladderGroup.SetActive(true);

            // Pulse radial moonbeam over ceiling skylight exit
            float beamPulse = 0.90f + 0.12f * Mathf.Sin(elapsed * 2.4f);
            _skylightBeamRect.localScale = Vector3.one * beamPulse;
            _skylightBeamImg.color = new Color(0.55f, 0.90f, 1.0f, 0.38f + 0.12f * Mathf.Sin(elapsed * 2.4f));

            // Position & animate Yuna: grounded on floorboards (compensating 10px cell bottom_pad so soles touch floor!)
            bool isClimbing = cr.IsClimbingLadder;
            bool isRunning = !isClimbing && cr.IsGrounded && Mathf.Abs(cr.VelX) > 0.02f;
            float breathScaleY = (isRunning || isClimbing) ? 1.0f : (1.0f + Mathf.Sin(elapsed * 2.6f) * 0.018f);
            float faceSign = isClimbing ? 1f : (cr.FacingRight ? 1f : -1f);

            _yunaRect.anchorMin = new Vector2(cr.YunaX, cr.YunaY);
            _yunaRect.anchorMax = new Vector2(cr.YunaX, cr.YunaY);
            _yunaRect.anchoredPosition = new Vector2(0f, -6f);
            _yunaRect.localScale = new Vector3(faceSign, breathScaleY, 1f);
            UpdateYunaSpriteFrame(isClimbing, cr.IsGrounded, isRunning, cr.VelY, cr.WalkCycle, cr.ClimbCycle, elapsed);

            // Grounded contact shadow directly beneath her shoes on the floorboards (fades smoothly as she climbs up!)
            float heightAboveFloor = Mathf.Max(0f, cr.YunaY - cr.FloorY);
            float shadowAlpha = isClimbing
                ? Mathf.Clamp01(1f - heightAboveFloor * 4.5f) * 0.55f
                : Mathf.Clamp(1.0f - heightAboveFloor * 2.2f, 0.30f, 1.0f) * 0.58f;
            float shadowScale = Mathf.Clamp(1.0f - heightAboveFloor * 1.8f, 0.35f, 1.0f);
            _yunaShadowRect.anchorMin = new Vector2(cr.YunaX, cr.FloorY);
            _yunaShadowRect.anchorMax = new Vector2(cr.YunaX, cr.FloorY);
            _yunaShadowRect.anchoredPosition = Vector2.zero;
            _yunaShadowRect.localScale = new Vector3(shadowScale, shadowScale, 1f);
            _yunaShadowImg.color = new Color(0.05f, 0.03f, 0.02f, shadowAlpha);

            // Real animated blue fairy Nanda beckons at the ladder base, then flies joyfully upward beside Yuna!
            Vector2 targetNanda;
            if (!isClimbing)
            {
                targetNanda = new Vector2(
                    cr.LadderX - 0.09f + Mathf.Sin(elapsed * 1.8f) * 0.018f,
                    0.26f + Mathf.Sin(elapsed * 3.0f) * 0.022f);
            }
            else
            {
                targetNanda = new Vector2(
                    cr.LadderX - 0.11f + Mathf.Sin(elapsed * 2.2f) * 0.016f,
                    Mathf.Min(0.86f, cr.YunaY + 0.16f) + Mathf.Sin(elapsed * 3.4f) * 0.018f);
            }

            if (!_nandaInitialized)
            {
                _nandaAnchorPos = targetNanda;
                _nandaInitialized = true;
            }
            else
            {
                _nandaAnchorPos = Vector2.Lerp(_nandaAnchorPos, targetNanda, Mathf.Clamp01(Time.deltaTime * 4.0f));
            }

            bool nandaFaceRight = cr.YunaX >= _nandaAnchorPos.x;
            PlaceNanda(_nandaAnchorPos, nandaFaceRight, elapsed);
        }

        private void SyncFlowerHouse(CityFlowerHouseCinematic flower, float elapsed)
        {
            _backdropImage.texture = _flowerHouseTex;
            float zoom = 1.0f + Mathf.Clamp01(flower.ElapsedSeconds * 0.008f) * 0.06f;
            _backdropRect.localScale = new Vector3(zoom, zoom, 1f);
            _skylightBeamRect.gameObject.SetActive(false);
            _ladderGroup.SetActive(false);

            // Yuna stands grounded on the wooden foreground floor admiring the flowers
            const float flowerFloorY = 0.08f;
            float breathScaleY = 1.0f + Mathf.Sin(elapsed * 2.4f) * 0.018f;
            float faceSign = Mathf.Sin(flower.ElapsedSeconds * 0.65f) >= -0.25f ? 1.10f : -1.10f;
            _yunaRect.anchorMin = new Vector2(0.45f, flowerFloorY);
            _yunaRect.anchorMax = new Vector2(0.45f, flowerFloorY);
            _yunaRect.anchoredPosition = new Vector2(0f, -6f);
            _yunaRect.localScale = new Vector3(faceSign, 1.10f * breathScaleY, 1f);
            UpdateYunaSpriteFrame(false, true, false, 0f, 0f, 0f, elapsed);

            _yunaShadowRect.anchorMin = new Vector2(0.45f, flowerFloorY);
            _yunaShadowRect.anchorMax = new Vector2(0.45f, flowerFloorY);
            _yunaShadowRect.anchoredPosition = Vector2.zero;
            _yunaShadowRect.localScale = new Vector3(1.10f, 1.10f, 1f);
            _yunaShadowImg.color = new Color(0.05f, 0.03f, 0.02f, 0.50f);

            Vector2 nandaPos = new Vector2(0.56f + Mathf.Sin(elapsed * 1.6f) * 0.015f, 0.28f + Mathf.Sin(elapsed * 2.8f) * 0.022f);
            PlaceNanda(nandaPos, faceRight: false, elapsed: elapsed);
        }

        private void UpdateYunaSpriteFrame(
            bool isClimbing,
            bool isGrounded,
            bool isRunning,
            float velY,
            float walkCycle,
            float climbCycle,
            float elapsed)
        {
            if (isClimbing && _yunaClimbAtlas != null)
            {
                // 4x1 back-view climbing sheet (4 frames: Left reach -> Pull -> Right reach -> Pull)
                int col = Mathf.FloorToInt(climbCycle) & 3;
                _yunaImg.texture = _yunaClimbAtlas;
                _yunaImg.uvRect = new Rect(col * 0.25f, 0f, 0.25f, 1f);
                return;
            }

            if (isRunning && _yunaRunAtlas != null)
            {
                // 4x2 run sheet (8 frames: Row 0 = top frames 0..3, Row 1 = bottom frames 4..7)
                int frame = Mathf.FloorToInt(walkCycle * 1.45f) & 7;
                int col = frame % 4;
                int rowFromTop = frame / 4;
                float u = col * 0.25f;
                float v = (1 - rowFromTop) * 0.5f;
                _yunaImg.texture = _yunaRunAtlas;
                _yunaImg.uvRect = new Rect(u, v, 0.25f, 0.5f);
                return;
            }

            if (_yunaIdleJumpAtlas != null)
            {
                // 4x1 idle/blink/jump/fall sheet: [0]=Idle, [1]=Blink, [2]=Jump Up, [3]=Fall
                int col;
                if (!isGrounded)
                {
                    col = velY > 0.06f ? 2 : 3;
                }
                else
                {
                    float blinkPhase = elapsed % 3.6f;
                    col = blinkPhase > 3.44f ? 1 : 0;
                }

                _yunaImg.texture = _yunaIdleJumpAtlas;
                _yunaImg.uvRect = new Rect(col * 0.25f, 0f, 0.25f, 1f);
                return;
            }

            _yunaImg.texture = _yunaFallbackTex;
            _yunaImg.uvRect = new Rect(0f, 0f, 1f, 1f);
        }

        private void AnimateNandaSprite(float elapsed)
        {
            if (_nandaFlightAtlas == null)
            {
                return;
            }

            // Nanda_Flight_Atlas_v1 is 4x2 (8 frames of fluttering wings)
            int frame = Mathf.FloorToInt(elapsed * 10f) % 8;
            int col = frame % 4;
            int rowFromTop = frame / 4;
            float u = col * 0.25f;
            float v = (1 - rowFromTop) * 0.5f;
            _nandaImg.uvRect = new Rect(u, v, 0.25f, 0.5f);
        }

        private void PlaceNanda(Vector2 anchorPos, bool faceRight, float elapsed)
        {
            _nandaRect.anchorMin = anchorPos;
            _nandaRect.anchorMax = anchorPos;
            _nandaRect.anchoredPosition = Vector2.zero;
            // Nanda_Flight_Atlas_v1 naturally faces left; flip X when facing right
            _nandaRect.localScale = new Vector3(faceRight ? -1f : 1f, 1f, 1f);

            _nandaGlowRect.anchorMin = anchorPos;
            _nandaGlowRect.anchorMax = anchorPos;
            _nandaGlowRect.anchoredPosition = Vector2.zero;
            float auraPulse = 0.92f + 0.12f * Mathf.Sin(elapsed * 4.2f);
            _nandaGlowRect.localScale = Vector3.one * auraPulse;
        }

        private static Texture2D CreateRadialGlowTexture(int size, float power)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - dist), power);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
