using System;
using YunaLegend.Picnic.Core;

namespace YunaLegend.DreamWorld.Core
{
    public static class DreamWorldYunaMotion
    {
        public static PicnicYunaRigPose Evaluate(DreamWorldPhase phase, float vx, float vy, float clock, float climbDistance)
        {
            switch (phase)
            {
                case DreamWorldPhase.Climbing:
                    return EvaluateClimb(climbDistance, vy, clock);
                case DreamWorldPhase.GlideGust:
                case DreamWorldPhase.Gliding:
                case DreamWorldPhase.GlideLanding:
                    return Reach(-0.035f, 3f, 169f, 164f, 14f, -13f, 13f, 8f);
            }

            bool grounded = phase == DreamWorldPhase.Grounded || phase == DreamWorldPhase.GlideApproach
                || phase == DreamWorldPhase.Opening || phase == DreamWorldPhase.Finished;
            bool falling = phase == DreamWorldPhase.GlideFalling || phase == DreamWorldPhase.GameOver;
            return PicnicYunaRigState.Evaluate(grounded, vx, falling ? Math.Max(125f, vy) : vy,
                PicnicTerrain.Soil, 0f, clock, false, falling, 0f);
        }

        private static PicnicYunaRigPose EvaluateClimb(float climbDistance, float vy, float clock)
        {
            float cycle = climbDistance * (float)Math.PI / 28f;
            float step = vy == 0f ? 0f : (float)Math.Sin(cycle);
            float breath = vy == 0f ? (float)Math.Sin(clock * 2.4f) : 0f;

            // Pegada alta (mao distante acima da testa com dedos curvados em contato com a borda oposta da haste)
            // e pegada baixa (mao proxima na bochecha com cotovelo abaixo do punho cruzando a frente da haste).
            float backArm = Math.Min(160f, 156f - step * 18f + breath * 1.2f);
            float backElbow = Math.Min(164f - backArm, -12f + Math.Max(0f, step) * 18f);
            float frontArm = 82f + step * 26f + breath * 1.0f;
            float frontElbow = 34f - step * 20f;

            // Perna proxima cruza a face visivel da haste com canela em diagonal de volta a planta (sapato apoiado);
            // perna distante dobra atras da haste (joelho na borda oposta, canela/sapato ocluidos pela haste).
            float frontLeg = 78f - step * 14f;
            float frontKnee = -104f + step * 14f;
            float backLeg = 96f + step * 14f;
            float backKnee = -124f - step * 14f;

            return new PicnicYunaRigPose(PicnicYunaMotionKind.Balance,
                -0.055f + Math.Abs(step) * 0.015f,
                14f + step * 2.5f + breath * 0.8f,
                -4f + breath * 0.8f,
                4f - step * 3f,
                0.08f,
                14f + breath * 0.6f,
                12f + breath * 1.6f, 18f + breath * 2.0f,
                -18f - breath * 1.4f, -24f - breath * 1.8f,
                frontLeg, frontKnee, 24f,
                backLeg, backKnee, 18f,
                frontArm, frontElbow, backArm, backElbow,
                1f, 1f, PicnicYunaExpression.Happy);
        }

        private static PicnicYunaRigPose Reach(float hips, float lean, float frontArm, float backArm,
            float frontLeg, float backLeg, float frontElbow, float backElbow)
        {
            return new PicnicYunaRigPose(PicnicYunaMotionKind.Balance,
                hips, lean, lean * 0.28f, 0f, 0f, 3f,
                8f, 12f, -9f, -14f, frontLeg, -58f, 20f, backLeg, -48f, 16f,
                frontArm, frontElbow, backArm, backElbow, 1f, 1f, PicnicYunaExpression.Strain);
        }
    }
}
