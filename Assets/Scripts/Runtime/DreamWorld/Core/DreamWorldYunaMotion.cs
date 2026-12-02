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
                    return EvaluateClimb(climbDistance, vy);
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

        private static PicnicYunaRigPose EvaluateClimb(float climbDistance, float vy)
        {
            float cycle = climbDistance * (float)Math.PI / 28f;
            float step = vy == 0f ? 0f : (float)Math.Sin(cycle);
            float backArm = Math.Min(146f, 132f - step * 24f);
            float backElbow = Math.Min(162f - backArm, 16f + Math.Max(0f, step) * 26f);

            return new PicnicYunaRigPose(PicnicYunaMotionKind.Balance,
                -0.045f + Math.Abs(step) * 0.014f, 13f + step * 2.5f, -5f, 6f - step * 3f, 0.12f, 12f,
                10f, 16f, -16f, -22f,
                66f - step * 18f, -88f + step * 16f, 18f,
                26f + step * 18f, -44f - step * 18f, 14f,
                62f + step * 34f, 66f - step * 28f, backArm, backElbow,
                1f, 1f, PicnicYunaExpression.Strain);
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
