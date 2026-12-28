using UnityEngine;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Only modulates light opacity from the existing music clock. No gameplay callbacks.</summary>
    public sealed class TheatreStageLightView : MonoBehaviour
    {
        [SerializeField] private int supportIndex;
        [SerializeField] private TheatreActOneController actOne;
        [SerializeField] private SpriteRenderer cone;
        [SerializeField] private SpriteRenderer lens;
        [SerializeField] private SpriteRenderer pool;
        private Color coneColor;
        private Color lensColor;
        private Color poolColor;

        public int SupportIndex => supportIndex;
        public SpriteRenderer Cone => cone;
        public SpriteRenderer Lens => lens;
        public SpriteRenderer Pool => pool;

        public void Bind(int index, TheatreActOneController act, SpriteRenderer beam, SpriteRenderer glow, SpriteRenderer landingPool)
        {
            supportIndex = index;
            actOne = act;
            cone = beam;
            lens = glow;
            pool = landingPool;
        }

        private void Awake()
        {
            coneColor = cone.color;
            lensColor = lens.color;
            poolColor = pool.color;
        }

        private void LateUpdate()
        {
            float pulse = actOne != null && actOne.MusicPlaying
                ? TheatreStageLightSpec.Pulse(actOne.CurrentPhaseInBeat) : 1f;
            Present(cone, coneColor, pulse);
            Present(lens, lensColor, pulse);
            Present(pool, poolColor, pulse);
        }

        private static void Present(SpriteRenderer renderer, Color color, float pulse)
        {
            color.a *= pulse;
            renderer.color = color;
        }
    }
}
