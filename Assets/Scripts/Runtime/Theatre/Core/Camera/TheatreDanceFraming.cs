using System;
namespace YunaLegend.Theatre.Core
{
    public static class TheatreDanceFraming
    {
        public static float OrthoSize(float aspect) => Math.Max(4.8f, 3.9f / Math.Max(0.1f, aspect));
        public static float LaneX(int lane) => lane < 2 ? 0.10f + lane * 0.20f : 0.70f + (lane - 2) * 0.20f;
        public static float Approach(double noteTime, double musicTime) => (float)((noteTime - musicTime) / 2.0);
    }
}
