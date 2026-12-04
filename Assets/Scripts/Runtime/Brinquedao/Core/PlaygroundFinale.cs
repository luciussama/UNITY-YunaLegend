using System;

namespace YunaLegend.Brinquedao.Core
{
    public enum FinaleMotion { BackLaunch, DescendingWalls, BallLaunch, Tube, Ricochet, BalloonFlight }

    public static class PlaygroundFinale
    {
        public const float Start = 692f;
        public const float LowerTrampoline = 755f;
        public const float TubeStart = 790f;
        public const float TubeEnd = 813f;
        public const float FlightStart = 850f;
        public const float PoolStart = 913f;
        public const float PoolHeight = 3f;
        public const float Finish = PoolStart + 26f;

        public static readonly float[] DescendingContacts = { 716f, 722f, 731f, 735f, 743f };
        public static readonly float[] RicochetContacts = { 813f, 819f, 824f, 831f, 835f, 844f };

        private readonly struct Beat
        {
            public readonly float Station, X, Y, Z, Speed, Arc;
            public Beat(float station, float x, float y, float z, float speed, float arc = 0f)
            {
                Station = station; X = x; Y = y; Z = z; Speed = speed; Arc = arc;
            }
        }

        private static readonly Beat[] Beats =
        {
            new Beat(Start, Start, 9f, 0f, 11.5f, 26f),
            new Beat(716f, 654f, 35f, -2f, 39f, 0.8f),
            new Beat(722f, 674f, 32.5f, 4f, 34f, 0.9f),
            new Beat(731f, 664f, 28.5f, -5f, 47f, 0.6f),
            new Beat(735f, 676f, 26f, 3f, 35f, 1.2f),
            new Beat(743f, 668f, 21f, -4f, 41f, 0.5f),
            new Beat(LowerTrampoline, 686f, 12f, 0f, 29f, 12f),
            new Beat(TubeStart, 740f, 42f, -3f, 39f),
            new Beat(TubeEnd, 776f, 23f, -3f, 43f, 2f),
            new Beat(819f, 787f, 20f, 4f, 37f, 1.4f),
            new Beat(824f, 779f, 29f, -6f, 49f, 2.1f),
            new Beat(831f, 801f, 21f, 4f, 38f, 0.7f),
            new Beat(835f, 795f, 23f, -5f, 47f, 0.9f),
            new Beat(844f, 820f, 16f, 3f, 38f),
            new Beat(FlightStart, 834f, 9f, 0f, 34f),
            new Beat(PoolStart, PoolStart, PoolHeight, 0f, 7f)
        };

        public static FinaleMotion Motion(float x)
        {
            if (x < DescendingContacts[0]) return FinaleMotion.BackLaunch;
            if (x < LowerTrampoline) return FinaleMotion.DescendingWalls;
            if (x < TubeStart) return FinaleMotion.BallLaunch;
            if (x < TubeEnd) return FinaleMotion.Tube;
            if (x < FlightStart) return FinaleMotion.Ricochet;
            return FinaleMotion.BalloonFlight;
        }

        public static int Segment(float x)
        {
            for (int i = 1; i < Beats.Length; i++)
                if (x < Beats[i].Station) return i - 1;
            return Beats.Length - 2;
        }

        private static float Fraction(float x, int segment) =>
            Math.Max(0f, Math.Min(1f, (x - Beats[segment].Station) /
                (Beats[segment + 1].Station - Beats[segment].Station)));

        public static float Phase(float x) => Fraction(x, Segment(x));
        public static float RideSpeed(float x)
        {
            if (x >= FlightStart && x < PoolStart)
            {
                float t = Phase(x);
                return 14f + 20f * (float)Math.Pow(Math.Abs(t * 2f - 1f), 2f);
            }
            return Beats[Segment(x)].Speed;
        }

        public static float Height(float x)
        {
            if (x >= PoolStart) return PoolHeight;
            int i = Segment(x);
            float t = Fraction(x, i);
            if (Motion(x) == FinaleMotion.BalloonFlight)
            {
                const float apex = 70f;
                const float crest = 0.64f;
                if (t < crest)
                {
                    float rise = 1f - t / crest;
                    return apex - (apex - Beats[i].Y) * rise * rise;
                }
                float fall = (t - crest) / (1f - crest);
                return apex - (apex - PoolHeight) * fall * fall;
            }
            return Beats[i].Y + (Beats[i + 1].Y - Beats[i].Y) * t + 4f * Beats[i].Arc * t * (1f - t);
        }

        public static float Depth(float x)
        {
            if (x >= PoolStart) return 0f;
            int i = Segment(x);
            float t = Fraction(x, i);
            float baseDepth = Beats[i].Z + (Beats[i + 1].Z - Beats[i].Z) * t * t * (3f - 2f * t);
            if (!HasWind(x)) return baseDepth;
            return baseDepth + 2.1f * (float)(Math.Sin(t * Math.PI) * Math.Sin(t * Math.PI * 2.4f));
        }

        public static float WorldX(float x)
        {
            if (x >= PoolStart) return x;
            int i = Segment(x);
            float t = Fraction(x, i);
            return Beats[i].X + (Beats[i + 1].X - Beats[i].X) * t;
        }

        public static bool HasWind(float x) =>
            x >= Start && x < DescendingContacts[0] || x >= FlightStart && x < PoolStart;

        public static float Closeup(float x)
        {
            if (!HasWind(x)) return 0f;
            float phase = Phase(x);
            return Math.Min(1f, Math.Min(phase / 0.19f, (1f - phase) / 0.18f));
        }
    }
}
