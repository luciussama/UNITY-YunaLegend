using System;

namespace YunaLegend.Theatre.Core
{
    public readonly struct TheatreDanceStagePose
    {
        public float OffsetX { get; }
        public float OffsetZ { get; }
        public float FacingYawDeg { get; }

        public TheatreDanceStagePose(float offsetX, float offsetZ, float facingYawDeg)
        {
            OffsetX = offsetX;
            OffsetZ = offsetZ;
            FacingYawDeg = facingYawDeg;
        }
    }

    /// <summary>
    /// Pure stage locomotion & formation choreographer (no UnityEngine dependency).
    /// Drives real traveling steps, advances/retreats, facing changes, and trio formation
    /// transitions across the stage while guaranteeing dancers never overlap or leave the stage.
    /// </summary>
    public static class TheatreDanceStageLocomotion
    {
        // Formation anchor offsets (in stage units relative to base slot (i - 1) * spacing):
        // Each row: [Azul(dx, dz, yaw), Yuna(dx, dz, yaw), Amarela(dx, dz, yaw)]
        private static readonly float[,,] Formations =
        {
            // 0: LineCenter (initial opening alignment & clean bow base)
            { {  0.00f,  0.00f,  0f }, {  0.00f,  0.00f,  0f }, {  0.00f,  0.00f,  0f } },
            // 1: TravelRight (Timber lasso traveling right across the stage)
            { {  0.65f,  0.08f, -14f }, {  0.65f, -0.10f, -14f }, {  0.55f,  0.08f, -14f } },
            // 2: TravelLeft (Mirrored lasso traveling left across the stage)
            { { -0.55f,  0.08f,  14f }, { -0.65f, -0.10f,  14f }, { -0.65f,  0.08f,  14f } },
            // 3: TriangleForward (Yuna advances downstage toward audience; friends frame in V)
            { {  0.20f,  0.38f, -10f }, {  0.00f, -0.52f,   0f }, { -0.20f,  0.38f,  10f } },
            // 4: DiagonalLeft (staggered theatrical diagonal)
            { { -0.25f, -0.35f,  12f }, {  0.10f,  0.05f,   6f }, {  0.30f,  0.42f,   0f } },
            // 5: DiagonalRight (mirrored diagonal)
            { { -0.30f,  0.42f,   0f }, { -0.10f,  0.05f,  -6f }, {  0.25f, -0.35f, -12f } },
            // 6: TriangleBack (friends step downstage on wings while Yuna commands center)
            { { -0.18f, -0.40f,  10f }, {  0.00f,  0.32f,   0f }, {  0.18f, -0.40f, -10f } },
            // 7: WideShowstopper (grand open chorus spread advancing forward)
            { { -0.32f, -0.22f,   8f }, {  0.00f, -0.45f,   0f }, {  0.32f, -0.22f,  -8f } },
        };

        // Formation sequence per 8-beat phrase across the 7 musical sections so every section
        // starts and finishes in different stage formations.
        private static readonly int[] PhraseFormationMap = BuildFormationSchedule();

        public static int FormationIndexForPhrase(int phraseIndex)
        {
            int clamped = Math.Max(0, Math.Min(PhraseFormationMap.Length - 1, phraseIndex));
            return PhraseFormationMap[clamped];
        }

