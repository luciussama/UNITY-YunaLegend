using System;

namespace YunaLegend.Brinquedao.Core
{
    public readonly struct PlaygroundSpeedFeetSample
    {
        public readonly float X;
        public readonly float Y;
        public readonly float TangentX;
        public readonly float TangentY;

        public PlaygroundSpeedFeetSample(float x, float y, float tangentX, float tangentY)
        {
            X = x;
            Y = y;
            TangentX = tangentX;
            TangentY = tangentY;
        }
    }

    // A distance-driven graphic accent. It never changes physics or replaces the articulated gait.
    public static class PlaygroundSpeedFeet
    {
        public const float StartSpeed = 10f;
        public const float FullSpeed = 21f;
        public const float DistancePerCycle = 5.2f;
        public const float HalfWidth = 0.35f;
        public const float CenterY = 0.18f;
        public const float HalfHeight = 0.14f;

        public static float Weight(float speed, bool grounded, bool traversal, bool lost)
        {
            if (!grounded || !traversal || lost) return 0f;
            float t = Math.Max(0f, Math.Min(1f, (Math.Abs(speed) - StartSpeed) / (FullSpeed - StartSpeed)));
            return t * t * (3f - 2f * t);
        }

        public static float Phase(float signedDistance)
        {
            float cycles = signedDistance / DistancePerCycle;
            return cycles - (float)Math.Floor(cycles);
        }

        public static PlaygroundSpeedFeetSample Sample(float phase, int facing)
        {
            double angle = phase * Math.PI * 2;
            float dir = facing < 0 ? -1f : 1f;
            float dx = dir * HalfWidth * (float)Math.Cos(angle);
            float dy = HalfHeight * 2f * (float)Math.Cos(angle * 2);
            float length = Math.Max(0.0001f, (float)Math.Sqrt(dx * dx + dy * dy));
            return new PlaygroundSpeedFeetSample(dir * HalfWidth * (float)Math.Sin(angle),
                CenterY + HalfHeight * (float)Math.Sin(angle * 2), dx / length, dy / length);
        }
    }
}
