using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// D-Pad virtual unificado em cruz de 4 direcoes para DreamWorld (mobile/WebGL):
    /// - 12h = cima (+Y), 6h = baixo (-Y), 9h = esquerda (-X), 3h = direita (+X).
    /// - Cima controla exclusivamente o eixo vertical (escalada/voo na folha), nunca dispara salto.
    /// - Suporta arraste continuo entre direcoes sem soltar o dedo e rastreia pointerId dedicado
    ///   para que tocar/soltar PULAR com outro polegar nunca interrompa o movimento mantido.
    /// - Setas e cruz desenhadas proceduralmente em Texture2D para nitidez garantida em WebGL mobile.
    /// </summary>
    public sealed class DreamWorldVirtualDPad : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        private const float Deadzone = 0.16f;
        private const float AxisThreshold = 0.30f;
        private const int InvalidPointer = int.MinValue;

        private RectTransform hitArea;
        private RectTransform padArea;
        private RectTransform thumbIndicator;
        private Image upHighlight;
        private Image downHighlight;
        private Image leftHighlight;
        private Image rightHighlight;
        private float maxRadius = 64f;
        private int activePointerId = InvalidPointer;
        private Action<Vector2> onAxisChanged;

        public Vector2 Axis { get; private set; }

        public void Bind(Action<Vector2> axisChanged)
        {
            onAxisChanged = axisChanged;
        }

        public void ApplySizing(float dpadSize, Vector2 anchoredPos)
        {
            float defaultPad = dpadSize * 0.28f;
            ApplySizing(dpadSize, anchoredPos, new Vector4(defaultPad, defaultPad, defaultPad, defaultPad));
        }

        public void ApplySizing(float dpadSize, Vector2 visualCenterPos, Vector4 hitMarginLbrt)
        {
            if (hitArea == null)
            {
                hitArea = GetComponent<RectTransform>();
            }

            if (padArea == null)
            {
                padArea = hitArea;
            }

            float extraLeft = Mathf.Max(0f, hitMarginLbrt.x);
            float extraBottom = Mathf.Max(0f, hitMarginLbrt.y);
            float extraRight = Mathf.Max(0f, hitMarginLbrt.z);
            float extraTop = Mathf.Max(0f, hitMarginLbrt.w);

            if (hitArea != null)
            {
                float hitW = dpadSize + extraLeft + extraRight;
                float hitH = dpadSize + extraBottom + extraTop;
                hitArea.sizeDelta = new Vector2(hitW, hitH);
                hitArea.anchoredPosition = new Vector2(
                    visualCenterPos.x + (extraRight - extraLeft) * 0.5f,
                    visualCenterPos.y + (extraTop - extraBottom) * 0.5f);
            }

            if (padArea != null && padArea != hitArea)
            {
                padArea.sizeDelta = new Vector2(dpadSize, dpadSize);
                padArea.anchoredPosition = new Vector2(
                    (extraLeft - extraRight) * 0.5f,
                    (extraBottom - extraTop) * 0.5f);
            }
            else if (padArea != null)
            {
                padArea.anchoredPosition = visualCenterPos;
                padArea.sizeDelta = new Vector2(dpadSize, dpadSize);
            }

            maxRadius = dpadSize * 0.36f;

            if (thumbIndicator != null)
            {
                float thumbSize = dpadSize * 0.20f;
                thumbIndicator.sizeDelta = new Vector2(thumbSize, thumbSize);
            }

            float armOffset = dpadSize * 0.28f;
            float armLength = dpadSize * 0.30f;
            float armThickness = dpadSize * 0.24f;
            SizeArm(upHighlight, new Vector2(0f, armOffset), new Vector2(armThickness, armLength));
            SizeArm(downHighlight, new Vector2(0f, -armOffset), new Vector2(armThickness, armLength));
            SizeArm(leftHighlight, new Vector2(-armOffset, 0f), new Vector2(armLength, armThickness));
            SizeArm(rightHighlight, new Vector2(armOffset, 0f), new Vector2(armLength, armThickness));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != InvalidPointer && activePointerId != eventData.pointerId)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetInput();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetInput();
        }

        private void OnDisable()
        {
            ResetInput();
        }

        private void ResetInput()
        {
            activePointerId = InvalidPointer;
            SetAxis(Vector2.zero, Vector2.zero);
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (padArea == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                padArea, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            Vector2 clamped = Vector2.ClampMagnitude(local, maxRadius);
            Vector2 normalized = clamped / Mathf.Max(1f, maxRadius);
            if (normalized.magnitude < Deadzone)
            {
                SetAxis(Vector2.zero, clamped * 0.35f);
                return;
            }

            float x = 0f;
            float y = 0f;
            if (Mathf.Abs(normalized.x) >= AxisThreshold)
            {
                x = normalized.x > 0f ? 1f : -1f;
            }

            if (Mathf.Abs(normalized.y) >= AxisThreshold)
            {
                y = normalized.y > 0f ? 1f : -1f;
            }

            // Se cair na faixa intermediaria entre Deadzone e AxisThreshold, escolhe o eixo dominante.
            if (x == 0f && y == 0f)
            {
                if (Mathf.Abs(normalized.x) >= Mathf.Abs(normalized.y))
                {
                    x = normalized.x > 0f ? 1f : -1f;
                }
                else
                {
                    y = normalized.y > 0f ? 1f : -1f;
                }
            }

            SetAxis(new Vector2(x, y), clamped);
        }

        private void SetAxis(Vector2 nextAxis, Vector2 thumbPos)
        {
            Axis = nextAxis;
            if (thumbIndicator != null)
            {
                thumbIndicator.anchoredPosition = thumbPos;
                var img = thumbIndicator.GetComponent<Image>();
                if (img != null)
                {
                    img.color = nextAxis.sqrMagnitude > 0.01f
                        ? new Color(0.66f, 0.92f, 1f, 0.85f)
                        : new Color(0.76f, 0.88f, 1f, 0.28f);
                }
            }

            SetHighlight(upHighlight, nextAxis.y > 0.5f);
            SetHighlight(downHighlight, nextAxis.y < -0.5f);
            SetHighlight(leftHighlight, nextAxis.x < -0.5f);
            SetHighlight(rightHighlight, nextAxis.x > 0.5f);

            onAxisChanged?.Invoke(nextAxis);
        }

        private static void SetHighlight(Image img, bool active)
        {
            if (img != null)
            {
                img.enabled = active;
            }
        }

        private static void SizeArm(Image img, Vector2 pos, Vector2 size)
        {
            if (img == null)
            {
                return;
            }

            RectTransform rt = img.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static DreamWorldVirtualDPad Create(Transform parent)
        {
            var root = new GameObject("DreamWorld_DPad", typeof(RectTransform), typeof(Image), typeof(DreamWorldVirtualDPad));
            root.transform.SetParent(parent, false);
            var hitRect = root.GetComponent<RectTransform>();
            hitRect.anchorMin = Vector2.zero;
            hitRect.anchorMax = Vector2.zero;
            hitRect.pivot = new Vector2(0.5f, 0.5f);
            hitRect.sizeDelta = new Vector2(460f, 460f);
            hitRect.anchoredPosition = new Vector2(230f, 230f);

            // Zona de toque transparente expandida: captura toques com folga ao redor da cruz visual.
            var hitImg = root.GetComponent<Image>();
            hitImg.color = Color.clear;
            hitImg.raycastTarget = true;

            var visualGo = new GameObject("Visual", typeof(RectTransform), typeof(Image));
            visualGo.transform.SetParent(root.transform, false);
            var visualRect = visualGo.GetComponent<RectTransform>();
            visualRect.anchorMin = new Vector2(0.5f, 0.5f);
            visualRect.anchorMax = new Vector2(0.5f, 0.5f);
            visualRect.pivot = new Vector2(0.5f, 0.5f);
            visualRect.sizeDelta = new Vector2(360f, 360f);
            visualRect.anchoredPosition = Vector2.zero;

            var bg = visualGo.GetComponent<Image>();
            bg.sprite = CreateCrossDPadSprite(256);
            bg.color = Color.white;
            bg.raycastTarget = false;

            var dpad = root.GetComponent<DreamWorldVirtualDPad>();
            dpad.hitArea = hitRect;
            dpad.padArea = visualRect;

            Sprite glowSprite = CreateCircleSprite(64);
            dpad.upHighlight = CreateArmHighlight(visualGo.transform, "Highlight_Up", glowSprite);
            dpad.downHighlight = CreateArmHighlight(visualGo.transform, "Highlight_Down", glowSprite);
            dpad.leftHighlight = CreateArmHighlight(visualGo.transform, "Highlight_Left", glowSprite);
            dpad.rightHighlight = CreateArmHighlight(visualGo.transform, "Highlight_Right", glowSprite);

            var thumbGo = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
            thumbGo.transform.SetParent(visualGo.transform, false);
            var thumbRt = thumbGo.GetComponent<RectTransform>();
            thumbRt.anchorMin = new Vector2(0.5f, 0.5f);
            thumbRt.anchorMax = new Vector2(0.5f, 0.5f);
            thumbRt.pivot = new Vector2(0.5f, 0.5f);
            thumbRt.sizeDelta = new Vector2(64f, 64f);
            var thumbImg = thumbGo.GetComponent<Image>();
            thumbImg.sprite = glowSprite;
            thumbImg.color = new Color(0.76f, 0.88f, 1f, 0.28f);
            thumbImg.raycastTarget = false;
            dpad.thumbIndicator = thumbRt;

            dpad.ApplySizing(360f, new Vector2(220f, 220f));
            return dpad;
        }

        private static Image CreateArmHighlight(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = new Color(0.42f, 0.86f, 1f, 0.45f);
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            int s = Mathf.Max(16, size);
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (s - 1) * 0.5f;
            float invHalf = 1f / half;
            var pixels = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                float dy = (y - half) * invHalf;
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) * invHalf;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Mathf.SmoothStep(0.78f, 0.98f, r);
                    pixels[y * s + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Gera sprite de alta legibilidade sobre folhagem clara e fundo azul escuro:
        /// disco noturno translucido + cruz (+) escura com borda luminosa + 4 setas brancas com contorno escuro.
        /// </summary>
        private static Sprite CreateCrossDPadSprite(int size)
        {
            int s = Mathf.Max(128, size);
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (s - 1) * 0.5f;
            float invHalf = 1f / half;
            var pixels = new Color32[s * s];

            Color discCol = new Color(0.05f, 0.09f, 0.18f, 0.62f);
            Color discRim = new Color(0.70f, 0.88f, 1f, 0.52f);
            Color crossFill = new Color(0.11f, 0.17f, 0.30f, 0.92f);
            Color crossBorder = new Color(0.78f, 0.92f, 1f, 0.95f);
            Color centerHole = new Color(0.05f, 0.08f, 0.16f, 0.95f);
            Color arrowWhite = new Color(1f, 1f, 1f, 1f);

            const float armHalfW = 0.28f;
            const float armLen = 0.84f;
            const float borderW = 0.032f;

            for (int y = 0; y < s; y++)
            {
                float ny = (y - half) * invHalf;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - half) * invHalf;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 0.99f)
                    {
                        pixels[y * s + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = discCol;
                    float rimMask = Mathf.SmoothStep(0.92f, 0.955f, r) * (1f - Mathf.SmoothStep(0.965f, 0.99f, r));
                    col = Color.Lerp(col, discRim, rimMask);
                    col.a *= 1f - Mathf.SmoothStep(0.96f, 0.99f, r);

                    float dV = SdfBox(nx, ny, armHalfW - 0.05f, armLen - 0.05f) - 0.05f;
                    float dH = SdfBox(nx, ny, armLen - 0.05f, armHalfW - 0.05f) - 0.05f;
                    float dCross = Mathf.Min(dV, dH);

                    if (dCross < 0.015f)
                    {
                        float insideMask = 1f - Mathf.SmoothStep(-0.008f, 0.012f, dCross);
                        float borderMask = Mathf.SmoothStep(-borderW - 0.008f, -borderW + 0.008f, dCross);
                        Color crossCol = Color.Lerp(crossFill, crossBorder, borderMask);
                        col = Color.Lerp(col, crossCol, insideMask);
                        col.a = Mathf.Max(col.a, crossCol.a * insideMask);
                    }

                    if (r < 0.16f)
                    {
                        float holeMask = 1f - Mathf.SmoothStep(0.14f, 0.16f, r);
                        col = Color.Lerp(col, centerHole, holeMask);
                    }

                    // 4 setas brancas de alto contraste: 12h (cima), 6h (baixo), 9h (esquerda), 3h (direita)
                    if (IsInsideArrow(nx, ny - 0.56f)
                        || IsInsideArrow(nx, -(ny + 0.56f))
                        || IsInsideArrow(ny, -(nx + 0.56f))
                        || IsInsideArrow(ny, nx - 0.56f))
                    {
                        col = arrowWhite;
                    }

                    pixels[y * s + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SdfBox(float x, float y, float bx, float by)
        {
            float dx = Mathf.Abs(x) - bx;
            float dy = Mathf.Abs(y) - by;
            float outDist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outDist + inDist;
        }

        private static bool IsInsideArrow(float lx, float ly)
        {
            if (Mathf.Abs(lx) <= 0.036f && ly >= -0.105f && ly <= 0.055f)
            {
                return true;
            }

            if (ly >= -0.015f && ly <= 0.125f)
            {
                float tipT = (ly - (-0.015f)) / 0.140f;
                float halfW = Mathf.Lerp(0.130f, 0.0f, tipT);
                if (Mathf.Abs(lx) <= halfW && ly >= Mathf.Abs(lx) * 0.52f - 0.015f)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Botao de acao PULAR com rastreamento independente de pointerId e retorno visual imediato.
    /// Tocar ou soltar PULAR nunca interfere no ponteiro ativo do DreamWorldVirtualDPad.
    /// </summary>
    public sealed class DreamWorldJumpTouchButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, ICancelHandler
    {
        private const int InvalidPointer = int.MinValue;

        private Image background;
        private int activePointerId = InvalidPointer;
        private Action onJumpPressed;

        private static readonly Color IdleColor = new Color(0.11f, 0.18f, 0.34f, 0.86f);
        private static readonly Color PressedColor = new Color(0.28f, 0.58f, 0.88f, 0.96f);

        public void Configure(Image bg, Action jumpPressed)
        {
            background = bg;
            onJumpPressed = jumpPressed;
            if (background != null)
            {
                background.color = IdleColor;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != InvalidPointer && activePointerId != eventData.pointerId)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            if (background != null)
            {
                background.color = PressedColor;
            }

            onJumpPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetVisual();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetVisual();
        }

        private void OnDisable()
        {
            ResetVisual();
        }

        private void ResetVisual()
        {
            activePointerId = InvalidPointer;
            if (background != null)
            {
                background.color = IdleColor;
            }
        }
    }
}
