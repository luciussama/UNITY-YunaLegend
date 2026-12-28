using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YunaLegend.Presentation
{
    /// <summary>Capability-only gate for gameplay touch controls; stage visibility remains stage-owned.</summary>
    [DefaultExecutionOrder(31000)]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TouchControlVisibility : MonoBehaviour
    {
        private CanvasGroup group;
        private bool? lastReportedCapability;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int YunaTouchCapacity();
#endif
        public static bool HasTouch
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                // WebGL can register a virtual Touchscreen on non-touch hardware.
                // Browser API support is also insufficient; maxTouchPoints is capability.
                return YunaTouchCapacity() > 0;
#else
                return Input.touchSupported || Touchscreen.current != null;
#endif
            }
        }

        public static void Attach(GameObject control)
        {
            var gate = control.GetComponent<TouchControlVisibility>() ?? control.AddComponent<TouchControlVisibility>();
            if (Application.isPlaying)
            {
                gate.Apply(HasTouch);
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                Apply(HasTouch);
            }
        }

        private void LateUpdate()
        {
            Apply(HasTouch);
        }

        public void Apply(bool touchCapable)
        {
            if (group == null)
            {
                group = GetComponent<CanvasGroup>();
            }
            group.alpha = touchCapable ? 1f : 0f;
            group.interactable = touchCapable;
            group.blocksRaycasts = touchCapable;
            if (Application.isPlaying && lastReportedCapability != touchCapable)
            {
                lastReportedCapability = touchCapable;
                YunaLegend.Qa.Runtime.WebQaRuntime.LogEvent("touch_control_visibility",
                    $"scene={gameObject.scene.name};control={name};hasTouch={touchCapable};alpha={group.alpha}");
            }
        }
    }
}
