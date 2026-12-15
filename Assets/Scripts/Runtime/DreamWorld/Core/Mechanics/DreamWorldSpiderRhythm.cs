namespace YunaLegend.DreamWorld.Core
{
    /// <summary>One readable opening, a tightening warning, then a quick silk withdrawal.</summary>
    public static class DreamWorldSpiderRhythm
    {
        public const float CycleSeconds = 9f;
        public const float DescentSeconds = 1.8f;
        public const float LowSeconds = 1.4f;
        public const float WarningSeconds = 0.3f;
        public const float RetractionSeconds = 0.65f;
        public const float RecommendedPhaseStep = -1f;
        public const float RetractionStart = DescentSeconds + LowSeconds;
        private const float ApproachReferenceY = -180f;
        private const float OffscreenTravelSeconds = 0.6f;

        public static float CycleTime(float time, float timeOffset = 0f)
        {
            float t = (time + timeOffset) % CycleSeconds;
            return t < 0f ? t + CycleSeconds : t;
        }

        public static DreamWorldSpiderState StateAt(float time, float timeOffset = 0f)
        {
            float t = CycleTime(time, timeOffset);
            if (t < DescentSeconds)
            {
                return DreamWorldSpiderState.Descending;
            }
            if (t < RetractionStart)
            {
                return DreamWorldSpiderState.Low;
            }
            return t < RetractionStart + RetractionSeconds
                ? DreamWorldSpiderState.Ascending : DreamWorldSpiderState.High;
        }

        public static float WarningAt(float time, float timeOffset = 0f)
        {
            float t = CycleTime(time, timeOffset);
            if (t < RetractionStart - WarningSeconds || t >= RetractionStart)
            {
                return 0f;
            }
            return DreamWorldMath.Clamp01((t - (RetractionStart - WarningSeconds)) / WarningSeconds);
        }

        public static float YAt(float time, float timeOffset = 0f)
        {
            float t = CycleTime(time, timeOffset);
            switch (StateAt(time, timeOffset))
            {
                case DreamWorldSpiderState.Descending:
                    return TravelY(t);
                case DreamWorldSpiderState.Low:
                    return DreamWorldConfig.SpiderLowY;
                case DreamWorldSpiderState.Ascending:
                    return TravelY(DescentSeconds * (1f - (t - RetractionStart) / RetractionSeconds));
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
