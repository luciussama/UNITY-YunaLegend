using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YunaLegend.ToyRoom.Runtime
{
    /// <summary>
    /// Analogico virtual para controles mobile/touch na Toy Room.
    /// Captura arraste relativo ao centro da base circular e emite vetor normalizado em [-1, 1].
    /// </summary>
    public sealed class ToyRoomVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float maxRadius = 56f;
        [SerializeField] private float deadZone = 0.1f;

        public Vector2 Value { get; private set; }

        public event Action<Vector2> OnValueChanged;

        public void Configure(RectTransform backgroundRect, RectTransform handleRect, float radius = 56f, float deadZoneThreshold = 0.1f)
        {
            background = backgroundRect;
            handle = handleRect;
            maxRadius = Mathf.Max(8f, radius);
            deadZone = Mathf.Clamp01(deadZoneThreshold);
            ResetStick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (background == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                return;
            }

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
            if (handle != null)
            {
                handle.anchoredPosition = clamped;
            }

            Vector2 normalized = clamped / maxRadius;
            if (normalized.magnitude < deadZone)
            {
                normalized = Vector2.zero;
            }

            SetValue(normalized);
        }

        private void ResetStick()
        {
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }

            SetValue(Vector2.zero);
        }

        private void SetValue(Vector2 next)
        {
            if ((Value - next).sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Value = next;
            OnValueChanged?.Invoke(Value);
        }

        public static Sprite CreateCircleSprite(int size, float innerRadiusRatio, float outerRadiusRatio)
        {
            return YunaLegend.Presentation.MobileControlVisuals.CreateCircleSprite(size, innerRadiusRatio, outerRadiusRatio);
        }

        public static Sprite CreateLegacyJoystickBaseSprite(int size = 256)
        {
            return YunaLegend.Presentation.MobileControlVisuals.CreateLegacyJoystickBaseSprite(size);
        }

        public static Sprite CreateGoldenOrbSprite(int size = 256, float borderThickness = 0.055f)
        {
            return YunaLegend.Presentation.MobileControlVisuals.CreateGoldenOrbSprite(size, borderThickness);
        }

        public static Sprite CreateDashedRingSprite(int size = 256, int dashCount = 24)
        {
            return YunaLegend.Presentation.MobileControlVisuals.CreateDashedRingSprite(size, dashCount);
        }
    }
}
