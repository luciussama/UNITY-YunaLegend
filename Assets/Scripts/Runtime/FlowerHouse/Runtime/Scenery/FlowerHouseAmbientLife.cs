using System.Collections.Generic;
using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Living atmospheric life for "A Casa de Flores":
    /// - Colorful fluttering butterflies drifting gracefully between flowers and reacting gently when Yuna passes.
    /// - Warm golden and pale-cyan fireflies / motes of light ("insetos de luz") dancing near lanterns and rare orchids.
    /// Lightweight zero-GC per-frame update for smooth 60 FPS WebGL.
    /// </summary>
    public sealed class FlowerHouseAmbientLife : MonoBehaviour
    {
        private sealed class ButterflyActor
        {
            public Transform Root;
            public Transform LeftWing;
            public Transform RightWing;
            public SpriteRenderer LeftRenderer;
            public SpriteRenderer RightRenderer;
            public Vector3 Position;
            public Vector3 Target;
            public float Speed;
            public float FlapRate;
            public float Phase;
            public float PauseTimer;
        }

        private sealed class FireflyActor
        {
            public Transform Root;
            public SpriteRenderer CoreRenderer;
            public SpriteRenderer HaloRenderer;
            public Vector3 Anchor;
            public float RadiusX;
            public float RadiusZ;
            public float FreqX;
            public float FreqZ;
            public float Phase;
            public Color BaseColor;
        }

        private readonly List<ButterflyActor> _butterflies = new List<ButterflyActor>();
        private readonly List<FireflyActor> _fireflies = new List<FireflyActor>();
        private IReadOnlyList<FlowerPoiSpec> _pois;
        private Sprite _wingSprite;

        public void Initialize(FlowerHouseLayout layout, FlowerHouseSpriteLibrary sprites)
        {
            _pois = layout.FlowerPois;
            _wingSprite = BuildButterflyWingSprite();

            Color[] butterflyPalettes =
            {
                new Color(0.52f, 0.86f, 1.00f, 0.96f), // Blue Morpho
                new Color(1.00f, 0.70f, 0.30f, 0.96f), // Warm Monarch Amber
                new Color(0.84f, 0.66f, 1.00f, 0.96f), // Soft Lavender
                new Color(1.00f, 0.74f, 0.84f, 0.96f), // Rose Petal
                new Color(0.64f, 0.96f, 0.88f, 0.96f), // Lunar Mint
                new Color(1.00f, 0.88f, 0.42f, 0.96f), // Sunbeam Gold
                new Color(0.68f, 0.80f, 1.00f, 0.96f), // Periwinkle
                new Color(1.00f, 0.64f, 0.52f, 0.96f), // Coral Peach
                new Color(0.74f, 0.94f, 1.00f, 0.96f), // Orchid Ice
                new Color(0.96f, 0.76f, 1.00f, 0.96f), // Lilac Bloom
                new Color(1.00f, 0.82f, 0.44f, 0.96f), // Honey Marigold
                new Color(0.62f, 0.92f, 0.98f, 0.96f)  // Sky Fairy
            };

            for (int i = 0; i < butterflyPalettes.Length; i++)
            {
                SpawnButterfly(i, butterflyPalettes[i], layout);
            }

            for (int i = 0; i < 16; i++)
            {
                SpawnFirefly(i, layout, sprites);
            }
        }

        public void Tick(FlowerHouseSimulation sim, float dt)
        {
            float t = sim.ElapsedSeconds;
            Vector3 girlPos = new Vector3(sim.GirlX, 0.8f, sim.GirlZ);

            for (int i = 0; i < _butterflies.Count; i++)
            {
                ButterflyActor b = _butterflies[i];

                // If Yuna skips very close, the butterfly gently flutters up to a new blossom!
                float distToGirlSq = (b.Position.x - girlPos.x) * (b.Position.x - girlPos.x)
                    + (b.Position.z - girlPos.z) * (b.Position.z - girlPos.z);
                if (distToGirlSq < 2.2f && b.PauseTimer > 0f)
                {
                    b.PauseTimer = 0f;
                    b.Target = PickNextBlossomTarget(i, t);
                }

                if (b.PauseTimer > 0f)
                {
                    b.PauseTimer -= dt;
                    float gentleFlap = Mathf.Sin(t * 3.5f + b.Phase) * 0.25f + 0.75f;
                    b.LeftWing.localScale = new Vector3(gentleFlap, 1f, 1f);
                    b.RightWing.localScale = new Vector3(-gentleFlap, 1f, 1f);
                    continue;
                }

                Vector3 toTarget = b.Target - b.Position;
                float dist = toTarget.magnitude;
                if (dist < 0.35f)
                {
                    b.PauseTimer = 1.4f + ((i * 37) % 10) * 0.2f;
                    b.Target = PickNextBlossomTarget(i + Mathf.FloorToInt(t), t);
                }
                else
                {
                    Vector3 dir = toTarget / dist;
                    float wobbleX = Mathf.Sin(t * 2.7f + b.Phase) * 0.45f;
                    float wobbleY = Mathf.Sin(t * 5.2f + b.Phase * 1.3f) * 0.28f;
                    b.Position += (dir * b.Speed + new Vector3(wobbleX, 0f, 0f)) * dt;
                    b.Position.y = Mathf.Clamp(1.05f + wobbleY, 0.65f, 1.95f);

                    b.Root.position = b.Position;
                    float tiltZ = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg * 0.22f;
                    b.Root.localRotation = FlowerHouseSpriteLibrary.CameraTilt * Quaternion.Euler(0f, 0f, tiltZ);

                    float flap = Mathf.Abs(Mathf.Sin(t * b.FlapRate + b.Phase));
                    float wingWidth = Mathf.Lerp(0.18f, 1.0f, flap);
                    b.LeftWing.localScale = new Vector3(wingWidth, 1f, 1f);
                    b.RightWing.localScale = new Vector3(-wingWidth, 1f, 1f);

                    int order = FlowerHouseSpriteLibrary.SortingOrderForZ(b.Position.z, layerOffset: 360);
                    b.LeftRenderer.sortingOrder = order;
                    b.RightRenderer.sortingOrder = order;
                }
            }

            for (int i = 0; i < _fireflies.Count; i++)
            {
                FireflyActor f = _fireflies[i];
                float x = f.Anchor.x + Mathf.Sin(t * f.FreqX + f.Phase) * f.RadiusX;
                float z = f.Anchor.z + Mathf.Cos(t * f.FreqZ + f.Phase * 0.7f) * f.RadiusZ;
                float y = f.Anchor.y + Mathf.Sin(t * 1.9f + f.Phase * 1.4f) * 0.32f;
                f.Root.position = new Vector3(x, y, z);

                float glow = 0.38f + 0.62f * (0.5f + 0.5f * Mathf.Sin(t * 2.8f + f.Phase));
                f.CoreRenderer.color = new Color(f.BaseColor.r, f.BaseColor.g, f.BaseColor.b, glow * 0.95f);
                f.HaloRenderer.color = new Color(f.BaseColor.r, f.BaseColor.g, f.BaseColor.b, glow * 0.36f);

                int order = FlowerHouseSpriteLibrary.SortingOrderForZ(z, layerOffset: 380);
                f.CoreRenderer.sortingOrder = order;
                f.HaloRenderer.sortingOrder = order - 1;
            }
        }

        private void SpawnButterfly(int index, Color color, FlowerHouseLayout layout)
        {
            var rootGo = new GameObject($"Butterfly_{index:D2}");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;
            rootGo.transform.localScale = Vector3.one * 0.42f;

            var leftGo = new GameObject("LeftWing");
            leftGo.transform.SetParent(rootGo.transform, false);
            var leftSr = leftGo.AddComponent<SpriteRenderer>();
            leftSr.sprite = _wingSprite;
            leftSr.color = color;

            var rightGo = new GameObject("RightWing");
            rightGo.transform.SetParent(rootGo.transform, false);
            var rightSr = rightGo.AddComponent<SpriteRenderer>();
            rightSr.sprite = _wingSprite;
            rightSr.color = color;

            Vector3 start = PickNextBlossomTarget(index, index * 1.3f);
            rootGo.transform.position = start;

            _butterflies.Add(new ButterflyActor
            {
                Root = rootGo.transform,
                LeftWing = leftGo.transform,
                RightWing = rightGo.transform,
                LeftRenderer = leftSr,
                RightRenderer = rightSr,
                Position = start,
                Target = PickNextBlossomTarget(index + 3, index * 2.1f),
                Speed = 1.35f + (index % 3) * 0.28f,
                FlapRate = 10.5f + (index % 4) * 1.4f,
                Phase = index * 1.17f,
                PauseTimer = (index % 2) * 0.9f
            });
        }

        private void SpawnFirefly(int index, FlowerHouseLayout layout, FlowerHouseSpriteLibrary sprites)
        {
            var rootGo = new GameObject($"Firefly_{index:D2}");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localRotation = FlowerHouseSpriteLibrary.CameraTilt;

            var haloGo = new GameObject("Halo");
            haloGo.transform.SetParent(rootGo.transform, false);
            haloGo.transform.localScale = Vector3.one * 0.42f;
            var haloSr = haloGo.AddComponent<SpriteRenderer>();
            haloSr.sprite = sprites.SoftCircle;

            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(rootGo.transform, false);
            coreGo.transform.localScale = Vector3.one * 0.13f;
            var coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = sprites.SoftCircle;

            bool isLunarCyan = index % 3 == 0;
            Color col = isLunarCyan
                ? new Color(0.68f, 0.95f, 1.0f, 1f)
                : new Color(1.0f, 0.92f, 0.56f, 1f);

            float ax = Mathf.Lerp(layout.MinX + 2.5f, layout.MaxX - 2.5f, ((index * 37) % 100) / 100f);
            float az = Mathf.Lerp(layout.MinZ + 3.0f, layout.MaxZ - 2.5f, ((index * 53 + 11) % 100) / 100f);
            Vector3 anchor = new Vector3(ax, 1.15f + (index % 4) * 0.25f, az);
            rootGo.transform.position = anchor;

            _fireflies.Add(new FireflyActor
            {
                Root = rootGo.transform,
                CoreRenderer = coreSr,
                HaloRenderer = haloSr,
                Anchor = anchor,
                RadiusX = 1.2f + (index % 3) * 0.6f,
                RadiusZ = 1.1f + ((index + 1) % 3) * 0.55f,
                FreqX = 0.55f + (index % 4) * 0.16f,
                FreqZ = 0.48f + ((index + 2) % 4) * 0.14f,
                Phase = index * 0.89f,
                BaseColor = col
            });
        }

        private Vector3 PickNextBlossomTarget(int seed, float time)
        {
            if (_pois != null && _pois.Count > 0)
            {
                int idx = Mathf.Abs(seed * 5 + Mathf.FloorToInt(time * 0.7f)) % _pois.Count;
                FlowerPoiSpec poi = _pois[idx];
                float jitterX = Mathf.Sin(seed * 2.3f) * 0.8f;
                float jitterZ = Mathf.Cos(seed * 1.9f) * 0.8f;
                return new Vector3(poi.X + jitterX, 1.1f, poi.Z + jitterZ);
            }

            return new Vector3(0f, 1.1f, 14f);
        }

        private static Sprite BuildButterflyWingSprite()
        {
            const int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1); // 0 at body hinge -> 1 at outer wing tip
                    float v = (y / (float)(size - 1)) * 2f - 1f; // -1 bottom -> +1 top

                    // Upper lobe + lower lobe of a delicate butterfly wing
                    float dxTop = (u - 0.52f) / 0.44f;
                    float dyTop = (v - 0.36f) / 0.48f;
                    float dTop = dxTop * dxTop + dyTop * dyTop;

                    float dxBot = (u - 0.38f) / 0.32f;
                    float dyBot = (v + 0.34f) / 0.38f;
                    float dBot = dxBot * dxBot + dyBot * dyBot;

                    float d = Mathf.Min(dTop, dBot);
                    if (d < 1f)
                    {
                        // Storybook dark-ink border around wing edge + luminous inner highlight
                        float edge = Mathf.Clamp01((1f - d) * 5.0f);
                        bool isInkOutline = d > 0.78f;
                        float spot = (u - 0.56f) * (u - 0.56f) + (v - 0.36f) * (v - 0.36f);
                        if (isInkOutline)
                        {
                            tex.SetPixel(x, y, new Color(0.24f, 0.18f, 0.22f, edge * 0.92f));
                        }
                        else if (spot < 0.028f)
                        {
                            tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
                        }
                        else
                        {
                            float shade = Mathf.Lerp(0.84f, 1.0f, 1f - u * 0.35f);
                            tex.SetPixel(x, y, new Color(shade, shade, shade, edge));
                        }
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.05f, 0.5f), size);
        }
    }
}
