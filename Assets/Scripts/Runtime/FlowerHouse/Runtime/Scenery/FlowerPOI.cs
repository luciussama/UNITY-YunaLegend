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
    /// - Bloom stages (refinamento 2026-12-20): 0 = sleeping bud (smaller,
    ///   desaturated), 1 = open (full color), 2 = luminous (slightly larger
    ///   with a soft warm glow), eased over 0.6 s between stages
    /// </summary>
    public sealed class FlowerPOI : MonoBehaviour
    {
        // Tempo da transição visual entre estágios de florescimento.
        private const float BloomTransitionSeconds = 0.6f;

        public string Id { get; private set; }
        public FlowerRarity Rarity { get; private set; }
        public float StandRadius { get; private set; }
        public float DistractionRadius { get; private set; }

        private SpriteRenderer _bloomAuraRenderer;
        private SpriteRenderer _bloomGlowRenderer;
        private SpriteRenderer _rareRingRenderer;
        private float _displayedBloomStage;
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

            // 1b. Warm luminous halo reserved for bloom stage 2 (invisible until then)
            var glowGo = new GameObject("BloomLuminousGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            glowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float glowSize = baseAuraSize * 1.45f;
            glowGo.transform.localScale = new Vector3(glowSize, glowSize, 1f);
            _bloomGlowRenderer = glowGo.AddComponent<SpriteRenderer>();
            _bloomGlowRenderer.sprite = sprites.SoftCircle;
            _bloomGlowRenderer.color = new Color(1.0f, 0.95f, 0.80f, 0f);
            _bloomGlowRenderer.sortingOrder = -66;
            glowGo.SetActive(false);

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

        public void Sync(bool isBeingAdmired, float elapsedSeconds, int bloomStage, float dt)
        {
            // O estágio exibido persegue o estágio da simulação em 0,6 s,
            // para a flor "acordar" com uma transição suave, sem salto.
            _displayedBloomStage = Mathf.MoveTowards(
                _displayedBloomStage,
                Mathf.Clamp(bloomStage, 0, 2),
                dt / BloomTransitionSeconds);
            float stage = _displayedBloomStage;

            float stageScale = StageLerp(stage, 0.85f, 1.0f, 1.08f);
            float stageAuraAlpha = StageLerp(stage, 0.70f, 1.0f, 1.25f);
            float stageSparkleAlpha = StageLerp(stage, 0.45f, 1.0f, 1.20f);
            float stageSparkleScale = StageLerp(stage, 0.80f, 1.0f, 1.15f);
            Color stageTint = ResolveStageTint(stage);

            if (_bloomAuraRenderer != null)
            {
                float pulse = Mathf.Sin(elapsedSeconds * (isBeingAdmired ? 5.0f : 2.3f) + transform.position.x);
                float targetAlpha = isBeingAdmired
                    ? 0.44f + pulse * 0.12f
                    : (Rarity == FlowerRarity.Rare ? 0.30f : 0.21f) + pulse * 0.06f;
                targetAlpha *= stageAuraAlpha;
                Color c = stageTint;
                c.a = Mathf.Lerp(_bloomAuraRenderer.color.a, targetAlpha, 0.16f);
                _bloomAuraRenderer.color = c;

                float baseSize = Rarity == FlowerRarity.Rare ? 2.15f : 1.55f;
                float size = baseSize * stageScale * (isBeingAdmired ? 1.18f + pulse * 0.08f : 1.0f + pulse * 0.05f);
                _bloomAuraRenderer.transform.localScale = new Vector3(size, size, 1f);
            }

            if (_bloomGlowRenderer != null)
            {
                float glowBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, 2.0f, stage));
                bool glowVisible = glowBlend > 0.01f;
                if (_bloomGlowRenderer.gameObject.activeSelf != glowVisible)
                {
                    _bloomGlowRenderer.gameObject.SetActive(glowVisible);
                }

                if (glowVisible)
                {
                    float glowPulse = 0.5f + 0.5f * Mathf.Sin(elapsedSeconds * 1.9f + transform.position.x * 1.7f);
                    Color gc = _bloomGlowRenderer.color;
                    gc.a = glowBlend * (0.26f + glowPulse * 0.12f) * (isBeingAdmired ? 1.25f : 1f);
                    _bloomGlowRenderer.color = gc;
                }
            }

            if (_rareRingRenderer != null)
            {
                float s = DistractionRadius * (0.84f + Mathf.Sin(elapsedSeconds * 2.4f + transform.position.x) * 0.08f);
                _rareRingRenderer.transform.localScale = new Vector3(s, s, 1f);
                float ringAlpha = (0.24f + Mathf.Sin(elapsedSeconds * 2.9f) * 0.10f) * StageLerp(stage, 0.60f, 1.0f, 1.15f);
                _rareRingRenderer.color = new Color(0.56f, 0.95f, 1.0f, ringAlpha);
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
                    float s = baseScale * stageSparkleScale * (0.45f + twinkle * 0.75f);
                    _sparkleTransforms[i].localScale = new Vector3(s, s, 1f);

                    Color col = Color.Lerp(stageTint, Color.white, 0.45f);
                    col.a = ((isBeingAdmired ? 0.45f : 0.22f) + twinkle * 0.65f) * stageSparkleAlpha;
                    _sparkleRenderers[i].color = col;
                }
            }
        }

        // Interpolação por trechos entre os parâmetros dos estágios 0, 1 e 2.
        private static float StageLerp(float stage, float atStage0, float atStage1, float atStage2)
        {
            return stage <= 1f
                ? Mathf.Lerp(atStage0, atStage1, Mathf.Clamp01(stage))
                : Mathf.Lerp(atStage1, atStage2, Mathf.Clamp01(stage - 1f));
        }

        // Estágio 0 dessatura a cor da flor (botão dormindo); o estágio 2
        // clareia levemente em direção ao branco (flor luminosa).
        private Color ResolveStageTint(float stage)
        {
            float gray = (_floralTint.r + _floralTint.g + _floralTint.b) / 3f;
            Color desaturated = Color.Lerp(_floralTint, new Color(gray, gray, gray, 1f), 0.60f);
            Color tint = Color.Lerp(desaturated, _floralTint, Mathf.Clamp01(stage));
            return Color.Lerp(tint, Color.white, Mathf.Clamp01(stage - 1f) * 0.25f);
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
