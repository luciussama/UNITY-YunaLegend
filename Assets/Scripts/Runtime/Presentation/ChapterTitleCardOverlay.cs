using UnityEngine;
using UnityEngine.UI;

namespace YunaLegend.Presentation
{
    /// <summary>
    /// Shared full-screen storybook Chapter Title Card overlay ("Capítulo 1", "Capítulo 2", etc.).
    /// Deep nocturnal velvet backdrop with soft golden halo, delicate ornamental dividers, and clean
    /// centered ivory typography (>= 14px logical floor, zero forbidden advance hint text).
    /// </summary>
    public sealed class ChapterTitleCardOverlay
    {
        private readonly GameObject _root;
        private readonly CanvasGroup _canvasGroup;
        private readonly Text _titleText;
        private readonly Image _topRule;
        private readonly Image _bottomRule;
        private readonly RawImage _centerHalo;

        public ChapterTitleCardOverlay(Transform parentCanvas, Font font, string name = "ChapterTitleCardOverlay")
        {
            var rootGo = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            rootGo.transform.SetParent(parentCanvas, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bg = rootGo.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.04f, 0.09f, 1f);
            bg.raycastTarget = false;

            _canvasGroup = rootGo.GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            // Subtle warm lantern-like center halo behind the chapter title
            var haloGo = new GameObject("CenterHalo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            haloGo.transform.SetParent(rootGo.transform, false);
            var haloRt = haloGo.GetComponent<RectTransform>();
            haloRt.anchorMin = new Vector2(0.5f, 0.5f);
            haloRt.anchorMax = new Vector2(0.5f, 0.5f);
            haloRt.sizeDelta = new Vector2(560f, 280f);
            _centerHalo = haloGo.GetComponent<RawImage>();
            _centerHalo.texture = CreateSoftHaloTexture(128);
            _centerHalo.color = new Color(0.95f, 0.78f, 0.44f, 0.16f);
            _centerHalo.raycastTarget = false;

            // Top ornamental golden rule
            _topRule = CreateRule(rootGo.transform, "TopRule", new Vector2(0f, 54f), 220f);

            // Centered Chapter Title ("Capítulo 1" / "Capítulo 2")
            var textGo = new GameObject("ChapterTitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            textGo.transform.SetParent(rootGo.transform, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = new Vector2(0.5f, 0.5f);
            textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.sizeDelta = new Vector2(760f, 96f);
            textRt.anchoredPosition = Vector2.zero;

            _titleText = textGo.GetComponent<Text>();
            _titleText.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _titleText.fontSize = 56;
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.color = new Color(0.98f, 0.95f, 0.87f, 1f);
            _titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _titleText.verticalOverflow = VerticalWrapMode.Overflow;
            _titleText.raycastTarget = false;

            var shadow = textGo.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -3f);

            // Bottom ornamental golden rule
            _bottomRule = CreateRule(rootGo.transform, "BottomRule", new Vector2(0f, -54f), 220f);

            _root = rootGo;
            _root.SetActive(false);
        }

        public void Apply(string title, float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            bool visible = clamped > 0.005f;
            if (_root.activeSelf != visible)
            {
                _root.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            _root.transform.SetAsLastSibling();
            if (_titleText.text != title)
            {
                _titleText.text = title;
            }

            _canvasGroup.alpha = clamped;
            // Subtle rule expansion as card fades in
            float ruleScaleX = Mathf.Lerp(0.75f, 1f, clamped);
            _topRule.rectTransform.localScale = new Vector3(ruleScaleX, 1f, 1f);
            _bottomRule.rectTransform.localScale = new Vector3(ruleScaleX, 1f, 1f);
        }

        public void Hide()
        {
            Apply(string.Empty, 0f);
        }

        private static Image CreateRule(Transform parent, string name, Vector2 anchoredPos, float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 2f);
            rt.anchoredPosition = anchoredPos;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.92f, 0.79f, 0.48f, 0.78f);
            img.raycastTarget = false;
            return img;
        }

        private static Texture2D CreateSoftHaloTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, true);
            return tex;
        }
    }
}
