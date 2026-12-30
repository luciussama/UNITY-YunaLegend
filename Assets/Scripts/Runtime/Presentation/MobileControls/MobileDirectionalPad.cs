using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    /// <summary>Shared directional input with one owning pointer; action fingers remain independent.</summary>
    [ExecuteAlways]
    public sealed class MobileDirectionalPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        private const string ExpandedHitboxName = "TouchHitbox";

        private int pointer = int.MinValue;
        private RectTransform area;
        private RectTransform thumb;
        private RectTransform expandedHitbox;
        private Action<Vector2> changed;
        private bool analog;
        private bool previousJump;
        private bool fullRegionDominantAxis;

        public Vector2 Direction { get; private set; }
        public bool CrouchHeld => Direction.y < -0.42f;
        public bool FullRegionDominantAxis => fullRegionDominantAxis;

        public static MobileDirectionalPad Create(Transform parent, Action<Vector2> changed, bool analog = false)
        {
            var go = new GameObject(analog ? "Mobile_Analog" : "Mobile_DPad", typeof(RectTransform), typeof(Image), typeof(MobileDirectionalPad));
            go.transform.SetParent(parent, false);
            var pad = go.GetComponent<MobileDirectionalPad>();
            pad.area = go.GetComponent<RectTransform>();
            pad.changed = changed;
            pad.analog = analog;
            var image = go.GetComponent<Image>();
            image.sprite = analog ? MobileControlVisuals.AnalogSprite : MobileControlVisuals.DPadSprite;
            image.color = Color.white;
            image.raycastTarget = true;
            if (analog)
            {
                var handle = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
                handle.transform.SetParent(go.transform, false);
                pad.thumb = handle.GetComponent<RectTransform>();
                pad.thumb.anchorMin = pad.thumb.anchorMax = new Vector2(0.5f, 0.5f);
                var handleImage = handle.GetComponent<Image>();
                handleImage.sprite = MobileControlVisuals.ActionSprite;
                handleImage.raycastTarget = false;
            }
            MobileControlLayout.Attach(pad.area, false);
            return pad;
        }

        /// <summary>
        /// Opt-in (desligado por padrao para nao alterar outras fases): mantem o visual
        /// exato do D-PAD, expande a area de toque transparente para todo o entorno
        /// (cantos e lateral) e resolve a direcao pela posicao relativa ao centro do pad.
        /// </summary>
        public void SetFullRegionDominantAxis(bool enabled)
        {
            fullRegionDominantAxis = enabled;
            if (area == null)
            {
                area = GetComponent<RectTransform>();
            }

            if (enabled)
            {
                EnsureExpandedHitbox();
                if (expandedHitbox != null)
                {
                    expandedHitbox.gameObject.SetActive(true);
                }
            }
            else if (expandedHitbox != null)
            {
                expandedHitbox.gameObject.SetActive(false);
            }
        }

        /// <summary>Alterna entre D-pad digital e analogico proporcional (ex.: voo entre espinhos).</summary>
        public void SetAnalogMode(bool value)
        {
            if (analog == value)
            {
                return;
            }

            analog = value;
            var image = GetComponent<Image>();
            image.sprite = analog ? MobileControlVisuals.AnalogSprite : MobileControlVisuals.DPadSprite;
            if (analog && thumb == null)
            {
                var handle = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
                handle.transform.SetParent(transform, false);
                thumb = handle.GetComponent<RectTransform>();
                thumb.anchorMin = thumb.anchorMax = new Vector2(0.5f, 0.5f);
                var handleImage = handle.GetComponent<Image>();
                handleImage.sprite = MobileControlVisuals.ActionSprite;
                handleImage.raycastTarget = false;
            }

            if (thumb != null)
            {
                thumb.gameObject.SetActive(analog);
                thumb.anchoredPosition = Direction * Mathf.Max(1f, area.rect.width * 0.32f);
            }
        }

        public bool ConsumeJumpPressed()
        {
            bool held = Direction.y > 0.42f;
            bool pressed = held && !previousJump;
            previousJump = held;
            return pressed;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != int.MinValue && pointer != data.pointerId)
            {
                return;
            }
            pointer = data.pointerId;
            UpdateInput(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer == data.pointerId)
            {
                UpdateInput(data);
            }
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointer == data.pointerId)
            {
                ResetInput();
            }
        }

        public void OnCancel(BaseEventData data)
        {
            ResetInput();
        }

        private void OnDisable()
        {
            ResetInput();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                ResetInput();
            }
        }

        private void LateUpdate()
        {
            if (area == null)
            {
                area = GetComponent<RectTransform>();
            }

            if (thumb != null && area != null)
            {
                thumb.sizeDelta = Vector2.one * area.rect.width * 0.40f;
            }
        }

        public Vector2 EvaluateLocalOffset(Vector2 local)
        {
            if (area == null)
            {
                area = GetComponent<RectTransform>();
            }

            float width = area != null && area.rect.width > 1f ? area.rect.width : 160f;

            if (fullRegionDominantAxis && !analog)
            {
                float centerDeadzone = Mathf.Max(2f, width * 0.03f);
                if (local.sqrMagnitude < centerDeadzone * centerDeadzone)
                {
                    return Vector2.zero;
                }

                float absX = Mathf.Abs(local.x);
                float absY = Mathf.Abs(local.y);

                // Eixo dominante relativo ao centro; nos cantos diagonais (onde |x| tambem e significativo),
                // preserva o sinal horizontal para que tocar na metade esquerda/direita nos cantos nunca vire zona morta.
                if (absX >= absY)
                {
                    return new Vector2(local.x < 0f ? -1f : 1f, 0f);
                }

                float signY = local.y < 0f ? -1f : 1f;
                if (absX > 0.25f * absY)
                {
                    float signX = local.x < 0f ? -1f : 1f;
                    return new Vector2(signX, signY);
                }

                return new Vector2(0f, signY);
            }

            float radius = Mathf.Max(1f, width * 0.32f);
            Vector2 vector = Vector2.ClampMagnitude(local / radius, 1f);
            if (vector.magnitude < 0.18f)
            {
                vector = Vector2.zero;
            }

            if (!analog)
            {
                vector.x = Mathf.Abs(vector.x) < 0.35f ? 0f : Mathf.Sign(vector.x);
                vector.y = Mathf.Abs(vector.y) < 0.35f ? 0f : Mathf.Sign(vector.y);
            }

            return vector;
        }

        private void EnsureExpandedHitbox()
        {
            if (expandedHitbox == null)
            {
                Transform existing = transform.Find(ExpandedHitboxName);
                if (existing != null)
                {
                    expandedHitbox = existing as RectTransform;
                }
            }

            if (expandedHitbox == null)
            {
                var hitboxGo = new GameObject(ExpandedHitboxName, typeof(RectTransform), typeof(Image));
                hitboxGo.transform.SetParent(transform, false);
                expandedHitbox = hitboxGo.GetComponent<RectTransform>();
                var hitboxImg = hitboxGo.GetComponent<Image>();
                hitboxImg.color = new Color(0f, 0f, 0f, 0f);
                hitboxImg.raycastTarget = true;
            }

            // Cobre todo o quadrado do D-PAD + margens de canto/lateral dentro da zona esquerda de 40%,
            // sem alterar o RectTransform nem o desenho do D-PAD.
            expandedHitbox.anchorMin = new Vector2(-0.22f, -0.22f);
            expandedHitbox.anchorMax = new Vector2(1.38f, 1.24f);
            expandedHitbox.offsetMin = Vector2.zero;
            expandedHitbox.offsetMax = Vector2.zero;
        }

        private void UpdateInput(PointerEventData data)
        {
            if (area == null)
            {
                area = GetComponent<RectTransform>();
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out Vector2 local))
            {
                return;
            }

            Vector2 vector = EvaluateLocalOffset(local);
            if (thumb != null)
            {
                float radius = Mathf.Max(1f, area.rect.width * 0.32f);
                thumb.anchoredPosition = Vector2.ClampMagnitude(local / radius, 1f) * radius;
            }

            SetDirection(vector);
        }

        private void ResetInput()
        {
            pointer = int.MinValue;
            previousJump = false;
            if (thumb != null)
            {
                thumb.anchoredPosition = Vector2.zero;
            }
            SetDirection(Vector2.zero);
        }

        private void SetDirection(Vector2 value)
        {
            if (Direction == value)
            {
                return;
            }
            Direction = value;
            changed?.Invoke(value);
        }
    }
}
