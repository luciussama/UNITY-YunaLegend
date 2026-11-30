using System;

namespace YunaLegend.DreamForestEntrance.Core
{
    /// <summary>Screen-space typography and paper insets, independent of the painting raster.</summary>
    public readonly struct EntranceDialogueLayout
    {
        public readonly float Scale;
        public readonly float Width;
        public readonly float Padding;
        public readonly float Gap;
        public readonly int SpeakerSize;
        public readonly int BodySize;
        public readonly float Top;

        public EntranceDialogueLayout(float width, float height, bool mobile)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            Scale = mobile ? Math.Max(1f, Math.Min(width, height) / 390f) : Math.Max(1f, height / 720f);
            Width = Math.Min((mobile ? 296f : 680f) * Scale, width - 24f * Scale);
            // Fourteen units protect the existing floral border; content padding follows the shared contract.
            Padding = (14f + (mobile ? 6f : 12f)) * Scale;
            Gap = (mobile ? 2f : 5f) * Scale;
            SpeakerSize = (int)Math.Ceiling((mobile ? 14f : 16f) * Scale);
            BodySize = (int)Math.Ceiling((mobile ? 14f : 18f) * Scale);
            Top = 68f * Scale;
        }

        public float ContentWidth => Math.Max(1f, Width - Padding * 2f - 24f * Scale);

        public float Height(float speakerHeight, float bodyHeight)
        {
            return Padding * 2f + Math.Max(0f, speakerHeight) + Gap + Math.Max(0f, bodyHeight);
        }
    }
}
