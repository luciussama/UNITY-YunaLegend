using System;

namespace YunaLegend.Dialogue.Core
{
    /// <summary>Single project-wide reading and advance policy. Every spoken card auto-advances; a fresh command can shorten it.</summary>
    public static class DialogueCommandContract
    {
        public const float CharactersPerSecond = 14f;
        public const float MinimumReadingSeconds = 2.5f;
        public const float InitialReadingSeconds = 0.65f;
        public const float SentencePauseSeconds = 0.16f;
        public const float MinimumAdvanceSeconds = 0.2f;
        public const float MinimumPulseIntervalSeconds = 0.12f;
        public const float MaximumPointerTravelFraction = 0.035f;

        public static float ReadingSeconds(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0f;
            }
            int visible = 0;
            int pauses = 0;
            bool tag = false;
            foreach (char character in text)
            {
                if (character == '<')
                {
                    tag = true;
                    continue;
                }
                if (character == '>' && tag)
                {
                    tag = false;
                    continue;
                }
                if (tag)
                {
                    continue;
                }
                visible++;
                if (character == '.' || character == '!' || character == '?' || character == '\n')
                {
                    pauses++;
                }
            }
            return Math.Max(MinimumReadingSeconds,
                InitialReadingSeconds + visible / CharactersPerSecond + pauses * SentencePauseSeconds);
        }
    }
}
