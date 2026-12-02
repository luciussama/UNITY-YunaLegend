using UnityEngine;
using UnityEngine.UI;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    internal sealed class DreamWorldOpeningView
    {
        private const string ArtPath = "DreamWorldOpening/";
        private static readonly string[] Poses =
        {
            "Lost", "Discover", "Shake", "Shake", "Plead", "Discover", "Leave"
        };
        private static readonly float[] Positions = { 0.57f, 0.53f, 0.48f, 0.48f, 0.50f, 0.52f, 0.55f };
        private static readonly float[] Heights = { 0.42f, 0.43f, 0.30f, 0.30f, 0.35f, 0.43f, 0.42f };

        private readonly RectTransform root;
        private readonly RectTransform forestRect;
        private readonly RawImage nanda;
        private readonly RawImage yuna;
        private readonly Texture2D[] poses;

        public RectTransform IllustrationRect => forestRect;

        public DreamWorldOpeningView(Transform canvas)
        {
            RawImage matte = CreateImage("OpeningMatte", canvas);
            root = matte.rectTransform;
            root.SetAsFirstSibling();
            Stretch(root);
            matte.color = Color.black;

            RawImage forest = CreateImage("OpeningForest", root);
            forestRect = forest.rectTransform;
            forest.texture = Resources.Load<Texture2D>(ArtPath + "Forest");
            var fit = forest.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            nanda = CreateImage("SleepingNanda", forest.transform);
            nanda.texture = Resources.Load<Texture2D>(ArtPath + "NandaBlue");
            yuna = CreateImage("OpeningYuna", forest.transform);
            poses = new Texture2D[Poses.Length];
            for (int i = 0; i < poses.Length; i++)
            {
                poses[i] = Resources.Load<Texture2D>(ArtPath + Poses[i]);
            }

            root.gameObject.SetActive(false);
        }

        public void Update(DreamWorldSimulation sim)
        {
            int beat = sim.Opening.BeatIndex;
            bool show = sim.Phase == DreamWorldPhase.Opening && beat < poses.Length && poses[beat] != null;
            root.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            float elapsed = sim.Opening.BeatElapsed;
            float x = Positions[beat];
            float y = 0.20f;
            if (beat == 2)
            {
                x += Mathf.Sin(elapsed * 8f) * 0.004f;
            }
            if (beat == Poses.Length - 1)
            {
                x += Mathf.Clamp01(elapsed / sim.Opening.Current.Duration) * 0.16f;
                y += Mathf.Abs(Mathf.Sin(elapsed * 8f)) * 0.008f;
            }

            yuna.texture = poses[beat];
            bool faceNanda = beat == 2 || beat == 3 || beat == 4;
            yuna.uvRect = faceNanda ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
            Place(yuna, x, y, Heights[beat]);
            Place(nanda, 0.365f, 0.20f, 0.245f + Mathf.Sin(elapsed * 1.6f) * 0.002f);
        }

        private static RawImage CreateImage(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RawImage image, float x, float bottom, float height)
        {
            if (image.texture == null)
            {
                return;
            }

            float width = height * image.texture.width / image.texture.height * (9f / 16f);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(x - width * 0.5f, bottom);
            rect.anchorMax = new Vector2(x + width * 0.5f, bottom + height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
