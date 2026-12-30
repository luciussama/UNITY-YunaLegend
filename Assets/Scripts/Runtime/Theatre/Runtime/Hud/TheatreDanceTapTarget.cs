using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Pointer-down taps: independent pointer IDs allow simultaneous two-lane chords.</summary>
    public sealed class TheatreDanceTapTarget : MonoBehaviour, IPointerDownHandler
    {
        public TheatreDanceDirection Direction { get; set; }
        public Action<TheatreDanceDirection> Pressed { get; set; }
        public Action<TheatreDanceDirection, bool> InputPressed { get; set; }
        public void OnPointerDown(PointerEventData data)
        {
            bool touch = data is ExtendedPointerEventData pointer
                ? pointer.pointerType == UIPointerType.Touch
                : data.pointerId >= 0;
            InputPressed?.Invoke(Direction, touch);
            Pressed?.Invoke(Direction);
        }
    }
}
