using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundMobileCameraFraming
    {
        public static float HalfHeight(float aspect) => Math.Max(5.1f, 5.7f / Math.Max(0.35f, aspect));
        public static float EchoLeapAnchorY(float feetY) =>
            PlaygroundEpilogue.MatHeight + Math.Max(0f, feetY - PlaygroundEpilogue.MatHeight) * 0.56f + 2.4f;

        public static float EchoLeapHalfHeight(float feetY, float aspect) =>
            Math.Max(Math.Max(6.4f, 5.7f / Math.Max(0.35f, aspect)),
                Math.Max(0f, feetY - PlaygroundEpilogue.MatHeight) * 0.56f + 6.2f);

        public static float CrestFocus(float progress)
        {
            float weight = Math.Max(0f, 1f - Math.Abs(progress - PlaygroundCourse.MegaArcTop) / 13f);
            return weight * weight * (3f - 2f * weight);
        }

        public static float Blend(float dt) => 1f - (float)Math.Exp(-7.5f * dt);
    }
}
