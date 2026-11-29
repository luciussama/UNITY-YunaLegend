using System;

namespace YunaLegend.Presentation
{
    /// <summary>
    /// Pure typography normalization and non-occlusion guard policy for dialogue balloons and subtitles
    /// across Desktop and Mobile viewports. Guarantees standardized font sizes without ever enlarging
    /// dialogue containers to cover gameplay or scenery.
    /// </summary>
    public static class DialogueTypographyPolicy
    {
        public const float MobileSpeakerLogicalPx = 12.0f;
        public const float MobileBodyLogicalPx = 13.0f;
        public const float MobileButtonLogicalPx = 12.5f;
        public const float MobileMinBodyLogicalPx = 10.0f;
        public const float MobileLineSpacing = 1.08f;
        public const float SafeLineHeightMultiplier = 1.38f;
        public const float MobileSpeakerBodyGapLogicalPx = 6.0f;

        public const float MobileMaxBalloonWidthLogicalPx = 276f;
        public const float MobilePortraitMaxHeightFraction = 0.26f;
        public const float MobileLandscapeMaxHeightFraction = 0.32f;

        public const int DesktopSpeakerMinPx = 14;
        public const int DesktopSpeakerMaxPx = 17;
        public const int DesktopBodyMinPx = 14;
        public const int DesktopBodyMaxPx = 18;

        /// <summary>
        /// Estimates wrapped line count conservatively (counting explicit newlines and average Lato glyph width)
        /// so text height is never underestimated even if Unity's layout TextGenerator hasn't refreshed yet.
        /// </summary>
        public static int EstimateWrappedLineCount(string text, float fontSizeUnits, float maxWidthUnits)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            float avgCharWidth = Math.Max(1f, fontSizeUnits * 0.56f);
            int charsPerLine = Math.Max(8, (int)Math.Floor(Math.Max(avgCharWidth, maxWidthUnits) / avgCharWidth));
            int totalLines = 0;
            string[] paragraphs = text.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                int len = paragraphs[p].TrimEnd('\r').Length;
                totalLines += Math.Max(1, (int)Math.Ceiling(len / (double)charsPerLine));
            }

            return Math.Max(1, totalLines);
        }

        /// <summary>
        /// Guaranteed minimum vertical height for <paramref name="lineCount"/> lines of Lato text
        /// so adjacent text blocks (Speaker above Body) never overlap.
        /// </summary>
        public static float ComputeMinimumTextHeight(int lineCount, float fontSizeUnits, float lineSpacing)
        {
            if (lineCount <= 0)
            {
                return 0f;
            }

            float singleLine = fontSizeUnits * SafeLineHeightMultiplier;
            float spacing = Math.Max(1f, lineSpacing);
            return singleLine + Math.Max(0, lineCount - 1) * (singleLine * spacing);
        }

        public static float ComputeMobileMaxBalloonWidth(float logicalWidth)
        {
            float available = Math.Max(120f, logicalWidth - 20f);
            return Math.Min(MobileMaxBalloonWidthLogicalPx, available);
        }

        public static float ComputeMobileMaxBalloonHeight(float logicalWidth, float logicalHeight)
        {
            bool isLandscape = logicalWidth > logicalHeight;
            float fraction = isLandscape ? MobileLandscapeMaxHeightFraction : MobilePortraitMaxHeightFraction;
            return Math.Max(64f, logicalHeight * fraction);
        }

        public static float ComputeMobileBaseLogicalSize(bool isSpeaker)
        {
            return isSpeaker ? MobileSpeakerLogicalPx : MobileBodyLogicalPx;
        }

        /// <summary>
        /// Steps down logical font size when a long subtitle would otherwise inflate the dialogue box
        /// beyond the non-occlusion height cap. Never increases size above <paramref name="preferredLogicalPx"/>.
        /// </summary>
        public static float ComputeFittedMobileLogicalSize(
            float preferredLogicalPx,
            float measuredBalloonHeightLogicalPx,
            float maxAllowedBalloonHeightLogicalPx)
        {
            if (measuredBalloonHeightLogicalPx <= 0.01f
                || maxAllowedBalloonHeightLogicalPx <= 0.01f
                || measuredBalloonHeightLogicalPx <= maxAllowedBalloonHeightLogicalPx)
            {
                return preferredLogicalPx;
            }

            float ratio = maxAllowedBalloonHeightLogicalPx / measuredBalloonHeightLogicalPx;
            float scale = (float)Math.Sqrt(Math.Max(0.25f, ratio));
            float fitted = preferredLogicalPx * scale;
            if (fitted < MobileMinBodyLogicalPx)
            {
                return MobileMinBodyLogicalPx;
            }

            return fitted > preferredLogicalPx ? preferredLogicalPx : fitted;
        }

        public static int NormalizeDesktopFontSize(bool isSpeaker, int currentSize)
        {
            if (isSpeaker)
            {
                if (currentSize <= 0) return 16;
                if (currentSize < DesktopSpeakerMinPx) return DesktopSpeakerMinPx;
                if (currentSize > DesktopSpeakerMaxPx) return DesktopSpeakerMaxPx;
                return currentSize;
            }

            if (currentSize <= 0) return 18;
            if (currentSize < DesktopBodyMinPx) return DesktopBodyMinPx;
            if (currentSize > DesktopBodyMaxPx) return DesktopBodyMaxPx;
            return currentSize;
        }
    }
}
