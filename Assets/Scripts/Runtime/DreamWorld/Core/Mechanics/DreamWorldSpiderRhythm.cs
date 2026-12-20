namespace YunaLegend.DreamWorld.Core
{
    /// <summary>One readable opening, a tightening warning, then a quick silk withdrawal.</summary>
    public static class DreamWorldSpiderRhythm
    {
        public const float CycleSeconds = 9f;
        public const float DescentSeconds = 1.8f;
        public const float LowSeconds = 1.4f;
        // Balanceamento 2026-12-20: no Easy a janela de seda cresce 1,2s por ciclo (Low mais longo).
        public const float EasySilkBonusSeconds = 1.2f;
        public const float WarningSeconds = 0.3f;
        public const float RetractionSeconds = 0.65f;
        public const float RecommendedPhaseStep = -1f;
        public const float RetractionStart = DescentSeconds + LowSeconds;
        private const float ApproachReferenceY = -180f;
        private const float OffscreenTravelSeconds = 0.6f;

        public static float LowSecondsFor(bool easyMode) => easyMode ? LowSeconds + EasySilkBonusSeconds : LowSeconds;

        public static float CycleSecondsFor(bool easyMode) => easyMode ? CycleSeconds + EasySilkBonusSeconds : CycleSeconds;

        public static float RetractionStartFor(bool easyMode) => DescentSeconds + LowSecondsFor(easyMode);

        /// <summary>Tempo por ciclo com seda alcancavel (descida + baixo + retracao).</summary>
        public static float SilkWindowSeconds(bool easyMode) => RetractionStartFor(easyMode) + RetractionSeconds;

        public static float CycleTime(float time, float timeOffset = 0f) => CycleTime(time, timeOffset, false);

        public static float CycleTime(float time, float timeOffset, bool easyMode)
        {
            float cycle = CycleSecondsFor(easyMode);
            float t = (time + timeOffset) % cycle;
            return t < 0f ? t + cycle : t;
        }

        public static DreamWorldSpiderState StateAt(float time, float timeOffset = 0f) => StateAt(time, timeOffset, false);

        public static DreamWorldSpiderState StateAt(float time, float timeOffset, bool easyMode)
        {
            float t = CycleTime(time, timeOffset, easyMode);
            if (t < DescentSeconds)
            {
                return DreamWorldSpiderState.Descending;
            }
            if (t < RetractionStartFor(easyMode))
            {
                return DreamWorldSpiderState.Low;
            }
            return t < RetractionStartFor(easyMode) + RetractionSeconds
                ? DreamWorldSpiderState.Ascending : DreamWorldSpiderState.High;
        }

        public static float WarningAt(float time, float timeOffset = 0f) => WarningAt(time, timeOffset, false);

        public static float WarningAt(float time, float timeOffset, bool easyMode)
        {
            float t = CycleTime(time, timeOffset, easyMode);
            float retractionStart = RetractionStartFor(easyMode);
            if (t < retractionStart - WarningSeconds || t >= retractionStart)
            {
                return 0f;
            }
            return DreamWorldMath.Clamp01((t - (retractionStart - WarningSeconds)) / WarningSeconds);
        }

        public static float YAt(float time, float timeOffset = 0f) => YAt(time, timeOffset, false);

        public static float YAt(float time, float timeOffset, bool easyMode)
        {
            float t = CycleTime(time, timeOffset, easyMode);
            switch (StateAt(time, timeOffset, easyMode))
            {
                case DreamWorldSpiderState.Descending:
                    return TravelY(t);
                case DreamWorldSpiderState.Low:
                    return DreamWorldConfig.SpiderLowY;
                case DreamWorldSpiderState.Ascending:
                    return TravelY(DescentSeconds * (1f - (t - RetractionStartFor(easyMode)) / RetractionSeconds));
                default:
                    return DreamWorldConfig.SpiderHighY;
            }
        }

        private static float TravelY(float elapsed)
        {
            float visibleY = DreamWorldMath.Lerp(ApproachReferenceY, DreamWorldConfig.SpiderLowY, elapsed / DescentSeconds);
            float hiddenWeight = 1f - DreamWorldMath.Clamp01(elapsed / OffscreenTravelSeconds);
            return visibleY + (DreamWorldConfig.SpiderHighY - ApproachReferenceY) * hiddenWeight * hiddenWeight;
        }
    }
}
