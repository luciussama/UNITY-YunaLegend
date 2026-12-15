using System;

namespace YunaLegend.Dialogue.Core
{
    /// <summary>The sole visual contract for dialogue and narration, in logical screen pixels.</summary>
    public static class DialoguePresentationContract
    {
        public const float MinimumFontSize = 14f;
        public const float DesktopBodySize = 18f;
        public const float MobileBodySize = 16f;
        public const float DesktopSpeakerSize = 16f;
        public const float MobileSpeakerSize = 14f;
        public const float Padding = 14f;
        public const float CornerRadius = 12f;
        public const float SpeakerGap = 5f;
        public const float CueSize = 18f;
        public const float CueClearance = 26f;
        public const float LineSpacing = 1.08f;
        public const float StackGap = 8f;

        public static float Width(float logicalWidth, bool mobile)
        {
            return Math.Max(1f, Math.Min(mobile ? 440f : 640f, logicalWidth - 24f));
        }

        public static bool CenterBody(DialoguePresentationRole role, bool hasHeader)
        {
            return role == DialoguePresentationRole.PoeticNarration && !hasHeader;
        }

        public static float TextScale(float logicalSize, float canvasUnit, int rasterFontSize)
        {
            return logicalSize * canvasUnit / Math.Max(1, rasterFontSize);
        }

        public static float BodySize(bool mobile)
        {
            return mobile ? MobileBodySize : DesktopBodySize;
        }

        public static float SpeakerSize(bool mobile)
        {
            return mobile ? MobileSpeakerSize : DesktopSpeakerSize;
        }

        public static float TopInset(bool mobile, bool landscape)
        {
            return 64f;
        }

        public static float Height(float speakerHeight, float bodyHeight)
        {
            float speaker = Math.Max(0f, speakerHeight);
            float body = Math.Max(0f, bodyHeight);
            float gap = speaker > 0f && body > 0f ? SpeakerGap : 0f;
            return Padding * 2f + speaker + gap + body;
        }
    }
}
