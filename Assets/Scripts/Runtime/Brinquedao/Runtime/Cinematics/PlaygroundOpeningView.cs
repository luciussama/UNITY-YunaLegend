using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Dialogue.Core;
using YunaLegend.Picnic.Runtime;
using YunaLegend.Presentation;

namespace YunaLegend.Brinquedao.Runtime
{
    [DefaultExecutionOrder(30001)]
    internal sealed class PlaygroundOpeningView : MonoBehaviour
    {
        private RectTransform safe;
        private RectTransform card;
        private Text nameLabel;
        private Text speech;
        private RawImage landscape;
        private Image yuna;
        private Image nanda;
        private Texture2D picnic;
        private Texture2D relief;
        private Texture2D arrivalBackground;
        private Sprite seated;
        private Sprite standing;
        private PlaygroundArrivalRigView arrivalRig;
        private RawImage walkingYuna;
        private int previousBeat = -1;

        public bool HasArrivalArtwork => arrivalBackground != null;
        public float ArrivalTravelDistance => arrivalRig != null ? arrivalRig.TravelDistance : 0f;

        public void Build()
        {
            var root = new GameObject("Abertura ilustrada", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            landscape = Child<RawImage>(root.transform, "Piquenique");
            Stretch(landscape.rectTransform);
            landscape.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            picnic = Resources.Load<Texture2D>("Picnic/picnic-without-yuna-v1");
            relief = Resources.Load<Texture2D>("DreamWorldNightmare/PicnicWakeRelief");
            arrivalBackground = Resources.Load<Texture2D>("BrinquedaoOpening/arrival-background-v1");
            safe = Child<RectTransform>(root.transform, "Área segura");
            yuna = Child<Image>(safe, "Yuna");
            nanda = Child<Image>(safe, "Nanda Azul");
            yuna.preserveAspect = nanda.preserveAspect = true;
            seated = PicnicAtlasCatalog.Slice("cinematic-acting-v1", PicnicAtlasCatalog.CinematicActingFrames[3]);
            standing = PicnicAtlasCatalog.Slice("cinematic-acting-v1", PicnicAtlasCatalog.CinematicActingFrames[0]);
            arrivalRig = gameObject.AddComponent<PlaygroundArrivalRigView>();
            walkingYuna = arrivalRig.Build(safe);
            Image paper = Child<Image>(safe, "DialogueBox");
            paper.color = HudTheme.Paper;
            card = paper.rectTransform;
            nameLabel = Label(card, "Speaker", FontStyle.Bold);
            speech = Label(card, "Body", FontStyle.Normal);
            HudTheme.EnsureCornerTapCue(card, 12f, 7f, 7f, HudTheme.Ink);
        }

        public void Present(PlaygroundOpening opening)
        {
            Rect screen = Screen.safeArea;
            var dimensions = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            safe.anchorMin = screen.min / dimensions;
            safe.anchorMax = screen.max / dimensions;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            int index = opening.Index;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(opening.Elapsed / opening.Current.Duration));
            bool baked = relief != null && opening.FromNightmare && index == 3 && opening.Elapsed < 1.1f;
            bool garden = index < 5;
            Texture2D frame = baked ? relief : garden ? picnic : arrivalBackground;
            landscape.enabled = (garden || HasArrivalArtwork) && frame != null;
            if (landscape.texture != frame && frame != null)
            {
                landscape.texture = frame;
                landscape.GetComponent<AspectRatioFitter>().aspectRatio = frame.width / (float)frame.height;
            }
            landscape.uvRect = garden
                ? new Rect(t * 0.018f, t * 0.012f, 1f - t * 0.035f, 1f - t * 0.035f)
                : new Rect(0f, 0f, 1f, 1f);
            yuna.enabled = !baked && garden;
            arrivalRig.Present(opening.ArrivalElapsed, false);
            nanda.enabled = !baked;
            if (garden)
            {
                yuna.sprite = index < 3 ? seated : standing;
                PlaceActor(yuna.rectTransform, new Vector2(0.44f, 0.42f), 0.34f);
                float fairyX = index == 3 ? Mathf.Lerp(opening.FromNightmare ? 0.62f : 0.30f, 0.72f, t) :
                    index >= 4 ? 0.72f : 0.32f;
                float fairyY = 0.58f + (index == 3 ? Mathf.Sin(t * Mathf.PI) * 0.12f : 0f);
                nanda.rectTransform.localRotation = Quaternion.Euler(0f, 0f, index == 3 ? 360f * t : 0f);
                nanda.sprite = PicnicAtlasCatalog.GetBlueNandaFrame(Mathf.FloorToInt(opening.Elapsed * 12f));
                PlaceActor(nanda.rectTransform, new Vector2(fairyX, fairyY), 0.16f);
            }
            else if (!baked)
            {
                float frameTime = opening.ArrivalElapsed;
                int frameIndex = Mathf.FloorToInt(frameTime * 12f);
                float progress = Mathf.Clamp01(frameTime / 3.5f);
                float yunaX = Mathf.Lerp(0.26f, 0.64f, progress);
                PlaceActor(walkingYuna.rectTransform, new Vector2(yunaX, 0.36f), 0.38f);
                arrivalRig.Present(opening.ArrivalElapsed, true, progress < 0.995f);
                nanda.rectTransform.localRotation = Quaternion.identity;
                nanda.sprite = PicnicAtlasCatalog.GetBlueNandaFrame(frameIndex);
                PlaceActor(nanda.rectTransform, new Vector2(yunaX - 0.12f,
                    0.53f + Mathf.Sin(frameTime * 5f) * 0.024f), 0.12f);
            }

            if (index != previousBeat)
            {
                previousBeat = index;
                string speaker = DialogueVoicePolicy.GetDisplayName(opening.Current.Voice);
                nameLabel.text = speaker;
                nameLabel.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
                speech.text = opening.Current.Text;
            }
            card.anchorMin = new Vector2(0.5f, 0f);
            card.anchorMax = card.anchorMin;
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 18f);
            float width = Mathf.Max(120f, Mathf.Min(screen.width - 30f, 610f));
            nameLabel.fontSize = speech.fontSize = screen.width >= 1000 ? 22 : 16;
            Measure(nameLabel, width, 10f);
            float top = nameLabel.gameObject.activeSelf ? nameLabel.preferredHeight + 13f : 10f;
            Measure(speech, width, top);
            card.sizeDelta = new Vector2(width, top + speech.preferredHeight + 14f);

        }

        private static void Measure(Text label, float width, float top)
        {
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -top);
            rect.sizeDelta = new Vector2(width - 37f, 1f);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, label.preferredHeight);
        }

        private void PlaceActor(RectTransform actor, Vector2 anchor, float fraction)
        {
            actor.anchorMin = actor.anchorMax = anchor;
            actor.anchoredPosition = Vector2.zero;
            float size = Mathf.Min(safe.rect.width, safe.rect.height) * fraction;
            actor.sizeDelta = new Vector2(size, size);
        }

        private static Text Label(Transform parent, string title, FontStyle style)
        {
            var label = Child<Text>(parent, title);
            label.font = HudTheme.DefaultFont;
            label.fontStyle = style;
            label.color = HudTheme.Ink;
            label.alignment = TextAnchor.UpperLeft;
            label.raycastTarget = false;
            return label;
        }

        private static T Child<T>(Transform parent, string title) where T : Component
        {
            var child = new GameObject(title, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return typeof(T) == typeof(RectTransform) ? child.GetComponent<T>() : child.AddComponent<T>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
