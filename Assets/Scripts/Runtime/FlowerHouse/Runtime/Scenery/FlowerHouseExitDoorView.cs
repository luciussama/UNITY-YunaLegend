using UnityEngine;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Real painted double door sliced pixel-for-pixel from flower_house_map_2d.png
    /// covering exact world rect X in [-2.0625, +2.0625], Z in [27.9846, 33.6583].
    /// Sits flat on the map plane seamlessly when closed. Rodada B: the
    /// door is the passage into the garden — it opens by proximity
    /// (Yuna Z > 25.5) and the painted leaves swing outward to reveal
    /// the garden panel behind (the old starry portal sprite now sits
    /// below the garden panel and is never seen).
    /// </summary>
    public sealed class FlowerHouseExitDoorView : MonoBehaviour
    {
        public const float DoorBottomZ = 27.9846f;
        public const float DoorTopZ = 33.6583f;
        public const float DoorHalfWidth = 2.0625f;
        public const float DoorDepth = DoorTopZ - DoorBottomZ;

        private Transform _leftLeafPivot;
        private Transform _rightLeafPivot;
        private Vector3 _leftClosedScale = Vector3.one;
        private Vector3 _rightClosedScale = Vector3.one;
        private SpriteRenderer _portalRenderer;
        private SpriteRenderer _portalGlowRenderer;
        private AudioSource _doorAudio;
        private AudioClip _doorOpenClip;
        private bool _isOpening;
        private float _openProgress;

        public void Initialize(FlowerHouseSpriteLibrary sprites)
        {
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;

            Quaternion flatOnMap = Quaternion.Euler(90f, 0f, 0f);

            // 1. Flat moonlight starry portal directly on the map plane behind the closed leaves.
            // Rodada B: sortingOrder -201 keeps it below the garden panel
            // (-199), so opening the door reveals the garden, not the portal.
            var portalGo = new GameObject("MoonlightStarryPortal");
            portalGo.transform.SetParent(transform, false);
            portalGo.transform.position = new Vector3(0f, 0.008f, DoorBottomZ + DoorDepth * 0.5f);
            portalGo.transform.rotation = flatOnMap;

            Sprite portalSprite = BuildMoonlightPortalSprite();
            _portalRenderer = portalGo.AddComponent<SpriteRenderer>();
            _portalRenderer.sprite = portalSprite;
            _portalRenderer.sortingOrder = -201;
            _portalRenderer.color = new Color(1f, 1f, 1f, 0f);
            if (portalSprite.bounds.size.x > 0.001f && portalSprite.bounds.size.y > 0.001f)
            {
                portalGo.transform.localScale = new Vector3(
                    (DoorHalfWidth * 2f) / portalSprite.bounds.size.x,
                    DoorDepth / portalSprite.bounds.size.y,
                    1f);
            }

            // Soft luminous moonlight spill glowing onto the threshold as the door opens
            var glowGo = new GameObject("MoonlightDoorSpill");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.position = new Vector3(0f, 0.012f, DoorBottomZ + 1.2f);
            glowGo.transform.rotation = flatOnMap;
            glowGo.transform.localScale = new Vector3(4.2f, 5.2f, 1f);
            _portalGlowRenderer = glowGo.AddComponent<SpriteRenderer>();
            _portalGlowRenderer.sprite = sprites.SoftCircle;
            _portalGlowRenderer.color = new Color(0.82f, 0.92f, 1.0f, 0.0f);
            _portalGlowRenderer.sortingOrder = -197;

            // 2. REAL sliced left painted door leaf pivoted at left jamb (0.0, 0.0) at (-2.0625, 27.9846)
            Sprite leftSprite = sprites.DoorLeafLeft;
            var leftGo = new GameObject("LeftRealDoorLeaf");
            leftGo.transform.SetParent(transform, false);
            leftGo.transform.position = new Vector3(-DoorHalfWidth, 0.010f, DoorBottomZ);
            leftGo.transform.rotation = flatOnMap;
            var leftSr = leftGo.AddComponent<SpriteRenderer>();
            leftSr.sprite = leftSprite;
            leftSr.sortingOrder = -198;
            if (leftSprite != null && leftSprite.bounds.size.x > 0.001f && leftSprite.bounds.size.y > 0.001f)
            {
                _leftClosedScale = new Vector3(
                    DoorHalfWidth / leftSprite.bounds.size.x,
                    DoorDepth / leftSprite.bounds.size.y,
                    1f);
                leftGo.transform.localScale = _leftClosedScale;
            }
            _leftLeafPivot = leftGo.transform;

            // 3. REAL sliced right painted door leaf pivoted at right jamb (1.0, 0.0) at (+2.0625, 27.9846)
            Sprite rightSprite = sprites.DoorLeafRight;
            var rightGo = new GameObject("RightRealDoorLeaf");
            rightGo.transform.SetParent(transform, false);
            rightGo.transform.position = new Vector3(DoorHalfWidth, 0.010f, DoorBottomZ);
            rightGo.transform.rotation = flatOnMap;
            var rightSr = rightGo.AddComponent<SpriteRenderer>();
            rightSr.sprite = rightSprite;
            rightSr.sortingOrder = -198;
            if (rightSprite != null && rightSprite.bounds.size.x > 0.001f && rightSprite.bounds.size.y > 0.001f)
            {
                _rightClosedScale = new Vector3(
                    DoorHalfWidth / rightSprite.bounds.size.x,
                    DoorDepth / rightSprite.bounds.size.y,
                    1f);
                rightGo.transform.localScale = _rightClosedScale;
            }
            _rightLeafPivot = rightGo.transform;

            _doorAudio = gameObject.AddComponent<AudioSource>();
            _doorAudio.playOnAwake = false;
            _doorAudio.spatialBlend = 0f;
            _doorAudio.volume = 0.32f;
            _doorOpenClip = BuildDoorOpenClip();
        }

        public void BeginOpen()
        {
            if (_isOpening)
            {
                return;
            }

            _isOpening = true;
            // O portal estrelado NÃO aparece mais ao abrir: atrás da porta agora
            // existe o jardim de verdade (painel + arco de transição), e o portal
            // claro lia como um vazio branco na abertura. Ele segue invisível
            // (alfa 0 da construção); quem revela é o próprio jardim.

            if (_doorAudio != null && _doorOpenClip != null)
            {
                _doorAudio.PlayOneShot(_doorOpenClip);
            }
        }

        public void Tick(float dt)
        {
            if (!_isOpening)
            {
                return;
            }

            _openProgress = Mathf.Clamp01(_openProgress + dt / 0.72f);
            float eased = 1f - Mathf.Pow(1f - _openProgress, 3f);

            // Swing both REAL painted leaves smoothly outward around their outer jamb pivots (1.0 -> 0.14)
            float swingFactor = Mathf.Lerp(1.0f, 0.14f, eased);
            if (_leftLeafPivot != null)
            {
                _leftLeafPivot.localScale = new Vector3(
                    _leftClosedScale.x * swingFactor,
                    _leftClosedScale.y,
                    1f);
            }

            if (_rightLeafPivot != null)
            {
                _rightLeafPivot.localScale = new Vector3(
                    _rightClosedScale.x * swingFactor,
                    _rightClosedScale.y,
                    1f);
            }

            if (_portalGlowRenderer != null)
            {
                float alpha = Mathf.Lerp(0.0f, 0.56f, eased);
                _portalGlowRenderer.color = new Color(0.84f, 0.93f, 1.0f, alpha);
                float s = Mathf.Lerp(3.6f, 5.4f, eased);
                _portalGlowRenderer.transform.localScale = new Vector3(s, s * 1.15f, 1f);
            }
        }

        private static Sprite BuildMoonlightPortalSprite()
        {
            const int w = 110;
            const int h = 168;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color deepNight = new Color(0.08f, 0.14f, 0.28f, 1f);
            Color moonMid = new Color(0.24f, 0.42f, 0.68f, 1f);
            Color moonCore = new Color(0.76f, 0.90f, 1.0f, 1f);
            Color warmThreshold = new Color(0.92f, 0.88f, 0.74f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx * 0.85f + (ny - 0.58f) * (ny - 0.58f) * 1.4f);
                    Color baseCol = Color.Lerp(moonMid, deepNight, Mathf.Clamp01(radial * 1.15f));

                    // Luminous moonlit haze in the center & gentle warm floor spill near bottom sill
                    float glow = Mathf.Exp(-radial * radial * 3.8f);
                    baseCol = Color.Lerp(baseCol, moonCore, glow * 0.78f);

                    float sillGlow = Mathf.Clamp01(1f - ny * 4.5f) * (1f - Mathf.Abs(nx) * 0.6f);
                    baseCol = Color.Lerp(baseCol, warmThreshold, sillGlow * 0.35f);

                    // Delicate deterministic twinkling stars in the upper half of the portal
                    int hash = (x * 73856093) ^ (y * 19349663);
                    if (ny > 0.35f && (hash & 511) == 0)
                    {
                        baseCol = Color.Lerp(baseCol, Color.white, 0.90f);
                    }

                    // Subtle dark jamb vignette at outer edges for crisp architectural depth
                    float edgeShade = Mathf.Clamp01((1f - Mathf.Abs(nx)) * 6f);
                    baseCol.r *= Mathf.Lerp(0.45f, 1f, edgeShade);
                    baseCol.g *= Mathf.Lerp(0.45f, 1f, edgeShade);
                    baseCol.b *= Mathf.Lerp(0.55f, 1f, edgeShade);
                    baseCol.a = 1f;

                    tex.SetPixel(x, y, baseCol);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static AudioClip BuildDoorOpenClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.65f;
            int samples = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * 4.2f) * Mathf.Clamp01(t / 0.02f);
                float c5 = Mathf.Sin(2f * Mathf.PI * 523.25f * t);
                float e5 = Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Clamp01((t - 0.08f) / 0.04f);
                float g5 = Mathf.Sin(2f * Mathf.PI * 783.99f * t) * Mathf.Clamp01((t - 0.16f) / 0.04f);
                data[i] = (c5 * 0.45f + e5 * 0.40f + g5 * 0.35f) * env * 0.32f;
            }

            var clip = AudioClip.Create("FlowerHouseDoorOpen", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
