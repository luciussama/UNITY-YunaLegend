using UnityEngine;
using UnityEngine.UI;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Cinematica ilustrada em tela cheia 16:9 (no mesmo padrao artistico de DreamWorldOpeningView)
    /// para a transicao do voo na folha para a sequencia da barata:
    /// - Dissolve cinematografico ao fim da queda do ceu (GlideLanding) para a floresta morta pintada a mao.
    /// - NightmareIntro (silencio): Yuna desenhada a mao (sprites canonicos de DreamWorldOpening) olhando ao redor no escuro.
    /// - NightmareReveal (Bug attack.mp3): arrepio -> barata colossal emergindo do tunel da floresta (0.16x -> 1.12x)
    ///   com passadas sacudindo o quadro e olhos/God Rays vermelhos inundando a tela.
    /// </summary>
    internal sealed class DreamWorldNightmareCinematicView
    {
        private const string OpeningArtPath = "DreamWorldOpening/";
        private const string NightmareArtPath = "DreamWorldNightmare/";
        private const string YunaArtPath = "DreamWorldYuna/";

        private static readonly Color SwampYunaTint = new Color(0.68f, 0.64f, 0.70f, 1f);
        private static readonly Color CrimsonYunaTint = new Color(1.0f, 0.56f, 0.52f, 1f);

        private readonly RectTransform root;
        private readonly RectTransform frameRect;
        private readonly RawImage backdrop;
        private readonly RawImage cockroach;
        private readonly RawImage leftGodRay;
        private readonly RawImage rightGodRay;
        private readonly RawImage crimsonWash;
        private readonly RawImage yuna;
        private readonly RawImage picnicScreamLayer;
        private readonly RawImage picnicReliefLayer;
        private readonly RawImage fadeOverlay;

        private readonly Texture2D lostPose;
        private readonly Texture2D discoverPose;
        private readonly Texture2D pleadPose;
        private readonly Texture2D panicPose;

        public DreamWorldNightmareCinematicView(Transform canvas)
        {
            RawImage matte = CreateImage("NightmareCinematicMatte", canvas);
            root = matte.rectTransform;
            root.SetSiblingIndex(1); // Right above OpeningMatte, below DialoguePanel
            Stretch(root);
            matte.color = Color.black;

            RawImage frameBg = CreateImage("NightmareFrame", root);
            frameRect = frameBg.rectTransform;
            frameBg.color = new Color(0.02f, 0.01f, 0.015f, 1f);
            var fit = frameBg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            // Mask so Ken Burns zoom & shake never bleed outside 16:9 frame
            frameBg.gameObject.AddComponent<RectMask2D>();

            backdrop = CreateImage("NightmareSwampBackdrop", frameRect);
            Stretch(backdrop.rectTransform);
            backdrop.texture = Resources.Load<Texture2D>(NightmareArtPath + "DeadSwampForest");

            cockroach = CreateImage("NightmareCockroach", frameRect);
            cockroach.texture = Resources.Load<Texture2D>(NightmareArtPath + "Cockroach");

            Texture2D godRayTex = Resources.Load<Texture2D>(NightmareArtPath + "GodRay");
            leftGodRay = CreateImage("NightmareGodRayLeft", frameRect);
            leftGodRay.texture = godRayTex;
            rightGodRay = CreateImage("NightmareGodRayRight", frameRect);
            rightGodRay.texture = godRayTex;

            crimsonWash = CreateImage("NightmareCrimsonWash", frameRect);
            Stretch(crimsonWash.rectTransform);
            crimsonWash.color = new Color(0.75f, 0.04f, 0.04f, 0f);

            yuna = CreateImage("NightmareYuna", frameRect);
            lostPose = Resources.Load<Texture2D>(OpeningArtPath + "Lost");
            discoverPose = Resources.Load<Texture2D>(OpeningArtPath + "Discover");
            pleadPose = Resources.Load<Texture2D>(OpeningArtPath + "Plead");
            panicPose = Resources.Load<Texture2D>(YunaArtPath + "Yuna_Crouch_Panic");

            picnicScreamLayer = CreateImage("PicnicWakeScreamLayer", frameRect);
            Stretch(picnicScreamLayer.rectTransform);
            picnicScreamLayer.texture = Resources.Load<Texture2D>(NightmareArtPath + "PicnicWakeScream");
            picnicScreamLayer.gameObject.SetActive(false);

            picnicReliefLayer = CreateImage("PicnicWakeReliefLayer", frameRect);
            Stretch(picnicReliefLayer.rectTransform);
            picnicReliefLayer.texture = Resources.Load<Texture2D>(NightmareArtPath + "PicnicWakeRelief");
            picnicReliefLayer.gameObject.SetActive(false);

            fadeOverlay = CreateImage("NightmareFadeOverlay", root);
            Stretch(fadeOverlay.rectTransform);
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);

            root.gameObject.SetActive(false);
        }

        public void Update(DreamWorldSimulation sim)
        {
            if (sim == null)
            {
                root.gameObject.SetActive(false);
                return;
            }

            // Smooth fade-to-black during the last 0.65s of the sky plummet (GlideLanding)
            if (sim.Phase == DreamWorldPhase.GlideLanding)
            {
                float t = Mathf.Clamp01(sim.PhaseTimer / DreamWorldConfig.GlideLandingDuration);
                float fadeOut = Mathf.Clamp01((t - 0.68f) / 0.30f);
                bool showFade = fadeOut > 0.005f;
                root.gameObject.SetActive(showFade);
                if (showFade)
                {
                    frameRect.gameObject.SetActive(false);
                    fadeOverlay.color = new Color(0f, 0f, 0f, fadeOut);
                }

                return;
            }

            // Uma vez acordada no piquenique (NightmareWake e Finished), JAMAIS retornar ao cenario do pesadelo!
            bool active = sim.IsInNightmareCinematic || sim.Phase == DreamWorldPhase.Finished;
            root.gameObject.SetActive(active);
            if (!active)
            {
                return;
            }

            frameRect.gameObject.SetActive(true);
            float time = sim.Time;

            if (sim.Phase == DreamWorldPhase.NightmareIntro)
            {
                picnicScreamLayer.gameObject.SetActive(false);
                picnicReliefLayer.gameObject.SetActive(false);
                UpdateIntroShot(sim, time);
                return;
            }

            if (sim.Phase == DreamWorldPhase.NightmareFinalCapture)
            {
                picnicScreamLayer.gameObject.SetActive(false);
                picnicReliefLayer.gameObject.SetActive(false);
                UpdateFinalCaptureShot(sim, time);
                return;
            }

            if (sim.Phase == DreamWorldPhase.NightmareWake || sim.Phase == DreamWorldPhase.Finished)
            {
                UpdateWakeShot(sim, time);
                return;
            }

            picnicScreamLayer.gameObject.SetActive(false);
            picnicReliefLayer.gameObject.SetActive(false);
            UpdateRevealShot(sim, time);
        }

        private void UpdateIntroShot(DreamWorldSimulation sim, float time)
        {
            // Fade in from black into the silent dark swamp
            float fadeIn = 1f - Mathf.Clamp01(sim.PhaseTimer / 0.75f);
            fadeOverlay.color = new Color(0f, 0f, 0f, fadeIn);

            backdrop.rectTransform.localScale = Vector3.one * (1.0f + Mathf.Clamp01(sim.PhaseTimer / 20f) * 0.03f);
            backdrop.rectTransform.anchoredPosition = Vector2.zero;
            backdrop.color = new Color(0.76f, 0.72f, 0.74f, 1f);

            cockroach.gameObject.SetActive(false);
            leftGodRay.gameObject.SetActive(false);
            rightGodRay.gameObject.SetActive(false);
            crimsonWash.color = new Color(0.65f, 0.04f, 0.04f, 0f);

            int beat = sim.NightmareIntro.BeatIndex;
            float elapsed = sim.NightmareIntro.BeatElapsed;
            bool lookLeft = beat == 0 && ((elapsed % 4.0f) > 2.0f);

            yuna.texture = beat == 0 ? lostPose : (discoverPose != null ? discoverPose : lostPose);
            yuna.color = SwampYunaTint;
            yuna.uvRect = lookLeft ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);

            float shiver = beat >= 1 ? Mathf.Sin(time * 16f) * 0.0025f : 0f;
            float bob = Mathf.Sin(time * 2.4f) * 0.003f;
            Place(yuna, 0.50f + shiver, 0.16f + bob, 0.42f);
        }

        private void UpdateRevealShot(DreamWorldSimulation sim, float time)
        {
            float p = Mathf.Clamp01(sim.NightmareRevealProgress);
            float approach = Mathf.SmoothStep(0f, 1f, p);
            float eyeIgnite = Mathf.Clamp01((approach - 0.32f) / 0.48f);

            // Fade to black at the very end to dissolve smoothly into 3D stealth gameplay
            float endFade = Mathf.Clamp01((p - 0.90f) / 0.10f);
            fadeOverlay.color = new Color(0f, 0f, 0f, endFade);

            // Heavy footstep screen shake on the entire 16:9 illustration
            float impact = sim.CockroachFootstepImpact;
            Vector2 shake = impact > 0.001f
                ? new Vector2(Mathf.Sin(time * 52f) * 10f * impact, Mathf.Cos(time * 67f) * 12f * impact)
                : Vector2.zero;

            backdrop.rectTransform.localScale = Vector3.one * (1.03f + (approach * 0.07f));
            backdrop.rectTransform.anchoredPosition = shake;
            backdrop.color = Color.Lerp(new Color(0.74f, 0.68f, 0.70f, 1f), new Color(0.88f, 0.46f, 0.44f, 1f), eyeIgnite);

            // Colossal cockroach emerges slowly out of the dark forest tunnel behind Yuna!
            cockroach.gameObject.SetActive(cockroach.texture != null);
            float roachHeight = Mathf.Lerp(0.18f, 1.08f, approach);
            float roachBottom = Mathf.Lerp(0.38f, 0.05f, approach) + Mathf.Abs(Mathf.Sin(sim.CockroachWalkPhase)) * 0.016f;
            float roachX = 0.50f + Mathf.Sin(time * 1.1f) * 0.025f;
            Place(cockroach, roachX, roachBottom, roachHeight);
            float roachVis = Mathf.Lerp(0.18f, 1.0f, Mathf.Clamp01(approach * 1.35f));
            cockroach.color = new Color(roachVis, roachVis * (1f - eyeIgnite * 0.12f), roachVis * (1f - eyeIgnite * 0.14f), Mathf.Clamp01(approach * 2.2f));

            // Crimson God Ray beams igniting from the cockroach's glowing red eyes across Yuna
            bool showRays = eyeIgnite > 0.02f && leftGodRay.texture != null;
            leftGodRay.gameObject.SetActive(showRays);
            rightGodRay.gameObject.SetActive(showRays);
            if (showRays)
            {
                float eyeY = roachBottom + roachHeight * 0.56f;
                float eyeSpread = roachHeight * 0.075f;
                float rayAlpha = eyeIgnite * (0.48f + 0.12f * Mathf.Sin(time * 5f));
                Color rayColor = new Color(1f, 0.10f, 0.08f, rayAlpha);
                float sweepAngle = Mathf.Sin(time * 1.8f) * 12f;

                PlaceGodRay(leftGodRay, roachX - eyeSpread, eyeY, roachHeight * 0.72f, -14f + sweepAngle, rayColor);
                PlaceGodRay(rightGodRay, roachX + eyeSpread, eyeY, roachHeight * 0.72f, 14f + sweepAngle, rayColor);
            }

            crimsonWash.color = new Color(0.82f, 0.05f, 0.04f, eyeIgnite * 0.22f);

            // Yuna: shivers looking back in dread, then drops to her knees covering her mouth in terror!
            bool kneelInTerror = p >= 0.30f;
            yuna.texture = kneelInTerror && pleadPose != null ? pleadPose : lostPose;
            yuna.uvRect = new Rect(0f, 0f, 1f, 1f);
            yuna.color = Color.Lerp(SwampYunaTint, CrimsonYunaTint, eyeIgnite);

            float shiver = Mathf.Sin(time * 28f) * (0.0045f + eyeIgnite * 0.003f);
            float yunaHeight = kneelInTerror ? 0.34f : 0.42f;
            Place(yuna, 0.50f + shiver, 0.14f, yunaHeight);
        }

        private void UpdateFinalCaptureShot(DreamWorldSimulation sim, float time)
        {
            // Decupagem em 4 planos identica a dreamNightmareCinematic.js (6.0s):
            // 1) walk (0.0..2.2s): Yuna anda sozinha na clareira escura sem cobertura.
            // 2) reaction (2.2..3.1s): close-up em Yuna parando e olhando para tras em choque.
            // 3) eyes (3.1..4.1s): super close-up nos olhos da Barata preenchendo a tela com tremor.
            // 4) capture (4.1..6.0s): Barata avanca, pisada em 5.65s, ergue Yuna em 5.80..6.00s -> corte seco sem flash!
            float age = sim.PhaseTimer;
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);

            float impact = Mathf.Max(sim.CockroachFootstepImpact, sim.CockroachStrikeImpact * 1.75f);
            float continuousShake = age >= 3.1f ? 4.5f : 0f;
            Vector2 shake = (impact > 0.001f || continuousShake > 0f)
                ? new Vector2(
                    Mathf.Sin(time * 58f) * (continuousShake + 15f * impact),
                    Mathf.Cos(time * 74f) * (continuousShake + 18f * impact))
                : Vector2.zero;

            backdrop.gameObject.SetActive(true);
            backdrop.rectTransform.anchoredPosition = shake;

            if (age < 2.2f)
            {
                // PLANO 1 — walk (0.0..2.2s)
                float q = Mathf.SmoothStep(0f, 1f, age / 2.2f);
                backdrop.rectTransform.localScale = Vector3.one * (1.02f + q * 0.035f);
                backdrop.color = new Color(0.72f, 0.68f, 0.72f, 1f);

                cockroach.gameObject.SetActive(false);
                leftGodRay.gameObject.SetActive(false);
                rightGodRay.gameObject.SetActive(false);
                crimsonWash.gameObject.SetActive(false);

                yuna.gameObject.SetActive(true);
                bool stepToggle = (Mathf.FloorToInt(age * 3f) % 2) == 0;
                yuna.texture = stepToggle ? lostPose : (discoverPose ?? lostPose);
                yuna.uvRect = new Rect(0f, 0f, 1f, 1f);
                yuna.color = SwampYunaTint;
                float walkX = Mathf.Lerp(0.45f, 0.54f, q);
                float walkBob = Mathf.Abs(Mathf.Sin(time * Mathf.PI * 4f)) * 0.005f;
                Place(yuna, walkX, 0.12f + walkBob, 0.44f);
                return;
            }

            if (age < 3.1f)
            {
                // PLANO 2 — reaction close-up (2.2..3.1s)
                float q = Mathf.SmoothStep(0f, 1f, (age - 2.2f) / 0.9f);
                backdrop.rectTransform.localScale = Vector3.one * (1.30f + q * 0.08f);
                backdrop.color = new Color(0.68f, 0.56f, 0.60f, 1f);

                cockroach.gameObject.SetActive(false);
                leftGodRay.gameObject.SetActive(false);
                rightGodRay.gameObject.SetActive(false);
                crimsonWash.gameObject.SetActive(true);
                crimsonWash.color = new Color(0.70f, 0.04f, 0.04f, q * 0.14f);

                yuna.gameObject.SetActive(true);
                yuna.texture = discoverPose ?? pleadPose ?? lostPose;
                yuna.uvRect = new Rect(1f, 0f, -1f, 1f); // Vira-se para tras em choque!
                yuna.color = Color.Lerp(SwampYunaTint, CrimsonYunaTint, q * 0.55f);
                float shiver = Mathf.Sin(time * 32f) * 0.004f;
                Place(yuna, 0.52f + shiver, 0.06f, 0.58f + q * 0.04f);
                return;
            }

            if (age < 4.1f)
            {
                // PLANO 3 — eyes super close-up (3.1..4.1s)
                float q = Mathf.SmoothStep(0f, 1f, age - 3.1f);
                backdrop.rectTransform.localScale = Vector3.one * (1.08f + q * 0.10f);
                backdrop.color = new Color(0.84f, 0.34f, 0.32f, 1f);

                yuna.gameObject.SetActive(false);
                cockroach.gameObject.SetActive(cockroach.texture != null);
                Place(cockroach, 0.50f + shake.x * 0.0008f, -0.58f + shake.y * 0.0008f, 2.05f + q * 0.25f);
                cockroach.color = new Color(1f, 0.88f, 0.84f, 1f);

                leftGodRay.gameObject.SetActive(false);
                rightGodRay.gameObject.SetActive(false);
                crimsonWash.gameObject.SetActive(true);
                crimsonWash.color = new Color(0.86f, 0.06f, 0.04f, 0.20f + q * 0.14f);
                return;
            }

            // PLANO 4 — capture (4.1..6.0s): Barata avanca, pisada em 5.65s, ergue Yuna em 5.80..6.00s -> corte seco!
            float cq = Mathf.SmoothStep(0f, 1f, (age - 4.1f) / 1.9f);
            float lift = Mathf.SmoothStep(0f, 1f, (age - 5.80f) / 0.20f);
            backdrop.rectTransform.localScale = Vector3.one * (1.04f + cq * 0.08f);
            backdrop.color = Color.Lerp(new Color(0.76f, 0.34f, 0.34f, 1f), new Color(0.95f, 0.22f, 0.20f, 1f), cq);

            cockroach.gameObject.SetActive(cockroach.texture != null);
            float roachHeight = Mathf.Lerp(1.18f, 1.92f, cq);
            float roachBottom = Mathf.Lerp(0.02f, -0.34f, cq) + Mathf.Abs(Mathf.Sin(time * 6.5f)) * 0.015f;
            float roachX = 0.48f - cq * 0.04f;
            Place(cockroach, roachX, roachBottom, roachHeight);
            cockroach.color = new Color(1f, 0.90f - cq * 0.12f, 0.86f - cq * 0.14f, Mathf.Lerp(0.65f, 1f, cq));

            bool showRays = leftGodRay.texture != null;
            leftGodRay.gameObject.SetActive(showRays);
            rightGodRay.gameObject.SetActive(showRays);
            if (showRays)
            {
                float eyeY = roachBottom + roachHeight * 0.56f;
                float eyeSpread = roachHeight * 0.075f;
                Color rayColor = new Color(1f, 0.08f, 0.06f, 0.55f + 0.14f * Mathf.Sin(time * 10f));
                PlaceGodRay(leftGodRay, roachX - eyeSpread, eyeY, roachHeight * 0.72f, -8f, rayColor);
                PlaceGodRay(rightGodRay, roachX + eyeSpread, eyeY, roachHeight * 0.72f, 8f, rayColor);
            }

            crimsonWash.gameObject.SetActive(true);
            crimsonWash.color = new Color(0.84f, 0.04f, 0.04f, 0.22f + cq * 0.20f);

            yuna.gameObject.SetActive(true);
            yuna.texture = panicPose != null ? panicPose : (pleadPose != null ? pleadPose : lostPose);
            yuna.uvRect = new Rect(0f, 0f, 1f, 1f);
            yuna.color = Color.Lerp(CrimsonYunaTint, new Color(1f, 0.48f, 0.44f, 1f), cq);
            float panicShiver = Mathf.Sin(time * 40f) * 0.006f;
            float yunaX = 0.54f - 0.04f * lift + panicShiver;
            float yunaBottom = 0.09f + 0.10f * lift;
            Place(yuna, yunaX, yunaBottom, 0.42f);
            yuna.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lift * 7.5f);
        }

        private void UpdateWakeShot(DreamWorldSimulation sim, float time)
        {
            backdrop.gameObject.SetActive(false);
            cockroach.gameObject.SetActive(false);
            leftGodRay.gameObject.SetActive(false);
            rightGodRay.gameObject.SetActive(false);
            crimsonWash.gameObject.SetActive(false);
            yuna.gameObject.SetActive(false);
            yuna.rectTransform.localRotation = Quaternion.identity;

            // Corte seco direto para o piquenique ensolarado (sem flash branco); zoom de alivio 1.025 -> 1.00 em 2.0s!
            bool isFinished = sim.Phase == DreamWorldPhase.Finished;
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);

            int beatIndex = isFinished ? sim.NightmareWake.BeatCount : sim.NightmareWake.BeatIndex;
            float beatElapsed = sim.NightmareWake.BeatElapsed;
            bool dialogueVisible = sim.IsNightmareWakeDialogueVisible;

            // 0..0.40s: sobressalto/tremor do grito; 1.50s+: Beat 0 (PicnicWakeScream) -> Beat 1+ & Finished (PicnicWakeRelief).
            float reliefBlend = isFinished
                ? 1f
                : (!dialogueVisible || beatIndex == 0 ? 0f : (beatIndex == 1 ? Mathf.Clamp01(beatElapsed / 0.70f) : 1f));
            float startleJolt = !isFinished && sim.PhaseTimer < 0.40f
                ? Mathf.Sin(sim.PhaseTimer * 38f) * (1f - sim.PhaseTimer / 0.40f) * 9f
                : 0f;
            float reliefZoom = isFinished
                ? 1.0f
                : (1.0f + 0.025f * (1f - Mathf.SmoothStep(0f, 1f, sim.PhaseTimer / 2.0f)));

            picnicScreamLayer.gameObject.SetActive(picnicScreamLayer.texture != null);
            picnicScreamLayer.rectTransform.localScale = Vector3.one * reliefZoom;
            picnicScreamLayer.rectTransform.anchoredPosition = new Vector2(startleJolt, 0f);
            picnicScreamLayer.color = Color.white;

            bool showRelief = reliefBlend > 0.005f && picnicReliefLayer.texture != null;
            picnicReliefLayer.gameObject.SetActive(showRelief);
            if (showRelief)
            {
                picnicReliefLayer.rectTransform.localScale = Vector3.one * reliefZoom;
                picnicReliefLayer.rectTransform.anchoredPosition = Vector2.zero;
                picnicReliefLayer.color = new Color(1f, 1f, 1f, reliefBlend);
            }
        }

        private static void PlaceGodRay(RawImage ray, float originX, float originY, float length, float angleDeg, Color color)
        {
            ray.color = color;
            RectTransform rect = ray.rectTransform;
            float width = length * 0.42f;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchorMin = new Vector2(originX - width * 0.5f, originY - length);
            rect.anchorMax = new Vector2(originX + width * 0.5f, originY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        private static RawImage CreateImage(string name, Transform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RawImage image, float x, float bottom, float height)
        {
            if (image.texture == null)
            {
                return;
            }

            float width = height * image.texture.width / image.texture.height * (9f / 16f);
            RectTransform rect = image.rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchorMin = new Vector2(x - width * 0.5f, bottom);
            rect.anchorMax = new Vector2(x + width * 0.5f, bottom + height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
