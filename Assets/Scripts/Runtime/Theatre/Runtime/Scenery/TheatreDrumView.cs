using UnityEngine;
using YunaLegend.Qa.Runtime;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreDrumView : MonoBehaviour
    {
        private const float SquashSeconds = 0.28f;
        [SerializeField] private int index;
        private Vector3 restScale;
        private float age = -1f;

        public int SupportIndex => index;

        public void Bind(int supportIndex)
        {
            index = supportIndex;
            restScale = transform.localScale;
        }

        private void Awake()
        {
            restScale = transform.localScale;
        }

        public void Bonk()
        {
            age = 0f;
            WebQaRuntime.LogEvent("theatre_act1_drum_bonk", "index=" + index);
        }

        private void Update()
        {
            if (age < 0f)
            {
                return;
            }
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / SquashSeconds);
            float wave = Mathf.Sin(Mathf.PI * t) * (1f - t);
            transform.localScale = Vector3.Scale(restScale,
                new Vector3(1f + 0.10f * wave, 1f - 0.18f * wave, 1f));
            if (t >= 1f)
            {
                transform.localScale = restScale;
                age = -1f;
            }
        }
    }
}
