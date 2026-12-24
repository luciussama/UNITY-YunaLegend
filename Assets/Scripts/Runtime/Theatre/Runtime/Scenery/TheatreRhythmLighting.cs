using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Analytic darkness mask: fixed warm pools and the fairy's following blue halo.</summary>
    public sealed class TheatreRhythmLighting : MonoBehaviour
    {
        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private Transform player;
        [SerializeField] private Transform fairyVisual;
        [SerializeField] private SpriteRenderer darkness;
        [SerializeField] private SpriteRenderer[] platformRings;
        private Material mask;
        private readonly Vector4[] pools = new Vector4[16];
        private Vector3[] ringScales;

        public void Bind(TheatreActOneController act, Transform yuna, Transform fairy, SpriteRenderer overlay, SpriteRenderer[] rings)
        {
            actOne = act;
            player = yuna;
            fairyVisual = fairy;
            darkness = overlay;
            platformRings = rings;
        }

        private void Start()
        {
            mask = darkness.material;
            ringScales = new Vector3[platformRings.Length];
            for (int i = 0; i < ringScales.Length; i++)
            {
                ringScales[i] = platformRings[i].transform.localScale;
            }
        }

        private void LateUpdate()
        {
            bool interrupted = actOne.State == TheatreActOneState.Disturbance;
            darkness.enabled = !interrupted;
            var fairy = fairyVisual.GetComponent<TheatreFairyView>();
            if (fairy != null)
            {
                fairy.SetInterruption(interrupted);
            }
            mask.SetVector("_Fairy", new Vector4(fairyVisual.position.x, fairyVisual.position.y, 2.2f, 0f));
            int next = TheatreRhythmRoute.NextIndex(player.position.x);
            for (int i = 0; i < platformRings.Length; i++)
            {
                float pulse = (float)TheatreRhythmRules.Pulse(actOne.Clock, actOne.MusicTimeSeconds, i == next);
                pools[i] = new Vector4(TheatreRhythmRoute.X(i), TheatreRhythmRoute.Top(i) + 0.45f, 1.0f + pulse * 0.3f, 1.5f);
                platformRings[i].color = new Color(1f, 0.85f, 0.52f, 0.22f + pulse * 0.36f);
                float scale = i == next ? (float)TheatreRhythmRules.RingScale(actOne.Clock, actOne.MusicTimeSeconds) : 1f;
                platformRings[i].transform.localScale = ringScales[i] * scale;
            }
            int n = platformRings.Length;
            pools[n++] = new Vector4(-5.6f, 2.4f, 3.4f, 3.3f);
            pools[n++] = new Vector4(-2.1f, 0.9f, 1.2f, 1.8f);
            pools[n++] = new Vector4(0.7f, 0.9f, 1.2f, 1.8f);
            pools[n++] = new Vector4(10.5f, 0.9f, 1.4f, 2f);
            mask.SetInt("_PoolCount", n);
            mask.SetVectorArray("_Pools", pools);
        }

        private void OnDestroy()
        {
            if (mask != null)
            {
                Destroy(mask);
            }
        }
    }
}
