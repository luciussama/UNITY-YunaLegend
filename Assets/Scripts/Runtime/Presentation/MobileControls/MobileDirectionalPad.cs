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
        private int pointer = int.MinValue;
        private RectTransform area;
        private RectTransform thumb;
        private Action<Vector2> changed;
        private bool analog;
        private bool previousJump;
        public Vector2 Direction { get; private set; }
        public bool CrouchHeld => Direction.y < -0.42f;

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
            if (thumb != null)
            {
                thumb.sizeDelta = Vector2.one * area.rect.width * 0.40f;
            }
        }

        private void UpdateInput(PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out Vector2 local))
            {
                return;
            }
            float radius = Mathf.Max(1f, area.rect.width * 0.32f);
            Vector2 vector = Vector2.ClampMagnitude(local / radius, 1f);
            if (vector.magnitude < 0.18f)
            {
                vector = Vector2.zero;
            }
            if (thumb != null)
            {
                thumb.anchoredPosition = vector * radius;
            }
            if (!analog)
            {
                vector.x = Mathf.Abs(vector.x) < 0.35f ? 0f : Mathf.Sign(vector.x);
                vector.y = Mathf.Abs(vector.y) < 0.35f ? 0f : Mathf.Sign(vector.y);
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