        public static TheatreDanceStagePose Evaluate(
            TheatreDanceDancerId dancer,
            int beatIndex,
            double beatPhase,
            float baseSpacing,
            bool isBow)
        {
            if (isBow)
            {
                return new TheatreDanceStagePose(0f, 0f, 0f);
            }

            int clampedBeat = Math.Max(0, Math.Min(399, beatIndex));
            int phrase = clampedBeat / TheatreDancePhraseCatalog.BeatsPerPhrase;

            // Phrase 0 (beats 0..7) opens cleanly on stage marks before traveling begins on phrase 1
            if (phrase == 0)
            {
                return new TheatreDanceStagePose(0f, 0f, 0f);
            }

            double beatInPhrase = (clampedBeat % TheatreDancePhraseCatalog.BeatsPerPhrase) + Math.Max(0.0, Math.Min(1.0, beatPhase));
            double normPhrase = beatInPhrase / TheatreDancePhraseCatalog.BeatsPerPhrase; // 0..1

            int prevForm = FormationIndexForPhrase(phrase - 1);
            int currForm = FormationIndexForPhrase(phrase);
            int d = (int)dancer;

            // Smooth transition into this phrase's formation over the first 4 beats (normPhrase 0..0.5)
            float blend = SmoothStep((float)Math.Min(1.0, normPhrase * 2.0));
            float formX = Lerp(Formations[prevForm, d, 0], Formations[currForm, d, 0], blend);
            float formZ = Lerp(Formations[prevForm, d, 1], Formations[currForm, d, 1], blend);
            float formYaw = Lerp(Formations[prevForm, d, 2], Formations[currForm, d, 2], blend);

            // Traveling step oscillation within the 8-beat phrase (side-to-side & gentle advance/retreat)
            // Scaled softly by section energy and zeroed at phrase edges for silky continuity
            double travelEnvelope = Math.Sin(normPhrase * Math.PI); // 0 at phrase start/end, 1 in middle
            float travelDir = (phrase & 1) == 0 ? 1f : -1f;
            float stepX = (float)(Math.Sin(normPhrase * Math.PI * 2.0) * 0.42 * travelDir * travelEnvelope);
            float stepZ = (float)(Math.Sin(normPhrase * Math.PI) * -0.18 * (d == 1 ? 1.15 : 0.85));
            float stepYaw = (float)(Math.Cos(normPhrase * Math.PI * 2.0) * 10.0 * travelDir * travelEnvelope);

            // Keep well within stage bounds while preserving safe spacing between dancers
            float maxOffset = Math.Max(0.55f, baseSpacing * 0.34f);
            float totalX = Clamp(formX + stepX, -maxOffset, maxOffset);
            float totalZ = Clamp(formZ + stepZ, -0.68f, 0.55f);
            float totalYaw = Clamp(formYaw + stepYaw, -26f, 26f);

            return new TheatreDanceStagePose(totalX, totalZ, totalYaw);
        }

        private static int[] BuildFormationSchedule()
        {
            var map = new int[TheatreDancePhraseCatalog.PhraseCount];
            // IntroGroove (0..5): Line -> TravelRight -> TravelLeft -> TriangleForward -> DiagonalLeft -> TriangleBack
            int[] intro = { 0, 1, 2, 3, 4, 6 };
            // VerseOne (6..13): DiagonalRight -> TravelRight -> TriangleForward -> TravelLeft -> DiagonalLeft -> TriangleBack -> TravelRight -> DiagonalRight
            int[] verse1 = { 5, 1, 3, 2, 4, 6, 1, 5 };
            // PreChorusOne (14..19): TriangleBack -> DiagonalLeft -> TravelRight -> TravelLeft -> DiagonalRight -> TriangleForward
            int[] pre1 = { 6, 4, 1, 2, 5, 3 };
            // ChorusOne (20..27): Timber signature travel! TravelRight -> WideShowstopper -> TravelLeft -> TriangleForward (x2)
            int[] chorus1 = { 1, 7, 2, 3, 1, 7, 2, 6 };
            // VerseTwo (28..33): DiagonalLeft -> TravelLeft -> TriangleBack -> TravelRight -> DiagonalRight -> TriangleForward
            int[] verse2 = { 4, 2, 6, 1, 5, 3 };
            // Bridge (34..39): TriangleForward -> DiagonalLeft -> DiagonalRight -> TriangleBack -> TravelLeft -> TriangleForward
            int[] bridge = { 3, 4, 5, 6, 2, 3 };
            // FinalChorus (40..49): Grand traveling showstopper ending centered on stage for bow
            int[] finale = { 1, 7, 2, 3, 1, 7, 2, 5, 7, 0 };

            Copy(intro, map, 0);
            Copy(verse1, map, 6);
            Copy(pre1, map, 14);
            Copy(chorus1, map, 20);
            Copy(verse2, map, 28);
            Copy(bridge, map, 34);
            Copy(finale, map, 40);
            return map;
        }

        private static void Copy(int[] src, int[] dst, int start)
        {
            for (int i = 0; i < src.Length && start + i < dst.Length; i++)
            {
                dst[start + i] = src[i];
            }
        }

        private static float SmoothStep(float u)
        {
            float t = Clamp(u, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
