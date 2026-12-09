using UnityEngine;
using UnityEngine.UI;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Renders the 2D/2.5D interior sequences on a dedicated overlay canvas:
    /// - Casa 1 ("Sala de Brinquedo dos Gatos"): playable 2.5D side-scrolling platformer using the approved
    ///   casa1_cat_toy_room backdrop, 2D illustrated 5-year-old Yuna sprite, glowing blue Nanda, and ceiling skylight exit.
    /// - Casa 2 ("A Casa das Flores"): serene breathing interior cinematic with casa2_flower_house backdrop.
    /// </summary>
    public sealed class CityInteriorOverlayView
    {
        private readonly GameObject _root;
        private readonly RawImage _backdropImage;
        private readonly RectTransform _backdropRect;
        private readonly Texture2D _catRoomTex;
        private readonly Texture2D _flowerHouseTex;

        private readonly RectTransform _yunaRect;
        private readonly RectTransform _nandaRect;
        private readonly GameObject _skylightHalo;

        public CityInteriorOverlayView(Transform parent)
        {
            _catRoomTex = Resources.Load<Texture2D>("CityInteriors/casa1_cat_toy_room");
            _flowerHouseTex = Resources.Load<Texture2D>("CityInteriors/casa2_flower_house");
            Texture2D yunaTex = Resources.Load<Texture2D>("CityInteriors/yuna_5anos_2d");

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

            // Illustrated room backdrop
            var bgGo = new GameObject("InteriorBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            bgGo.transform.SetParent(canvasGo.transform, false);
            _backdropRect = bgGo.GetComponent<RectTransform>();
            _backdropRect.anchorMin = Vector2.zero;
            _backdropRect.anchorMax = Vector2.one;
            _backdropRect.offsetMin = Vector2.zero;
            _backdropRect.offsetMax = Vector2.zero;
            _backdropImage = bgGo.GetComponent<RawImage>();
            _backdropImage.color = Color.white;

            // Soft moonlit halo over Casa 1 ceiling skylight exit
            _skylightHalo = new GameObject("SkylightExitHalo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _skylightHalo.transform.SetParent(canvasGo.transform, false);
            var skyRt = _skylightHalo.GetComponent<RectTransform>();
            skyRt.anchorMin = new Vector2(0.68f, 0.78f);
            skyRt.anchorMax = new Vector2(0.68f, 0.78f);
            skyRt.sizeDelta = new Vector2(150f, 150f);
            _skylightHalo.GetComponent<Image>().color = new Color(0.45f, 0.86f, 1.0f, 0.24f);

            // 2D illustrated 5-year-old Yuna sprite
            var yunaGo = new GameObject("Yuna2DSprite", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            yunaGo.transform.SetParent(canvasGo.transform, false);
            _yunaRect = yunaGo.GetComponent<RectTransform>();
            _yunaRect.pivot = new Vector2(0.5f, 0.0f);
            _yunaRect.sizeDelta = new Vector2(96f, 134f);
            var yunaImg = yunaGo.GetComponent<RawImage>();
            yunaImg.texture = yunaTex;
            yunaImg.color = Color.white;

            // Glowing blue fairy Nanda orbiting beside Yuna
            var nandaGo = new GameObject("Nanda2DGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            nandaGo.transform.SetParent(canvasGo.transform, false);
            _nandaRect = nandaGo.GetComponent<RectTransform>();
            _nandaRect.sizeDelta = new Vector2(30f, 30f);
            nandaGo.GetComponent<Image>().color = new Color(0.48f, 0.90f, 1.0f, 0.92f);

            _root.SetActive(false);
        }

        public void Sync(CityRun run)
        {
            bool isCatRoom = run.Phase == CityPhase.CatRoomMiniStage;
            bool isFlowerHouse = run.Phase == CityPhase.FlowerHouseCinematic;
            bool active = isCatRoom || isFlowerHouse;
            _root.SetActive(active);

            if (!active)
            {
                return;
            }

            if (isCatRoom)
            {
                _backdropImage.texture = _catRoomTex;
                _backdropRect.localScale = Vector3.one;
                _skylightHalo.SetActive(true);

                CityCatRoomMiniStage cr = run.CatRoom;
                _yunaRect.anchorMin = new Vector2(cr.YunaX, cr.YunaY);
                _yunaRect.anchorMax = new Vector2(cr.YunaX, cr.YunaY);
                _yunaRect.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(cr.WalkCycle)) * 6f);
                _yunaRect.localScale = new Vector3(cr.FacingRight ? 1f : -1f, 1f, 1f);

                float nandaX = Mathf.Clamp(cr.YunaX + (cr.FacingRight ? -0.06f : 0.06f), 0.08f, 0.92f);
                float nandaY = Mathf.Clamp(cr.YunaY + 0.16f + Mathf.Sin(run.ElapsedSeconds * 3.4f) * 0.02f, 0.15f, 0.92f);
                _nandaRect.anchorMin = new Vector2(nandaX, nandaY);
                _nandaRect.anchorMax = new Vector2(nandaX, nandaY);
                _nandaRect.anchoredPosition = Vector2.zero;
            }
            else
            {
                // Casa 2: A Casa das Flores — serene breathing Ken Burns cinematic
                _backdropImage.texture = _flowerHouseTex;
                float zoom = 1.0f + Mathf.Clamp01(run.FlowerHouse.ElapsedSeconds * 0.008f) * 0.06f;
                _backdropRect.localScale = new Vector3(zoom, zoom, 1f);
                _skylightHalo.SetActive(false);

                // Yuna stands admiring the flowers on the wooden foreground floor
                _yunaRect.anchorMin = new Vector2(0.46f, 0.16f);
                _yunaRect.anchorMax = new Vector2(0.46f, 0.16f);
                _yunaRect.anchoredPosition = Vector2.zero;
                _yunaRect.localScale = new Vector3(Mathf.Sin(run.FlowerHouse.ElapsedSeconds * 0.9f) >= 0f ? 1.12f : -1.12f, 1.12f, 1f);

                float nandaY = 0.34f + Mathf.Sin(run.ElapsedSeconds * 2.6f) * 0.025f;
                _nandaRect.anchorMin = new Vector2(0.56f, nandaY);
                _nandaRect.anchorMax = new Vector2(0.56f, nandaY);
                _nandaRect.anchoredPosition = Vector2.zero;
            }
        }
    }
}
