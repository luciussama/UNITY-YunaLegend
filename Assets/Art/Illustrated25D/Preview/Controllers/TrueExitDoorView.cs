using System.Collections.Generic;
using UnityEngine;
using YunaLegend.DarkRoom;

namespace YunaLegend.Illustrated25D.Preview.Controllers
{
    /// <summary>
    /// Adaptador MonoBehaviour (Humble Object) da porta real de saida do Quarto Escuro (Plataforma 37).
    /// Projeta a luz quente acolhedora do Toy Room atraves da fresta da porta de madeira (sempre visivel
    /// na penumbra) e executa o feedback de abertura/entrada quando Yuna atravessa o vao da porta.
    /// </summary>
    public sealed class TrueExitDoorView : MonoBehaviour
    {
        private readonly HashSet<Renderer> selfLitRenderers = new HashSet<Renderer>();
        private readonly List<Object> ownedResources = new List<Object>();

        private IllustratedPlatformView platformView;
        private Yuna25DPlayerController player;
        private IllustratedPlatformSpec spec;

        private GameObject glowRoot;
        private SpriteRenderer warmHaloRenderer;
        private SpriteRenderer interiorGlowRenderer;
        private SpriteRenderer thresholdSpillRenderer;
        private SpriteRenderer entryBloomRenderer;

        private AudioSource doorAudioSource;
        private AudioClip doorOpenChimeClip;

        private bool isEntering;
        private float entryElapsed;
        private Vector3 yunaEntryStartPos;
        private Vector3 warmHaloBaseScale;
        private Vector3 interiorGlowBaseScale;

        public bool IsEntering => isEntering;
        public float EntryElapsed => entryElapsed;
        public float PlatformCenterWorldX => spec.targetX;
        public float DoorCenterWorldX => spec.targetX + TrueExitDoorTimeline.DoorCenterOffsetX;

        public bool IsSelfLitGlowRenderer(Renderer renderer)
        {
            return renderer != null && selfLitRenderers.Contains(renderer);
        }

        public void Install(
            IllustratedPlatformView view,
            Yuna25DPlayerController yunaPlayer,
            IllustratedPlatformSpec platformSpec)
        {
            platformView = view;
            player = yunaPlayer;
            spec = platformSpec;

            BuildDoorwayGlowLayers();
            BuildDoorAudio();
            ResetDoorState();
        }

        public void BeginDoorEntry()
        {
            if (isEntering)
            {
                return;
            }

            isEntering = true;
            entryElapsed = 0f;
            if (player != null)
            {
                yunaEntryStartPos = player.transform.position;
            }

            if (doorAudioSource != null && doorOpenChimeClip != null)
            {
                doorAudioSource.PlayOneShot(doorOpenChimeClip, 0.28f);
            }

            ApplySample(TrueExitDoorTimeline.EvaluateDoorEntry(0f));
        }

        public void ResetDoorState()
        {
            isEntering = false;
            entryElapsed = 0f;
            ApplySample(TrueExitDoorTimeline.EvaluateIdleGlow(0f, TrueExitDoorTimeline.ApproachGlowRangeMetres));
        }

        private void Update()
        {
            if (glowRoot == null)
            {
                return;
            }

            if (isEntering)
            {
                entryElapsed += Time.deltaTime;
                TrueExitDoorSample entrySample = TrueExitDoorTimeline.EvaluateDoorEntry(entryElapsed);
                ApplySample(entrySample);

                if (player != null)
                {
                    float targetX = DoorCenterWorldX;
                    float targetY = yunaEntryStartPos.y;
                    float currentX = Mathf.Lerp(yunaEntryStartPos.x, targetX, entrySample.YunaEntryBlend);
                    player.transform.position = new Vector3(currentX, targetY, yunaEntryStartPos.z);
                }
                return;
            }

            float distance = player != null
                ? Mathf.Abs(player.transform.position.x - DoorCenterWorldX)
                : TrueExitDoorTimeline.ApproachGlowRangeMetres;

            TrueExitDoorSample idleSample = TrueExitDoorTimeline.EvaluateIdleGlow(Time.time, distance);
            ApplySample(idleSample);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ownedResources.Count; i++)
            {
                if (ownedResources[i] == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(ownedResources[i]);
                }
                else
                {
                    DestroyImmediate(ownedResources[i]);
                }
            }
            ownedResources.Clear();
            selfLitRenderers.Clear();
        }

        private void ApplySample(TrueExitDoorSample sample)
        {
            if (warmHaloRenderer != null)
            {
                warmHaloRenderer.color = new Color(1.0f, 0.78f, 0.38f, sample.HaloAlpha);
                warmHaloRenderer.transform.localScale = warmHaloBaseScale * sample.HaloScale;
            }

            if (interiorGlowRenderer != null)
            {
                interiorGlowRenderer.color = new Color(1.0f, 0.93f, 0.72f, sample.InteriorGlowAlpha);
                float widenX = Mathf.Lerp(1.0f, 1.38f, sample.OpenProgress);
                interiorGlowRenderer.transform.localScale = new Vector3(
                    interiorGlowBaseScale.x * widenX,
                    interiorGlowBaseScale.y,
                    1f);
            }

            if (thresholdSpillRenderer != null)
            {
                thresholdSpillRenderer.color = new Color(1.0f, 0.84f, 0.48f, sample.ThresholdSpillAlpha);
            }

            if (entryBloomRenderer != null)
            {
                entryBloomRenderer.color = new Color(1.0f, 0.96f, 0.84f, sample.EntryBloomAlpha);
            }
        }

