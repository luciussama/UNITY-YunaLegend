using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    public sealed class MobileHoldButton : Button
    {
        public Action<bool> HeldChanged;
        private readonly HashSet<int> fingers = new HashSet<int>();

        public override void OnPointerDown(PointerEventData data)
        {
            base.OnPointerDown(data);
            if (!IsActive() || !IsInteractable() || data.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            if (fingers.Add(data.pointerId) && fingers.Count == 1)
            {
                HeldChanged?.Invoke(true);
            }
        }

        public override void OnPointerUp(PointerEventData data)
        {
            base.OnPointerUp(data);
            if (fingers.Remove(data.pointerId) && fingers.Count == 0)
            {
                HeldChanged?.Invoke(false);
            }
        }

        protected override void OnDisable()
        {
            fingers.Clear();
            HeldChanged?.Invoke(false);
            base.OnDisable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused)
            {
                return;
            }
            fingers.Clear();
            HeldChanged?.Invoke(false);
        }
    }
}
