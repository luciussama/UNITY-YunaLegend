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
        /// <summary>
        /// Absolute project-wide floor: NO dialogue, subtitle, or UI text may ever render smaller than 14 logical px.
        /// </summary>
        public const float AbsoluteMinLogicalPx = YunaLegend.Dialogue.Core.DialoguePresentationContract.MinimumFontSize;

        public const float MobileSpeakerLogicalPx = 14.0f;
        public const float MobileBodyLogicalPx = 15.0f;
        public const float MobileButtonLogicalPx = 14.0f;
        public const float MobileMinBodyLogicalPx = AbsoluteMinLogicalPx;
        public const float MobileLineSpacing = 1.08f;
        public const float SafeLineHeightMultiplier = 1.38f;
        public const float MobileSpeakerBodyGapLogicalPx = 6.0f;

        public const float MobileMaxBalloonWidthLogicalPx = 296f;
        public const float MobilePortraitMaxHeightFraction = 0.28f;
        public const float MobileLandscapeMaxHeightFraction = 0.34f;

        public const int DesktopSpeakerMinPx = 15;
        public const int DesktopSpeakerMaxPx = 20;
        public const int DesktopBodyMinPx = 16;
        public const int DesktopBodyMaxPx = 22;
        public const float DesktopReferenceHeight = 720f;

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

        public static float ComputeDesktopCanvasScale(float canvasHeight)
        {
            if (canvasHeight <= 1f)
            {
                return 1f;
            }

            float ratio = canvasHeight / DesktopReferenceHeight;
            if (ratio < 1f) return 1f;
            if (ratio > 2.5f) return 2.5f;
            return ratio;
        }

        public static int ComputeDesktopMinimumFontSize(float canvasHeight)
        {
            float scale = ComputeDesktopCanvasScale(canvasHeight);
            return (int)Math.Ceiling(AbsoluteMinLogicalPx * scale);
        }

        public static int NormalizeDesktopFontSize(bool isSpeaker, int currentSize, float canvasHeight = DesktopReferenceHeight)
        {
            float scale = ComputeDesktopCanvasScale(canvasHeight);
            int minPx = (int)Math.Ceiling((isSpeaker ? DesktopSpeakerMinPx : DesktopBodyMinPx) * scale);
            int maxPx = (int)Math.Ceiling((isSpeaker ? DesktopSpeakerMaxPx : DesktopBodyMaxPx) * scale);
            int absoluteMin = ComputeDesktopMinimumFontSize(canvasHeight);
            if (minPx < absoluteMin)
            {
                minPx = absoluteMin;
            }

            if (currentSize <= 0)
            {
                return (int)Math.Round((isSpeaker ? 16f : 18f) * scale);
            }

            if (currentSize < minPx) return minPx;
            if (currentSize > maxPx) return maxPx;
            return currentSize;
        }

        /// <summary>
        /// Computes the exact panel height required to contain all rendered text without overflow
        /// and without inflating above what is strictly needed.
        /// </summary>
        public static float ComputeExactPanelHeight(
            float basePanelHeight,
            float contentBottomOffsetFromTop,
            float bottomPadding,
            float maxPanelHeight)
        {
            float safeBase = Math.Max(0f, basePanelHeight);
            float required = Math.Max(0f, contentBottomOffsetFromTop) + Math.Max(0f, bottomPadding);
            float target = Math.Max(safeBase, required);
            if (maxPanelHeight > 0f && target > maxPanelHeight)
            {
                return maxPanelHeight;
            }

            return target;
        }
    }
}