        private void BuildDoorwayGlowLayers()
        {
            glowRoot = new GameObject("Porta_Saida_37_Luz_Quente");
            glowRoot.transform.SetParent(transform, false);
            // Posiciona a raiz exatamente sobre a superficie real de apoio da Plataforma 37
            glowRoot.transform.position = new Vector3(spec.targetX, spec.TopY, 0f);

            var selfLitMaterial = new Material(Shader.Find("Sprites/Default"));
            ownedResources.Add(selfLitMaterial);

            float ppm = Mathf.Max(1f, spec.PixelsPerMetre);
            // Medicoes reais do vao iluminado em 37-true-dream-portal-v1.png (896x1200)
            float crackCenterX = (552f - spec.centrePixelX) / ppm;
            float doorCenterX = (460f - spec.centrePixelX) / ppm;
            float doorHeight = (686f - 234f) / ppm;
            float doorMidY = ((spec.landingPixelY - 460f) / ppm);

            // 1) Halo ambar suave atras da moldura de madeira (visivel a distancia no Quarto Escuro)
            Sprite radialSprite = CreateSoftRadialSprite(128);
            warmHaloRenderer = CreateGlowLayer(
                "Porta_Halo_Ambar",
                radialSprite,
                selfLitMaterial,
                new Vector3(doorCenterX, doorMidY, 0.04f),
                new Vector3(4.6f, 4.9f, 1f),
                sortingOrder: -2);
            warmHaloBaseScale = warmHaloRenderer.transform.localScale;

            // 2) Luz quente do Toy Room vazando pela fresta da porta entreaberta (atras de Yuna)
            Sprite doorwaySprite = CreateSoftDoorwayBeamSprite(128, 192);
            interiorGlowRenderer = CreateGlowLayer(
                "Porta_Luz_Interior_ToyRoom",
                doorwaySprite,
                selfLitMaterial,
                new Vector3(crackCenterX, doorMidY, 0.02f),
                new Vector3(1.18f, doorHeight * 1.02f, 1f),
                sortingOrder: 0);
            interiorGlowBaseScale = interiorGlowRenderer.transform.localScale;

            // 3) Reflexo dourado derramado sobre a soleira de madeira onde Yuna pisa
            thresholdSpillRenderer = CreateGlowLayer(
                "Porta_Reflexo_Soleira",
                radialSprite,
                selfLitMaterial,
                new Vector3(doorCenterX + 0.16f, 0.02f, 0.01f),
                new Vector3(2.85f, 0.62f, 1f),
                sortingOrder: 0);

            // 4) Climax luminoso dourado na frente de Yuna ao cruzar o portal para o Toy Room
            entryBloomRenderer = CreateGlowLayer(
                "Porta_Bloom_Entrada",
                radialSprite,
                selfLitMaterial,
                new Vector3(doorCenterX, doorMidY, -0.05f),
                new Vector3(5.6f, 5.8f, 1f),
                sortingOrder: 30);
        }

        private SpriteRenderer CreateGlowLayer(
            string objectName,
            Sprite sprite,
            Material material,
            Vector3 localPosition,
            Vector3 localScale,
            int sortingOrder)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(glowRoot.transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = sortingOrder;
            selfLitRenderers.Add(sr);
            return sr;
        }

        private Sprite CreateSoftRadialSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float dist = Mathf.Sqrt((nx * nx) + (ny * ny));
                    float falloff = Mathf.Clamp01(1f - dist);
                    float alpha = falloff * falloff * (3f - (2f * falloff));
                    pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            ownedResources.Add(tex);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size,
                0,
                SpriteMeshType.FullRect);
            ownedResources.Add(sprite);
            return sprite;
        }

        private Sprite CreateSoftDoorwayBeamSprite(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float verticalFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.14f))
                    * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) / 0.16f));

                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float horizontalFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.24f))
                        * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.24f));

                    float alpha = Mathf.Clamp01(verticalFade * horizontalFade);
                    pixels[(y * width) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            ownedResources.Add(tex);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                width,
                0,
                SpriteMeshType.FullRect);
            ownedResources.Add(sprite);
            return sprite;
        }

        private void BuildDoorAudio()
        {
            doorAudioSource = gameObject.GetComponent<AudioSource>();
            if (doorAudioSource == null)
            {
                doorAudioSource = gameObject.AddComponent<AudioSource>();
            }

            doorAudioSource.playOnAwake = false;
            doorAudioSource.spatialBlend = 0f;

            const int sampleRate = 22050;
            const float duration = 0.72f;
            int totalSamples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[totalSamples];

            // Acorde caloroso de abertura (C5 - E5 - G5) com leve ressonancia de madeira
            float[] freqs = { 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.04f)) * Mathf.Exp(-t * 3.8f);
                float sample = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float delay = f * 0.055f;
                    if (t >= delay)
                    {
                        float lt = t - delay;
                        float noteEnv = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(lt / 0.025f)) * Mathf.Exp(-lt * 4.2f);
                        sample += Mathf.Sin(2f * Mathf.PI * freqs[f] * lt) * noteEnv * 0.24f;
                    }
                }

                // Suave estalo/rangido grave de madeira nos primeiros 0.14s
                float woodCreak = Mathf.Sin(2f * Mathf.PI * (140f + (55f * t)) * t) * Mathf.Exp(-t * 18f) * 0.12f;
                data[i] = Mathf.Clamp((sample * env) + woodCreak, -0.95f, 0.95f);
            }

            doorOpenChimeClip = AudioClip.Create("SFX_DarkRoom_TrueExitDoorOpen", totalSamples, 1, sampleRate, false);
            doorOpenChimeClip.SetData(data, 0);
            ownedResources.Add(doorOpenChimeClip);
        }
    }
}
