using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundEpilogue
    {
        public const float Start = PlaygroundFinale.Finish;
        public const float FirstTower = 962f;
        public const float FirstBridgeStart = 969f;
        public const float FirstBridgeEnd = 989f;
        public const float SecondLaunch = 995f;
        public const float SecondTower = 1019f;
        public const float SecondBridgeStart = 1026f;
        public const float SecondBridgeEnd = 1057f;
        public const float DropStart = 1064f;
        public const float MatStart = 1091f;
        public const float MatEnd = 1131f;
        public const float RunoutStart = PlaygroundCreativeCatalog.End;
        public const float Rest = 1650f;
        public const float Finished = Rest + 1f;
        public const float FirstHeight = 17f;
        public const float SecondHeight = 25f;
        public const float MatHeight = 2.2f;

        public static readonly float[] FishStations = { 980f, 1035f, 1048f };

        public static bool IsFlight(float x) => x < FirstTower || x >= SecondLaunch && x < SecondTower
            || x >= DropStart && x < MatStart;

        public static float Height(float x)
        {
            if (x < FirstTower) return Arc(x, Start, FirstTower, PlaygroundFinale.PoolHeight, FirstHeight, 6f);
            if (x < SecondLaunch) return FirstHeight;
            if (x < SecondTower) return Arc(x, SecondLaunch, SecondTower, FirstHeight, SecondHeight, 7f);
            if (x < DropStart) return SecondHeight;
            if (x < MatStart)
            {
                float t = (x - DropStart) / (MatStart - DropStart);
                return SecondHeight + (MatHeight - SecondHeight) * t * t;
            }
            return MatHeight;
        }

        public static float FishHeight(int index, float time)
        {
            float cycle = time * (0.79f + index * 0.10f) + index * 0.42f;
            float t = cycle - (float)Math.Floor(cycle);
            float hop = 4f * t * (1f - t);
            return Height(FishStations[index]) - 4.5f + 4.34f * hop;
        }

        private static float Arc(float x, float start, float end, float from, float to, float lift)
        {
            float t = (x - start) / (end - start);
            return from + (to - from) * t + 4f * lift * t * (1f - t);
        }
    }

    public sealed class PlaygroundMatBall
    {
        private readonly float origin;
        private float vx;
        private float vy;
        public float X { get; private set; }
        public float Height { get; private set; }

        public PlaygroundMatBall(float origin)
        {
            this.origin = origin;
            Reset();
        }

        public void Reset()
        {
            X = origin;
            Height = 0f;
            vx = vy = 0f;
        }

        public void Tick(float playerX, float playerHeight, float dt)
        {
            if (playerX >= X - 1.35f && playerX <= X + 0.35f &&
                playerHeight - PlaygroundEpilogue.MatHeight < 1.15f && Height <= 0.14f && vy <= 0f)
            {
                vx = 5.0f + origin % 3f;
                vy = 4.8f + origin % 2f;
            }

            X += vx * dt;
            Height += vy * dt;
            vy -= 17f * dt;
            if (Height > 0f) return;
            Height = 0f;
            vy = vy < -1.25f ? -vy * 0.46f : 0f;
            vx *= 1f - Math.Min(1f, dt * 10f);
        }
    }
}
