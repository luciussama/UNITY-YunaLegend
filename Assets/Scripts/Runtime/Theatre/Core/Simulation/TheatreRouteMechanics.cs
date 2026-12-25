using System;

namespace YunaLegend.Theatre.Core
{
    public static class TheatreRouteMechanics
    {
        public static bool IsRunDestination(int index)
        {
            return index >= 90 && index <= 107;
        }

        public static string ActionLabelFor(int currentIndex)
        {
            return currentIndex >= 89 && currentIndex <= 106 ? "ANDAR" : "PULAR";
        }

        public static float RunBob(float progress)
        {
            return (float)(Math.Abs(Math.Sin(progress * 2.0 * Math.PI)) * 0.06);
        }
    }
}
