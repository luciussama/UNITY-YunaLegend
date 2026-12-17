using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Enchanting visual marker over each painted flower cluster in "A Casa de Flores":
    /// - Warm tinted floral glow so blossoms stand out lovingly from the wooden floor
    /// - Twinkling 4-point storybook sparkle stars dancing above the petals
    /// - Luminous lunar-cyan ring on Rare Lunar Orchids
    /// - Heightened joyful shimmer when Yuna stops to admire the flower
    /// </summary>
    public sealed class FlowerPOI : MonoBehaviour
    {
        public string Id { get; private set; }
        public FlowerRarity Rarity { get; private set; }
        public float StandRadius { get; private set; }
        public float DistractionRadius { get; private set; }

        private SpriteRenderer _bloomAuraRenderer;
        private SpriteRenderer _rareRingRenderer;
        private Transform[] _sparkleTransforms;
        private SpriteRenderer[] _sparkleRenderers;
        private Vector3[] _sparkleBaseOffsets;
        private float[] _sparklePhases;
        private Color _floralTint;

        public void Initialize(FlowerPoiSpec spec, int index, FlowerHouseSpriteLibrary sprites)
        {
            Id = spec.Id;
            Rarity = spec.Rarity;
            StandRadius = spec.StandRadius;
            DistractionRadius = spec.DistractionRadius;

            transform.position = new Vector3(spec.X, 0f, spec.Z);
            _floralTint = ResolveFloralTint(spec.Rarity, index);

            // 1. Soft colorful floral glow on the blossom cluster (always gently breathing!)
            var auraGo = new GameObject("FloralEnchantAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            auraGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float baseAuraSize = spec.Rarity == FlowerRarity.Rare ? 2.1f : 1.55f;
            auraGo.transform.localScale = new Vector3(baseAuraSize, baseAuraSize, 1f);
            _bloomAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
            _bloomAuraRenderer.sprite = sprites.SoftCircle;
            _bloomAuraRenderer.color = new Color(_floralTint.r, _floralTint.g, _floralTint.b, 0.26f);
            _bloomAuraRenderer.sortingOrder = -68;

            // 2. Luminous ring on Rare Lunar Orchids
            if (spec.Rarity == FlowerRarity.Rare)
            {
                var ringGo = new GameObject("RareLunarRing");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ringGo.transform.localScale = new Vector3(spec.DistractionRadius * 0.90f, spec.DistractionRadius * 0.90f, 1f);
                _rareRingRenderer = ringGo.AddComponent<SpriteRenderer>();
                _rareRingRenderer.sprite = sprites.SoftRing;
                _rareRingRenderer.color = new Color(0.56f, 0.95f, 1.0f, 0.34f);
                _rareRingRenderer.sortingOrder = -62;
            }

            // 3. Twinkling 4-point storybook sparkle stars hovering above the petals
            int starCount = spec.Rarity == FlowerRarity.Rare ? 4 : 3;
            _sparkleTransforms = new Transform[starCount];
            _sparkleRenderers = new SpriteRenderer[starCount];
            _sparkleBaseOffsets = new Vector3[starCount];
            _sparklePhases = new float[starCount];

            int starOrder = FlowerHouseSpriteLibrary.SortingOrderForZ(spec.Z, layerOffset: 30);
            for (int i = 0; i < starCount; i++)
            {
                float angle = (i / (float)starCount) * Mathf.PI * 2f + index * 0.9f;
                float radius = spec.Rarity == FlowerRarity.Rare ? 0.65f : 0.48f;
                Vector3 offset = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0.35f + (i % 2) * 0.28f,
                    Mathf.Sin(angle) * radius * 0.7f);

                var starGo = new GameObject($"Sparkle_{i}");
                starGo.transform.SetParent(transform, false);
                starGo.transform.localPosition = offset;
                starGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;

                var sr = starGo.AddComponent<SpriteRenderer>();
                sr.sprite = sprites.SparkleStar;
                sr.color = _floralTint;
                sr.sortingOrder = starOrder;

                _sparkleTransforms[i] = starGo.transform;
                _sparkleRenderers[i] = sr;
                _sparkleBaseOffsets[i] = offset;
                _sparklePhases[i] = index * 1.37f + i * 2.09f;
            }
        }

        public void Sync(bool isBeingAdmired, float elapsedSeconds)
        {
            if (_bloomAuraRenderer != null)
            {
                float pulse = Mathf.Sin(elapsedSeconds * (isBeingAdmired ? 5.0f : 2.3f) + transform.position.x);
                float targetAlpha = isBeingAdmired
                    ? 0.44f + pulse * 0.12f
                    : (Rarity == FlowerRarity.Rare ? 0.30f : 0.21f) + pulse * 0.06f;
                Color c = _bloomAuraRenderer.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, 0.16f);
                _bloomAuraRenderer.color = c;

                float baseSize = Rarity == FlowerRarity.Rare ? 2.15f : 1.55f;
                float size = baseSize * (isBeingAdmired ? 1.18f + pulse * 0.08f : 1.0f + pulse * 0.05f);
                _bloomAuraRenderer.transform.localScale = new Vector3(size, size, 1f);
            }

            if (_rareRingRenderer != null)
            {
                float s = DistractionRadius * (0.84f + Mathf.Sin(elapsedSeconds * 2.4f + transform.position.x) * 0.08f);
                _rareRingRenderer.transform.localScale = new Vector3(s, s, 1f);
                _rareRingRenderer.color = new Color(0.56f, 0.95f, 1.0f, 0.24f + Mathf.Sin(elapsedSeconds * 2.9f) * 0.10f);
            }

            if (_sparkleTransforms != null)
            {
                float rate = isBeingAdmired ? 4.6f : 2.5f;
                for (int i = 0; i < _sparkleTransforms.Length; i++)
                {
                    float phase = _sparklePhases[i];
                    float twinkle = 0.5f + 0.5f * Mathf.Sin(elapsedSeconds * rate + phase);
                    float rise = Mathf.Sin(elapsedSeconds * (rate * 0.6f) + phase) * 0.18f;
                    _sparkleTransforms[i].localPosition = _sparkleBaseOffsets[i] + new Vector3(0f, rise, 0f);

                    float baseScale = Rarity == FlowerRarity.Rare ? 0.34f : 0.25f;
                    if (isBeingAdmired) baseScale *= 1.32f;
                    float s = baseScale * (0.45f + twinkle * 0.75f);
                    _sparkleTransforms[i].localScale = new Vector3(s, s, 1f);

                    Color col = Color.Lerp(_floralTint, Color.white, 0.45f);
                    col.a = (isBeingAdmired ? 0.45f : 0.22f) + twinkle * 0.65f;
                    _sparkleRenderers[i].color = col;
                }
            }
        }

        private static Color ResolveFloralTint(FlowerRarity rarity, int index)
        {
            if (rarity == FlowerRarity.Rare)
            {
                return new Color(0.56f, 0.96f, 1.0f, 1f); // Luminous Lunar Cyan
            }

            return (index % 4) switch
            {
                0 => new Color(0.76f, 0.66f, 1.0f, 1f), // Hydrangea Lilac
                1 => new Color(1.0f, 0.78f, 0.36f, 1f), // Marigold Gold
                2 => new Color(1.0f, 0.72f, 0.86f, 1f), // Blossom Rose
                _ => new Color(0.74f, 0.98f, 0.76f, 1f) // Fresh Botanical Mint
            };
        }
    }
}
