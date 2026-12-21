using System.Collections.Generic;
using UnityEngine;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Loads and caches all 2D illustrated sprites for "A Casa de Flores" from Resources:
    /// - Integrated 2D conservatory map (extending casa2_flower_house.png)
    /// - 4 cohesive hand-drawn frame-by-frame Yuna 4-direction & admiring strips (Legend of Mana style)
    /// - 8-frame watercolor blue Fairy Nanda flight atlas
    /// </summary>
    public sealed class FlowerHouseSpriteLibrary
    {
        public static readonly Quaternion CameraTilt = Quaternion.Euler(55f, 0f, 0f);

        private readonly Dictionary<string, Sprite> _singleCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite[]> _stripCache = new Dictionary<string, Sprite[]>();
        private Sprite[] _nandaFrames;
        private Sprite _softCircle;
        private Sprite _softRing;
        private Sprite _cartoonShadow;
        private Sprite _sparkleStar;

        public Sprite MapSprite => LoadSingle("FlowerHouse/flower_house_map_2d", new Vector2(0.5f, 0.5f), 100f);

        // Rodada B: painel do jardim ao norte (arte aprovada por Sérgio
        // em 2026-12-20), continuação do mapa do conservatório.
        public Sprite GardenMapSprite => LoadSingle("FlowerHouse/flower_house_garden_2d", new Vector2(0.5f, 0.5f), 100f);

        // Arco de transição casa/jardim (arte aprovada por Sérgio em
        // 2026-12-20): pórtico de madeira com trepadeira sobre a
        // emenda dos painéis em Z 28. Pivot na base central — o
        // billboard vertical nasce no chão, como os personagens.
        public Sprite ArchTransitionSprite => LoadSingle("FlowerHouse/flower_house_arch_transition", new Vector2(0.5f, 0.0f), 100f);

        // Passarelas elevadas sobre a volta do canteiro de
        // hortênsias (arte aprovada por Sérgio em 2026-12-21,
        // resolução cheia, sem downscale): prop plano na perspectiva
        // do painel do jardim — tabuleiro de madeira com corrimãos
        // baixos e degraus de pedra nas pontas. Pivot central: o
        // sprite deita no plano do chão como os painéis.
        public Sprite WalkwaySprite => LoadSingle("FlowerHouse/flower_house_walkway", new Vector2(0.5f, 0.5f), 100f);
        public Sprite DoorLeafLeft => LoadSingle("FlowerHouse/door_leaf_left", new Vector2(0.0f, 0.0f), 100f);
        public Sprite DoorLeafRight => LoadSingle("FlowerHouse/door_leaf_right", new Vector2(1.0f, 0.0f), 100f);

        public Sprite[] YunaWalkDownFrames => LoadHorizontalStrip("FlowerHouse/YunaSprites/yuna_walk_down", 8, new Vector2(0.5f, 0.03f), 205f);
        public Sprite[] YunaWalkUpFrames => LoadHorizontalStrip("FlowerHouse/YunaSprites/yuna_walk_up", 8, new Vector2(0.5f, 0.03f), 205f);
        public Sprite[] YunaWalkSideFrames => LoadHorizontalStrip("FlowerHouse/YunaSprites/yuna_walk_side", 8, new Vector2(0.5f, 0.03f), 205f);
        public Sprite[] YunaAdmireFrames => LoadHorizontalStrip("FlowerHouse/YunaSprites/yuna_admire", 8, new Vector2(0.5f, 0.03f), 205f);

        // Pose cômica de medo da fuga dos insetinhos (braços erguidos,
        // gritando). As tiras yuna_flee_* entram depois; até lá o fallback
        // mantém as tiras walk, então basta soltar os PNGs em
        // Resources/FlowerHouse/YunaSprites/ para a pose trocar sozinha.
        public Sprite[] YunaFleeDownFrames => LoadHorizontalStripOrFallback("FlowerHouse/YunaSprites/yuna_flee_down", 8, new Vector2(0.5f, 0.03f), 205f, YunaWalkDownFrames);
        public Sprite[] YunaFleeUpFrames => LoadHorizontalStripOrFallback("FlowerHouse/YunaSprites/yuna_flee_up", 8, new Vector2(0.5f, 0.03f), 205f, YunaWalkUpFrames);
        public Sprite[] YunaFleeSideFrames => LoadHorizontalStripOrFallback("FlowerHouse/YunaSprites/yuna_flee_side", 8, new Vector2(0.5f, 0.03f), 205f, YunaWalkSideFrames);

        public Sprite[] NandaFlyDownFrames => LoadHorizontalStripOrFallback("FlowerHouse/NandaSprites/nanda_fly_down", 4, new Vector2(0.5f, 0.5f), 190f, NandaFlightFrames);
        public Sprite[] NandaFlyUpFrames => LoadHorizontalStripOrFallback("FlowerHouse/NandaSprites/nanda_fly_up", 4, new Vector2(0.5f, 0.5f), 190f, NandaFlightFrames);
        public Sprite[] NandaFlySideFrames => LoadHorizontalStripOrFallback("FlowerHouse/NandaSprites/nanda_fly_side", 4, new Vector2(0.5f, 0.5f), 190f, NandaFlightFrames);

        public Sprite SoftCircle => _softCircle ??= BuildRadialSprite(64, ring: false);
        public Sprite SoftRing => _softRing ??= BuildRadialSprite(128, ring: true);
        public Sprite CartoonShadow => _cartoonShadow ??= BuildCartoonShadowSprite(96);
        public Sprite SparkleStar => _sparkleStar ??= BuildSparkleStarSprite(48);

        public Sprite[] NandaFlightFrames
        {
            get
            {
                if (_nandaFrames != null)
                {
                    return _nandaFrames;
                }

                Texture2D atlas = Resources.Load<Texture2D>("CityInteriors/nanda_flight_atlas");
                if (atlas == null)
                {
                    _nandaFrames = new[] { SoftCircle };
                    return _nandaFrames;
                }

                const int cols = 4;
                const int rows = 2;
                int fw = atlas.width / cols;
                int fh = atlas.height / rows;
                _nandaFrames = new Sprite[cols * rows];
                int idx = 0;
                for (int r = rows - 1; r >= 0; r--)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        var rect = new Rect(c * fw, r * fh, fw, fh);
                        _nandaFrames[idx++] = Sprite.Create(atlas, rect, new Vector2(0.5f, 0.5f), 260f);
                    }
                }

                return _nandaFrames;
            }
        }

        public static int SortingOrderForZ(float worldZ, int layerOffset = 0)
        {
            return Mathf.RoundToInt((42f - worldZ) * 20f) + layerOffset;
        }

        // Camada superior dos personagens (decisão de Sérgio,
        // 2026-12-21): Yuna e Nanda desenham SEMPRE acima dos
        // painéis e dos objetos da fase, em qualquer Z — a fórmula
        // por Z sozinha jogava o corpo da Yuna para trás do painel
        // do jardim ao norte de Z 52,45 (hipótese H1 da auditoria do
        // guardrail). A matemática vive no Core
        // (FlowerHouseSortingPolicy, testável); aqui é só o adaptador.
        // As sombras de chão dos personagens NÃO usam estes helpers:
        // continuam fixas e baixas (-70/-50), coladas no piso.
        public static int GirlSortingOrderForZ(float worldZ)
        {
            return FlowerHouseSortingPolicy.GirlOrderForZ(worldZ);
        }

        public static int FairySortingOrderForZ(float worldZ, int layerOffset)
        {
            return FlowerHouseSortingPolicy.FairyOrderForZ(worldZ, layerOffset);
        }

        private Sprite[] LoadHorizontalStripOrFallback(string resourcePath, int frameCount, Vector2 pivot, float pixelsPerUnit, Sprite[] fallback)
        {
            if (_stripCache.TryGetValue(resourcePath, out Sprite[] cached))
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                return fallback;
            }

            return LoadHorizontalStrip(resourcePath, frameCount, pivot, pixelsPerUnit);
        }

        private Sprite[] LoadHorizontalStrip(string resourcePath, int frameCount, Vector2 pivot, float pixelsPerUnit)
        {
            if (_stripCache.TryGetValue(resourcePath, out Sprite[] cached))
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Debug.LogWarning($"[FlowerHouseSpriteLibrary] Missing sprite strip at Resources/{resourcePath}");
                return new[] { SoftCircle };
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            int cellW = tex.width / frameCount;
            int cellH = tex.height;
            var frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                var rect = new Rect(i * cellW, 0f, cellW, cellH);
                frames[i] = Sprite.Create(tex, rect, pivot, pixelsPerUnit);
            }

            _stripCache[resourcePath] = frames;
            return frames;
        }

        private Sprite LoadSingle(string resourcePath, Vector2 pivot, float pixelsPerUnit)
        {
            if (_singleCache.TryGetValue(resourcePath, out Sprite cached))
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Debug.LogWarning($"[FlowerHouseSpriteLibrary] Missing sprite texture at Resources/{resourcePath}");
                return SoftCircle;
            }

            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                pivot,
                pixelsPerUnit);
            _singleCache[resourcePath] = sprite;
            return sprite;
        }

        private static Sprite BuildRadialSprite(int size, bool ring)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;
                    if (ring)
                    {
                        float distFromEdge = Mathf.Abs(d - 0.84f);
                        alpha = Mathf.Clamp01(1f - distFromEdge / 0.14f);
                        alpha *= alpha;
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(1f - d);
                        alpha *= alpha;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildCartoonShadowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // Crisp storybook cel-shaded edge (solid core up to 0.72, clean short feather to 0.96)
                    float alpha = d <= 0.72f ? 1f : Mathf.Clamp01((0.96f - d) / 0.24f);
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildSparkleStarSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x - half) / half);
                    float dy = Mathf.Abs((y - half) / half);
                    // Delicate 4-point storybook sparkle star (diamond hyperbola + bright center)
                    float star = Mathf.Pow(dx, 0.52f) + Mathf.Pow(dy, 0.52f);
                    float core = Mathf.Sqrt(dx * dx + dy * dy);
                    float aStar = Mathf.Clamp01((0.96f - star) / 0.34f);
                    float aCore = Mathf.Clamp01((0.36f - core) / 0.36f);
                    float alpha = Mathf.Clamp01(Mathf.Max(aStar, aCore));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
