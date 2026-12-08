using UnityEngine;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Picnic.Runtime;

namespace YunaLegend.Brinquedao.Runtime
{
    internal sealed class PlaygroundNanda : MonoBehaviour
    {
        private SpriteRenderer fairy;
        private SpriteRenderer glow;
        private Texture2D glowTexture;
        private Sprite glowSprite;
        private Vector3 previousYuna;
        private float facing = 1f;
        private float clock;
        private float wingClock;
        private bool initialized;

        public void Build()
        {
            fairy = gameObject.AddComponent<SpriteRenderer>();
            fairy.sortingOrder = 12;
            transform.localScale = Vector3.one * 0.75f;

            var aura = new GameObject("Brilho azul da Nanda", typeof(SpriteRenderer));
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 0.05f, 0.04f);
            aura.transform.localScale = Vector3.one * 2.55f;
            glow = aura.GetComponent<SpriteRenderer>();
            glow.sortingOrder = 11;
            glowTexture = PlaygroundProceduralAssets.CreateRadialDiscTexture(2.2f);
            glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, glowTexture.width, glowTexture.height), new Vector2(0.5f, 0.5f), 64f);
            glow.sprite = glowSprite;
            glow.color = new Color(0.52f, 0.84f, 1f, 0.30f);
        }

        public void Present(Vector3 yuna, float dt, bool snap = false)
        {
            float movement = yuna.x - previousYuna.x;
            if (initialized && !snap && Mathf.Abs(movement) > 0.035f)
                facing = Mathf.Sign(movement);
            previousYuna = yuna;
            clock += dt;
            wingClock += dt * 20f;
            Vector3 target = yuna + new Vector3(-0.96f * facing, 1.16f + Mathf.Sin(clock * 6f) * 0.11f, -0.36f);
            if (!initialized || snap || (transform.position - target).sqrMagnitude > 36f)
                transform.position = target;
            else
                transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-19f * dt));
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.75f;
            initialized = true;
            fairy.sprite = PicnicAtlasCatalog.GetBlueNandaFrame(Mathf.FloorToInt(wingClock));
            fairy.flipX = facing < 0f;
            if (glow != null) glow.color = new Color(0.52f, 0.84f, 1f, 0.30f);
        }

        public void PresentNap(Vector3 restOrigin, PlaygroundNapFrame nap, float dt)
        {
            clock += dt;
            wingClock += dt * nap.NandaWingRate;
            Vector3 target = restOrigin + new Vector3(nap.NandaOffsetX, nap.NandaOffsetY, -0.22f);
            float blend = 1f - Mathf.Exp(-7.5f * Mathf.Max(dt, 1f / 60f));
            transform.position = initialized ? Vector3.Lerp(transform.position, target, blend) : target;
            transform.localRotation = Quaternion.Euler(0f, 0f, nap.NandaTiltDeg);
            transform.localScale = Vector3.one * (nap.NandaScale * 0.92f);
            initialized = true;
            fairy.sprite = PicnicAtlasCatalog.GetBlueNandaFrame(Mathf.FloorToInt(wingClock));
            fairy.flipX = nap.Phase >= PlaygroundNapPhase.Settling;
            if (glow != null)
                glow.color = new Color(0.52f, 0.84f, 1f, nap.NandaGlowAlpha);
        }

        private void OnDestroy()
        {
            if (glowSprite != null) Destroy(glowSprite);
            if (glowTexture != null) Destroy(glowTexture);
        }
    }
}
