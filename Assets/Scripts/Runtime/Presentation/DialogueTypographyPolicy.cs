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
        public const float MobileSpeakerLogicalPx = 12.5f;
        public const float MobileBodyLogicalPx = 13.5f;
        public const float MobileButtonLogicalPx = 13.0f;
        public const float MobileMinBodyLogicalPx = 10.5f;
        public const float MobileLineSpacing = 1.06f;

        public const float MobileMaxBalloonWidthLogicalPx = 272f;
        public const float MobilePortraitMaxHeightFraction = 0.24f;
        public const float MobileLandscapeMaxHeightFraction = 0.30f;

        public const int DesktopSpeakerMinPx = 15;
        public const int DesktopSpeakerMaxPx = 18;
        public const int DesktopBodyMinPx = 16;
        public const int DesktopBodyMaxPx = 20;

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
