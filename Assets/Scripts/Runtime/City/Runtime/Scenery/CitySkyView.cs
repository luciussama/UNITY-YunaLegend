using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Céu noturno da Cidade (expansão estética do piloto, Sérgio,
    /// 2026-12-22): uma esfera que segue a câmera, com textura
    /// equiretangular pintada em código — gradiente do horizonte ao
    /// zênite, estrelas determinísticas e a lua com halo posicionada em
    /// direção coerente com a luz direcional. Antes disto o fundo da
    /// fase era uma cor sólida — parte do "chapado" do playtest.
    /// O shader (YunaLegend/City/NightSky) é o padrão backdrop do
    /// projeto: fila Background, sem fog, sem escrita de profundidade.
    /// </summary>
    public sealed class CitySkyView
    {
        private const int TextureWidth = 1024;
        private const int TextureHeight = 512;
        private const float DomeRadius = 120f;
        private const int StarCount = 750;

        private readonly Transform _root;

        public CitySkyView(Transform parent)
        {
            _root = new GameObject("CityNightSky").transform;
            _root.SetParent(parent, false);

            GameObject dome = CityMeshAssets.CreateMeshPart(
                "SkyDome", _root, CityMeshAssets.Sphere, BuildMaterial(),
                Vector3.zero, Vector3.one * (DomeRadius * 2f), castShadows: false);
            dome.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        public void Sync(Vector3 cameraPosition)
        {
            _root.position = cameraPosition;
        }

        private static Material BuildMaterial()
        {
            Material material;
            Material asset = Resources.Load<Material>("CityNightSky");
            if (asset != null)
            {
                // O asset em Resources garante o shader dentro da build;
                // a textura é gerada em runtime e aplicada na cópia.
                material = new Material(asset);
            }
            else
            {
                Shader shader = Shader.Find("YunaLegend/City/NightSky")
                    ?? Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(shader);
            }

            Texture2D sky = BuildSkyTexture();
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", sky);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", sky);
            return material;
        }

        // Pintura em coordenadas de imagem: linha 0 = base da textura
        // (v=0, polo inferior da esfera embutida — convenção medida na
        // sonda SkyUvProbe: vértice superior tem v=1). O horizonte mora
        // em v≈0,5; abaixo dele quase nada se vê (a cidade cobre).
        private static Texture2D BuildSkyTexture()
        {
            var pixels = new Color32[TextureWidth * TextureHeight];
            for (int y = 0; y < TextureHeight; y++)
            {
                Color row = GradientAt(y / (float)(TextureHeight - 1));
                for (int x = 0; x < TextureWidth; x++)
                {
                    pixels[y * TextureWidth + x] = row;
                }
            }

            PaintStars(pixels);
            PaintMoon(pixels);

            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.wrapModeV = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color GradientAt(float v)
        {
            // Paradas (v, cor): zênite escuro → faixa do horizonte mais
            // clara e azulada → névoa profunda abaixo do horizonte.
            if (v < 0.44f) return Lerp(new Color(0.012f, 0.016f, 0.035f), new Color(0.030f, 0.042f, 0.090f), v / 0.44f);
            if (v < 0.50f) return Lerp(new Color(0.030f, 0.042f, 0.090f), new Color(0.105f, 0.135f, 0.260f), (v - 0.44f) / 0.06f);
            if (v < 0.56f) return Lerp(new Color(0.105f, 0.135f, 0.260f), new Color(0.075f, 0.100f, 0.215f), (v - 0.50f) / 0.06f);
            if (v < 0.75f) return Lerp(new Color(0.075f, 0.100f, 0.215f), new Color(0.035f, 0.052f, 0.125f), (v - 0.56f) / 0.19f);
            return Lerp(new Color(0.035f, 0.052f, 0.125f), new Color(0.010f, 0.016f, 0.048f), (v - 0.75f) / 0.25f);
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(
                a.r + (b.r - a.r) * t,
                a.g + (b.g - a.g) * t,
                a.b + (b.b - a.b) * t, 1f);
        }

        private static void PaintStars(Color32[] pixels)
        {
            // LCG determinístico: o céu é o mesmo em toda sessão/build.
            uint state = 20261222u;
            float Next()
            {
                state = state * 1664525u + 1013904223u;
                return (state >> 8) / 16777216f;
            }

            for (int i = 0; i < StarCount; i++)
            {
                float u = Next();
                float v = 0.52f + 0.48f * (float)Math.Pow(Next(), 0.8);
                float horizonFade = Mathf.Clamp01((v - 0.52f) / 0.10f);
                float brightness = (0.35f + 0.65f * Next()) * horizonFade;
                if (brightness <= 0.02f) continue;

                float tintPick = Next();
                Color tint = tintPick < 0.6f
                    ? new Color(1f, 1f, 1f)
                    : tintPick < 0.8f
                        ? new Color(1f, 0.92f, 0.80f)
                        : new Color(0.78f, 0.87f, 1f);
                Color star = tint * brightness;

                int cx = Mathf.FloorToInt(u * TextureWidth);
                int cy = Mathf.FloorToInt(v * TextureHeight);
                Plot(pixels, cx, cy, star, 1f);
                if (Next() < 0.05f)
                {
                    Plot(pixels, cx + 1, cy, star, 0.4f);
                    Plot(pixels, cx - 1, cy, star, 0.4f);
                    Plot(pixels, cx, cy + 1, star, 0.4f);
                    Plot(pixels, cx, cy - 1, star, 0.4f);
                }
            }
        }

        private static void PaintMoon(Color32[] pixels)
        {
            // A lua nasce na direção OPOSTA ao feixe da luz direcional
            // (rotação Euler 52, -28 do bootstrap): o brilho no céu e as
            // sombras no chão contam a mesma história.
            Vector3 moonDir = -(Quaternion.Euler(52f, -28f, 0f) * Vector3.forward).normalized;
            float u = 0.5f + Mathf.Atan2(moonDir.x, moonDir.z) / (2f * Mathf.PI);
            float v = 0.5f + Mathf.Asin(Mathf.Clamp(moonDir.y, -1f, 1f)) / Mathf.PI;
            int cx = Mathf.FloorToInt(u * TextureWidth);
            int cy = Mathf.FloorToInt(v * TextureHeight);

            const int haloRadius = 30;
            const int discRadius = 9;
            for (int dy = -haloRadius; dy <= haloRadius; dy++)
            {
                for (int dx = -haloRadius; dx <= haloRadius; dx++)
                {
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > haloRadius) continue;
                    if (dist <= discRadius)
                    {
                        Plot(pixels, cx + dx, cy + dy, new Color(0.93f, 0.96f, 1f), 1f);
                    }
                    else
                    {
                        float falloff = 1f - (dist - discRadius) / (haloRadius - discRadius);
                        Plot(pixels, cx + dx, cy + dy, new Color(0.30f, 0.38f, 0.58f), falloff * falloff * 0.55f);
                    }
                }
            }
        }

        private static void Plot(Color32[] pixels, int x, int y, Color add, float weight)
        {
            if (y < 0 || y >= TextureHeight) return;
            x = ((x % TextureWidth) + TextureWidth) % TextureWidth;
            int index = y * TextureWidth + x;
            Color32 current = pixels[index];
            float r = Mathf.Clamp01(current.r / 255f + add.r * weight);
            float g = Mathf.Clamp01(current.g / 255f + add.g * weight);
            float b = Mathf.Clamp01(current.b / 255f + add.b * weight);
            pixels[index] = new Color(r, g, b, 1f);
        }
    }
}
