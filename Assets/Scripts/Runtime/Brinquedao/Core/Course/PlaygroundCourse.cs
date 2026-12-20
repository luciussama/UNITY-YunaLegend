using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundCourse
    {
        public const float SlideEntry = 22f;
        public const float BridgeStart = 44f;
        public const float Launch = 95f;
        public const float CastleStart = 138f;
        public const float CastleHeight = 25f;
        public const float SlidesStart = 152f;
        public const int LoopCount = 3;
        private const float LoopSpan = 15f;
        private const float LoopRadius = 4.7f;
        public const float LoopsEnd = SlidesStart + LoopCount * LoopSpan;
        private const float LoopsExitHeight = 18f;
        public const float PoolStart = 278f;
        public const float PoolEnd = 314f;
        public const float MegaArcStart = 329f;
        public const float MegaArcEnd = 361f;
        public const float MegaArcTop = (MegaArcStart + MegaArcEnd) / 2f;
        public const float MegaRadius = 22f;
        public const float MegaCenterX = 346f;
        public const float SideBounceStart = 374f;
        public const float LoopTubeStart = 419f;
        public const float SprintStart = 469f;
        public const float FastTubeStart = 562f;
        public const float BreakawayStart = 615f;
        public const float End = PlaygroundEpilogue.Finished;
        public const float BreakawaySpan = 20f;
        // Balanceamento 2026-12-20 (auditoria item 5): ponte Breakaway 1,60 s no
        // Normal e 2,2 s no Easy (toggle global YunaLegend.EasyMode).
        public const float BreakawayTimeNormal = 1.60f;
        public const float BreakawayTimeEasy = 2.2f;
        public const float BreakawayTime = BreakawayTimeNormal;
        public static float BreakawayTimeFor(bool easyMode) => easyMode ? BreakawayTimeEasy : BreakawayTimeNormal;
        public const float BreakawayRunSpeed = 24f;
        public const float BreakawayJumpLead = 6.5f;
        public const float SprintHeight = 13f;
        private const float SprintDepth = -26f;
        public const float BreakawayHeight = 9f;
        public static readonly float[] Triangles = { 500f, 526f, 550f };
        public static readonly float[] BreakawayBridges = { 615f, 642f, 669f };
        public const float TriangleHalfWidth = 0.62f;
        public const float TriangleHeight = 0.46f;
        private const float SlideLength = PoolStart - LoopsEnd;
        public static readonly float[] Cannons = { 53f, 64f, 79f, 89f };

        public static PlaygroundSection Section(float x)
        {
            if (x < BridgeStart) return PlaygroundSection.Spiral;
            if (x < Launch) return PlaygroundSection.Bridges;
            if (x < CastleStart) return PlaygroundSection.Trampolines;
            if (x < SlidesStart) return PlaygroundSection.Castle;
            if (x < PoolStart) return PlaygroundSection.Slides;
            if (x < PoolEnd) return PlaygroundSection.BallPit;
            if (x < SideBounceStart) return PlaygroundSection.MegaLoop;
            if (x < LoopTubeStart) return PlaygroundSection.SideBounces;
            if (x < SprintStart) return PlaygroundSection.LoopTube;
            if (x < FastTubeStart) return PlaygroundSection.Sprint;
            if (x < BreakawayStart) return PlaygroundSection.FastTube;
            if (x < PlaygroundFinale.Start) return PlaygroundSection.Breakaway;
            if (x < PlaygroundFinale.PoolStart) return PlaygroundSection.Finale;
            if (x < PlaygroundEpilogue.Start) return PlaygroundSection.FinishPool;
            if (x >= PlaygroundCreativeCatalog.Start && x < PlaygroundCreativeCatalog.End) return PlaygroundSection.Creative;
            return x < End ? PlaygroundSection.Epilogue : PlaygroundSection.Finished;
        }

        public static float Height(float x)
        {
            const float runoutStart = BridgeStart - 8f;
            if (x < runoutStart) return 28f - 0.5f * x;
            if (x < BridgeStart)
            {
                float t = (x - runoutStart) / (BridgeStart - runoutStart);
                return 6f + 4f * (1f - t) * (1f - t * t);
            }
            if (x < Launch) return 6f - Math.Max(0f, x - 90f) * 0.44f;
            if (x < CastleStart) return 3.8f + (CastleHeight - 3.8f) * ((x - Launch) / (CastleStart - Launch));
            if (x < SlidesStart) return CastleHeight;
            if (x < LoopsEnd)
            {
                float progress = (x - SlidesStart) / (LoopsEnd - SlidesStart);
                return CastleHeight + (LoopsExitHeight - CastleHeight) * progress + LoopRadius * (1f - Cos(LoopAngle(x)));
            }
            if (x < PoolStart)
            {
                float u = (x - LoopsEnd) / SlideLength;
                return LoopsExitHeight * (1f - u) + 1.55f * Sin(u * Math.PI * 6) * Sin(u * Math.PI);
            }
            if (x < PoolEnd) return 0f;
            if (x < MegaArcStart)
            {
                float t = (x - PoolEnd) / (MegaArcStart - PoolEnd);
                return 3f * Smooth(t);
            }
            if (x < MegaArcEnd) return 3f + MegaRadius * (1f - Cos(MegaAngle(x)));
            if (x < SideBounceStart) return 3f;
            if (x < LoopTubeStart)
            {
                float q = (x - SideBounceStart) / 15f;
                int leg = (int)q;
                float t = q - leg;
                return 3f + (leg + t) * ((SprintHeight - 3f) / 3f) + 14f * t * (1f - t);
            }
            if (x < SprintStart) return SprintHeight + 7f * (1f - Cos(TubeAngle(x)));
            if (x < FastTubeStart) return SprintHeight;
            if (x < BreakawayStart)
            {
                float t = (x - FastTubeStart) / (BreakawayStart - FastTubeStart);
                return SprintHeight + (BreakawayHeight - SprintHeight) * Smooth(t);
            }
            if (x < PlaygroundFinale.Start) return BreakawayHeight;
            return x < PlaygroundEpilogue.Start ? PlaygroundFinale.Height(x) : PlaygroundEpilogue.Height(x);
        }

        public static bool InLoops(float x) => (x >= SlidesStart && x < LoopsEnd)
            || (x >= MegaArcStart && x < MegaArcEnd) || (x >= LoopTubeStart && x < SprintStart);

        public static float Depth(float x)
        {
            if (x >= PlaygroundFinale.Start) return PlaygroundFinale.Depth(x);
            if (x < BridgeStart) return 4.2f * (1f - Cos(x * Math.PI / 11));
            if (x >= SlidesStart && x < LoopsEnd) return (x - SlidesStart) * -0.47f;
            if (x >= LoopsEnd && x < PoolStart)
                return (LoopsEnd - SlidesStart) * -0.47f * (PoolStart - x) / SlideLength;
            if (x >= MegaArcStart && x < MegaArcEnd)
                return BounceDepth(0) * (x - MegaArcStart) / (MegaArcEnd - MegaArcStart);
            if (x >= MegaArcEnd && x < SideBounceStart) return BounceDepth(0);
            if (x >= SideBounceStart && x < LoopTubeStart)
            {
                float q = (x - SideBounceStart) / 15f;
                int leg = (int)q;
                float start = BounceDepth(leg);
                return start + (BounceDepth(leg + 1) - start) * Smooth(q - leg);
            }
            if (x >= LoopTubeStart && x < SprintStart) return -3f - (x - LoopTubeStart) * 0.46f;
            if (x >= SprintStart && x < FastTubeStart) return SprintDepth;
            if (x >= FastTubeStart)
            {
                float t = Math.Min(1f, (x - FastTubeStart) / (BreakawayStart - FastTubeStart));
                return SprintDepth * (1f - Smooth(t));
            }
            return 0f;
        }

        public static float BounceDepth(int pad) => pad == 0 ? -9.45f : pad == 1 ? -1f : pad == 2 ? -11f : -3f;
        public static float BounceHeight(int pad) => 3f + pad * ((SprintHeight - 3f) / 3f);
        public static float BreakawayBallX(int bridge) => BreakawayBridges[bridge] + 14f;
        public static float BreakawayBallHeight(float age) => 0.56f + 0.38f * Math.Abs(Sin(age * Math.PI * 2.5f));

        public static float TriangleTop(float offset)
        {
            float distance = Math.Abs(offset) / TriangleHalfWidth;
            if (distance >= 1f) return 0f;
            // Ease the tip; the flanks still read as a triangle.
            const float shoulder = 0.16f;
            float profile = distance < shoulder
                ? 1f - distance * distance / (2f * shoulder)
                : 1f - distance + shoulder / 2f;
            return TriangleHeight * (profile - shoulder / 2f) / (1f - shoulder / 2f);
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);
        private static double MegaAngle(float x) => (x - MegaArcStart) * 2 * Math.PI / (MegaArcEnd - MegaArcStart);
        private static double TubeAngle(float x) => (x - LoopTubeStart) * 4 * Math.PI / (SprintStart - LoopTubeStart);
        private static double LoopAngle(float x) => (x - SlidesStart) * 2 * Math.PI / LoopSpan;

        private static readonly float[] CannonOffsets = { 0.56f, 0.08f, 1.74f, 1.36f };

        // Balanceamento 2026-12-20: no Easy o periodo dos canhoes e 20% maior
        // (a janela de voo da bola, phase <= 1,1 s, nao muda).
        public const float EasyCannonPeriodMultiplier = 1.2f;

        public static float CannonPeriod(int index, bool easyMode = false) =>
            (2.05f + index * 0.14f) * (easyMode ? EasyCannonPeriodMultiplier : 1f);

        public static float CannonPhase(int index, float bridgeTime, bool easyMode = false) =>
            (bridgeTime + CannonOffsets[index]) % CannonPeriod(index, easyMode);

        public static float BallHeight(float phase) => -1.05f + 11.2f * phase - 10f * phase * phase;
        public static float WorldX(float x)
        {
            if (x >= PlaygroundFinale.Start) return PlaygroundFinale.WorldX(x);
            if (x < BridgeStart) return x + 2.3f * Sin(x * Math.PI / 11);
            if (x >= SlidesStart && x < LoopsEnd) return x + LoopRadius * Sin(LoopAngle(x));
            if (x >= PoolEnd && x < MegaArcStart)
            {
                float t = (x - PoolEnd) / (MegaArcStart - PoolEnd);
                return x + (MegaCenterX - MegaArcStart) * t * t;
            }
            if (x >= MegaArcStart && x < MegaArcEnd) return MegaCenterX + MegaRadius * Sin(MegaAngle(x));
            if (x >= MegaArcEnd && x < SideBounceStart)
            {
                float t = (x - MegaArcEnd) / (SideBounceStart - MegaArcEnd);
                return MegaCenterX + (SideBounceStart - MegaCenterX) * (1f - (1f - t) * (1f - t) * (1f - 0.46f * t));
            }
            if (x >= LoopTubeStart && x < SprintStart) return x + 7f * Sin(TubeAngle(x));
            return x;
        }

        private static float Cos(double radians) => (float)Math.Cos(radians);
        private static float Sin(double radians) => (float)Math.Sin(radians);
    }
}
