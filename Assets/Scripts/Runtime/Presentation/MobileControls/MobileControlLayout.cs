using UnityEngine;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    /// <summary>Places controls inside equal left/right lower safe-area regions, in logical pixels.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class MobileControlLayout : MonoBehaviour
    {
        private RectTransform control;
        private bool rightSide;
        private int slot;
        private int count;
        private bool mobileOnly;

        public static MobileControlLayout Attach(RectTransform rect, bool rightSide, int index = 0, int count = 1, bool square = true, bool onlyMobile = false)
        {
            var layout = rect.GetComponent<MobileControlLayout>() ?? rect.gameObject.AddComponent<MobileControlLayout>();
            layout.mobileOnly = onlyMobile;
            layout.control = rect;
            layout.rightSide = rightSide;
            layout.slot = index;
            layout.count = Mathf.Max(1, count);
            layout.Apply();
            return layout;
        }

        public void OnlyOnMobile()
        {
            mobileOnly = true;
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            if (control == null || (mobileOnly && !Application.isMobilePlatform && Input.touchSupported == false))
            {
                return;
            }
            var canvas = GetComponentInParent<Canvas>();
            var parent = control.parent as RectTransform;
            if (canvas == null || parent == null || Screen.width < 1 || Screen.height < 1)
            {
                return;
            }
            float scale = Mathf.Max(0.001f, canvas.rootCanvas.scaleFactor);
            float density = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 390f);
            float unit = density / scale;
            Rect safe = Screen.safeArea;
            float halfWidth = safe.width / density * 0.5f;
            float logicalHeight = safe.height / density;
            float diameter = Mathf.Min(halfWidth - 24f, logicalHeight * (count > 1 ? 0.27f : 0.44f), count > 1 ? 116f : 188f);
            float bottom = 16f;
            float x = rightSide ? safe.xMax / scale - (12f + diameter * 0.5f) * unit
                : safe.xMin / scale + (12f + diameter * 0.5f) * unit;
            float y = safe.yMin / scale + (bottom + diameter * 0.5f + slot * (diameter + 12f)) * unit;
            Vector2 screenPoint = new Vector2(x * scale, y * scale);
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, camera, out Vector2 local);
            control.anchorMin = control.anchorMax = parent.pivot;
            control.pivot = new Vector2(0.5f, 0.5f);
            control.anchoredPosition = local;
            control.sizeDelta = Vector2.one * diameter * unit;
            var texts = control.GetComponentsInChildren<Text>();
            foreach (Text text in texts)
            {
                text.fontSize = Mathf.RoundToInt(Mathf.Max(14f, text.name == "Glyph" ? 36f : 16f) * unit);
                text.resizeTextForBestFit = false;
                text.raycastTarget = false;
                if (texts.Length == 1)
                {
                    text.rectTransform.anchorMin = Vector2.zero;
                    text.rectTransform.anchorMax = Vector2.one;
                    text.rectTransform.offsetMin = Vector2.one * 16f * unit;
                    text.rectTransform.offsetMax = -Vector2.one * 16f * unit;
                    text.alignment = TextAnchor.MiddleCenter;
                    text.color = HudTheme.Ink;
                }
            }
        }
    }
}
