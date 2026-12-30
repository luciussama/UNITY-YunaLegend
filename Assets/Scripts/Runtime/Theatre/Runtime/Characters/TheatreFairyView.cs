using UnityEngine;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Uses the recurring City/FlowerHouse painted flight atlas in the theatre's XY plane.</summary>
    public sealed class TheatreFairyView : MonoBehaviour
    {
        private Sprite[] frames;
        private SpriteRenderer visual;
        [SerializeField] private Transform player;
        [SerializeField] private TheatreActOneController actOne;
        private float clock;
        private bool interrupted;
        private Vector3 descentStart;
        private float descentAge;

        public Transform Player => player;

        public void Bind(Transform yuna, TheatreActOneController controller = null)
        {
            player = yuna;
            actOne = controller;
            visual = GetComponent<SpriteRenderer>();
            LoadFrames();
        }

        private void Awake()
        {
            if (visual == null)
            {
                visual = GetComponent<SpriteRenderer>();
            }
            if (player == null)
            {
                var controller = FindFirstObjectByType<TheatrePlayerController>();
                if (controller != null)
                {
                    player = controller.transform;
                }
            }
            if (frames == null)
            {
                LoadFrames();
            }
        }

        private void LoadFrames()
        {
            Texture2D atlas = Resources.Load<Texture2D>("CityInteriors/nanda_flight_atlas");
            if (atlas == null)
            {
                throw new System.InvalidOperationException("Recurring Nanda flight atlas missing");
            }
            frames = new Sprite[8];
            int w = atlas.width / 4;
            int h = atlas.height / 2;
            for (int i = 0; i < 8; i++)
            {
                frames[i] = Sprite.Create(atlas, new Rect((i % 4) * w, (1 - i / 4) * h, w, h), new Vector2(.5f, .5f), 260f);
            }
            visual.sprite = frames[0];
            visual.color = Color.white;
            visual.sortingOrder = 95;
            transform.localScale = Vector3.one * 0.42f; // v4.3: fada a ~60% da altura da Yuna (antes 0,85 = maior que as atrizes)
        }

        public void SetInterruption(bool value)
        {
            if (value && !interrupted)
            {
                descentStart = transform.position;
                descentAge = 0f;
            }
            interrupted = value;
        }

        private void LateUpdate()
        {
            if (player == null || frames == null)
            {
                return;
            }
            clock += Time.deltaTime;
            visual.sprite = frames[(int)(clock * 12f) % frames.Length];
            Vector3 target = player.position + new Vector3(-0.7f, interrupted ? 0.1f : 1.05f, 0f);
            if (interrupted)
            {
                descentAge += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(descentAge / 0.85f));
                transform.position = Vector3.Lerp(descentStart, target, t) + Vector3.right * Mathf.Sin(t * Mathf.PI) * 0.65f;
                transform.localRotation = Quaternion.Euler(0f, 0f, -12f * t + Mathf.Sin(clock * 9f) * 3f * t);
            }
            else
            {
                bool keepingPace = actOne != null && actOne.State == YunaLegend.Theatre.Core.TheatreActOneState.Sliding;
                transform.position = keepingPace ? target
                    : Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
                transform.localRotation = Quaternion.identity;
            }
        }
    }
}
