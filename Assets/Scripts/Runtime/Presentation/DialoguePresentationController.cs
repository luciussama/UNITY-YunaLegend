using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.Presentation
{
    /// <summary>Single authority for dialogue appearance and safe top-center placement on every platform.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class DialoguePresentationController : MonoBehaviour
    {
        private static DialoguePresentationController instance;
        private static readonly List<DialoguePanelView> views = new List<DialoguePanelView>();
        private bool? mobileOverride;
        private Vector2 viewportOverride;
        private float densityOverride;
        private string lastViewportReport;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            views.Clear();
        }

        public static void Register(DialoguePanelView view)
        {
            if (view == null || views.Contains(view))
            {
                return;
            }
            if (instance == null)
            {
                instance = FindFirstObjectByType<DialoguePresentationController>();
                if (instance == null)
                {
                    instance = new GameObject("DialoguePresentationController").AddComponent<DialoguePresentationController>();
                }
            }
            views.Add(view);
        }

        public static void Unregister(DialoguePanelView view)
        {
            views.Remove(view);
        }

        public void SetViewportOverride(bool mobile, float width, float height, float pixelDensity = 0f)
        {
            mobileOverride = mobile;
            viewportOverride = new Vector2(width, height);
            densityOverride = pixelDensity;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int emscripten_get_element_css_size(string target, out double width, out double height);
#endif

        private void LateUpdate()
        {
            ApplyNow();
        }

        public void ApplyNow()
        {
            bool mobile = mobileOverride ?? Application.isMobilePlatform;
            Vector2 pixels = viewportOverride.x > 0f ? viewportOverride : new Vector2(Screen.width, Screen.height);
            // Matches the game's mobile logical viewport; desktop Retina uses native CSS dimensions.
            float density = densityOverride > 0f ? densityOverride : LogicalPixelDensity.Resolve(mobile, pixels);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (viewportOverride.x <= 0f
                && emscripten_get_element_css_size("#unity-canvas", out double cssWidth, out double cssHeight) == 0
                && cssWidth > 0f)
            {
                density = pixels.x / (float)cssWidth;
            }
#endif
            string viewportReport = $"framebuffer={pixels.x}x{pixels.y};density={density};mobile={mobile}";
            if (viewportReport != lastViewportReport)
            {
                lastViewportReport = viewportReport;
                YunaLegend.Qa.Runtime.WebQaRuntime.LogEvent("dialogue_viewport", viewportReport);
            }
            float logicalWidth = pixels.x / density;
            float logicalHeight = pixels.y / density;
            float offset = 0f;
            views.RemoveAll(view => view == null);
            int remaining = 0;
            foreach (DialoguePanelView view in views)
            {
                if (CanPresent(view))
                {
                    remaining++;
                }
            }
            foreach (DialoguePanelView view in views)
            {
                if (!CanPresent(view))
                {
                    continue;
                }
                Canvas canvas = view.GetComponentInParent<Canvas>();
                if (canvas == null)
                {
                    continue;
                }
                canvas = canvas.rootCanvas;
                RectTransform root = (RectTransform)canvas.transform;
                if (root.rect.width <= 1f)
                {
                    remaining--;
                    continue;
                }
                float unit = root.rect.width / Mathf.Max(1f, logicalWidth);
                Rect safe = viewportOverride.x > 0f ? new Rect(Vector2.zero, pixels) : Screen.safeArea;
                float inset = DialoguePresentationContract.TopInset(mobile, logicalWidth > logicalHeight);
                Vector2 point = new Vector2(safe.center.x, safe.yMax - (inset + offset) * density);
                Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                RectTransformUtility.ScreenPointToWorldPointInRectangle(root, point, camera, out Vector3 world);
                float availableHeight = Mathf.Max(1f, (safe.height / density - inset - offset - 12f
                    - (remaining - 1) * DialoguePresentationContract.StackGap) / Mathf.Max(1, remaining));
                float height = view.Apply(safe.width / density, unit, mobile, world, availableHeight);
                offset += height / unit + DialoguePresentationContract.StackGap;
                remaining--;
            }
        }
        private static bool CanPresent(DialoguePanelView view)
        {
            return view != null && view.Panel != null && view.Body != null
                && view.gameObject.activeInHierarchy && !string.IsNullOrEmpty(view.Body.text);
        }
    }
}
