using System;

namespace YunaLegend.Illustrated25D.Preview.Controllers
{
    /// <summary>
    /// Amostra pura de iluminacao e animacao da porta de saida real (Plataforma 37) do Quarto Escuro.
    /// </summary>
    public readonly struct TrueExitDoorSample
    {
        public readonly float OpenProgress;
        public readonly float InteriorGlowAlpha;
        public readonly float ThresholdSpillAlpha;
        public readonly float HaloAlpha;
        public readonly float HaloScale;
        public readonly float EntryBloomAlpha;
        public readonly float YunaEntryBlend;
        public readonly bool ReadyToTransition;

        public TrueExitDoorSample(
            float openProgress,
            float interiorGlowAlpha,
            float thresholdSpillAlpha,
            float haloAlpha,
            float haloScale,
            float entryBloomAlpha,
            float yunaEntryBlend,
            bool readyToTransition)
        {
            OpenProgress = openProgress;
            InteriorGlowAlpha = interiorGlowAlpha;
            ThresholdSpillAlpha = thresholdSpillAlpha;
            HaloAlpha = haloAlpha;
            HaloScale = haloScale;
            EntryBloomAlpha = entryBloomAlpha;
            YunaEntryBlend = yunaEntryBlend;
            ReadyToTransition = readyToTransition;
        }
    }

    /// <summary>
    /// Especificacao e linha do tempo pura (sem dependencias de UnityEngine) para a porta de madeira
    /// real na ultima plataforma (Plataforma 37) do Quarto Escuro, usada por Yuna para entrar no Toy Room.
    /// </summary>
    public static class TrueExitDoorTimeline
    {
        public const int PlatformIndex = 37;
        public const float DoorCenterOffsetX = 0.08f;
        public const float DoorTriggerHalfWidth = 0.62f;
        public const float DoorEntryDurationSeconds = 0.85f;
        public const float ApproachGlowRangeMetres = 12.0f;

        /// <summary>
        /// Verifica se Yuna alcancou efetivamente o vao da porta de saida sobre a Plataforma 37
        /// (na Etapa 3 ela corre da direita para a esquerda).
        /// </summary>
        public static bool HasReachedDoorway(
            int currentSupportIndex,
            bool isGrounded,
            bool isStumbling,
            float playerX,
            float platformCenterX)
        {
            if (currentSupportIndex != PlatformIndex || !isGrounded || isStumbling)
            {
                return false;
            }

            float doorTriggerX = platformCenterX + DoorCenterOffsetX + DoorTriggerHalfWidth;
            return playerX <= doorTriggerX;
        }

        /// <summary>
        /// Calcula o brilho quente acolhedor que vaza pela fresta da porta de madeira no Quarto Escuro,
        /// mantendo a porta sempre legivel mesmo a distancia e intensificando conforme Yuna se aproxima.
        /// </summary>
        public static TrueExitDoorSample EvaluateIdleGlow(float timeSeconds, float playerDistanceMetres)
        {
            float clampedDistance = Math.Max(0f, playerDistanceMetres);
            float proximity = 1f - Clamp01(clampedDistance / ApproachGlowRangeMetres);
            float pulse = 0.5f + (0.5f * (float)Math.Sin(timeSeconds * 2.15f));

            float interiorAlpha = Lerp(0.38f, 0.72f, proximity) + (0.07f * pulse);
            float spillAlpha = Lerp(0.28f, 0.58f, proximity) + (0.06f * pulse);
            float haloAlpha = Lerp(0.22f, 0.46f, proximity) + (0.05f * pulse);
            float haloScale = Lerp(0.96f, 1.08f, proximity) + (0.03f * pulse);

            return new TrueExitDoorSample(
                openProgress: 0f,
                interiorGlowAlpha: Clamp01(interiorAlpha),
                thresholdSpillAlpha: Clamp01(spillAlpha),
                haloAlpha: Clamp01(haloAlpha),
                haloScale: haloScale,
                entryBloomAlpha: 0f,
                yunaEntryBlend: 0f,
                readyToTransition: false);
        }

        /// <summary>
        /// Avalia a sequencia de abertura/entrada na porta real antes de carregar o Toy Room.
        /// </summary>
        public static TrueExitDoorSample EvaluateDoorEntry(float elapsedSeconds)
        {
            float elapsed = Math.Max(0f, elapsedSeconds);
            float t = Clamp01(elapsed / DoorEntryDurationSeconds);
            float eased = SmoothStep(t);

            float interiorAlpha = Lerp(0.75f, 1.0f, eased);
            float spillAlpha = Lerp(0.60f, 0.96f, eased);
            float haloAlpha = Lerp(0.48f, 0.88f, eased);
            float haloScale = Lerp(1.08f, 1.42f, eased);
            float bloomT = Clamp01((t - 0.30f) / 0.70f);
            float entryBloomAlpha = SmoothStep(bloomT) * 0.88f;
            float yunaEntryBlend = SmoothStep(Clamp01(t / 0.75f));
            bool ready = elapsed >= DoorEntryDurationSeconds;

            return new TrueExitDoorSample(
                openProgress: eased,
                interiorGlowAlpha: interiorAlpha,
                thresholdSpillAlpha: spillAlpha,
                haloAlpha: haloAlpha,
                haloScale: haloScale,
                entryBloomAlpha: entryBloomAlpha,
                yunaEntryBlend: yunaEntryBlend,
                readyToTransition: ready);
        }

        private static float Clamp01(float value)
        {
            if (value <= 0f)
            {
                return 0f;
            }
            if (value >= 1f)
            {
                return 1f;
            }
            return value;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + ((b - a) * Clamp01(t));
        }

        private static float SmoothStep(float t)
        {
            float c = Clamp01(t);
            return c * c * (3f - (2f * c));
        }
    }
}
