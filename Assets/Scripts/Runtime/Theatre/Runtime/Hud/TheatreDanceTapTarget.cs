using System;
using UnityEngine;
using UnityEngine.EventSystems;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Pointer-down taps: independent pointer IDs allow simultaneous two-lane chords.</summary>
    public sealed class TheatreDanceTapTarget : MonoBehaviour, IPointerDownHandler
    {
        public TheatreDanceDirection Direction { get; set; }
        public Action<TheatreDanceDirection> Pressed { get; set; }
        public void OnPointerDown(PointerEventData data)
        {
            Pressed?.Invoke(Direction);
        }
    }
}
