using UnityEngine;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.Brinquedao.Runtime
{
    internal sealed class PlaygroundNanda : MonoBehaviour
    {
        private SpriteRenderer fairy;
        private Vector3 previousYuna;
        private float facing = 1f;
        private float clock;
        private bool initialized;

        public void Build()
        {
            fairy = gameObject.AddComponent<SpriteRenderer>();
            fairy.sortingOrder = 11;
            transform.localScale = Vector3.one * 0.75f;
        }

        public void Present(Vector3 yuna, float dt, bool snap = false)
        {
            float movement = yuna.x - previousYuna.x;
            if (initialized && !snap && Mathf.Abs(movement) > 0.035f)
                facing = Mathf.Sign(movement);
            previousYuna = yuna;
            clock += dt;
            Vector3 target = yuna + new Vector3(-0.96f * facing, 1.16f + Mathf.Sin(clock * 6f) * 0.11f, -0.36f);
            if (!initialized || snap || (transform.position - target).sqrMagnitude > 36f)
                transform.position = target;
            else
                transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-19f * dt));
            initialized = true;
            fairy.sprite = PicnicAtlasCatalog.GetBlueNandaFrame(Mathf.FloorToInt(clock * 20f));
            fairy.flipX = facing < 0f;
        }
    }
}
