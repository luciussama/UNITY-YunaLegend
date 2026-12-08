using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundFinalSprintChallenge
    {
        private readonly bool[] bumpedHurdles = new bool[PlaygroundCreativeCatalog.FinalHurdleStations.Length];
        private float springCooldown;

        public int SpringLaunches { get; private set; }
        public int HurdleBumps { get; private set; }

        public void Reset()
        {
            Array.Clear(bumpedHurdles, 0, bumpedHurdles.Length);
            springCooldown = 0f;
            SpringLaunches = 0;
            HurdleBumps = 0;
        }

        public float SupportHeight(float x, float footY)
        {
            float baseY = PlaygroundEpilogue.MatHeight;
            for (int i = 0; i < PlaygroundCreativeCatalog.FinalStepStations.Length; i++)
            {
                float top = baseY + PlaygroundCreativeCatalog.FinalStepHeights[i];
                if (Math.Abs(x - PlaygroundCreativeCatalog.FinalStepStations[i]) <= PlaygroundCreativeCatalog.FinalStepHalfWidth &&
                    footY >= top - 0.12f)
                    return top;
            }
            float moundTop = baseY + PlaygroundCreativeCatalog.FinalMoundHeight;
            if (Math.Abs(x - PlaygroundCreativeCatalog.FinalMoundCenter) <= PlaygroundCreativeCatalog.FinalMoundHalfWidth &&
                footY >= moundTop - 0.16f)
                return moundTop;
            return baseY;
        }

        public bool TryTriggerSpring(float x, bool grounded, float dt)
        {
            if (springCooldown > 0f) springCooldown = Math.Max(0f, springCooldown - dt);
            if (!grounded || springCooldown > 0f) return false;
            if (Math.Abs(x - PlaygroundCreativeCatalog.FinalSpringStation) > PlaygroundCreativeCatalog.FinalSpringHalfWidth)
                return false;
            springCooldown = 0.45f;
            SpringLaunches++;
            return true;
        }

        public bool TryBumpHurdle(float previousX, float x, float footHeight)
        {
            if (footHeight >= PlaygroundCreativeCatalog.FinalHurdleHeight - 0.08f) return false;
            for (int i = 0; i < PlaygroundCreativeCatalog.FinalHurdleStations.Length; i++)
            {
                if (bumpedHurdles[i]) continue;
                float station = PlaygroundCreativeCatalog.FinalHurdleStations[i];
                float left = station - PlaygroundCreativeCatalog.FinalHurdleHalfWidth;
                float right = station + PlaygroundCreativeCatalog.FinalHurdleHalfWidth;
                if (x >= left && previousX <= right)
                {
                    bumpedHurdles[i] = true;
                    HurdleBumps++;
                    return true;
                }
            }
            return false;
        }
    }
}
