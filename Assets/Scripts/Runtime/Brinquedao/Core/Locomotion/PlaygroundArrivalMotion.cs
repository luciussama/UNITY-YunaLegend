using YunaLegend.Picnic.Core;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundArrivalMotion
    {
        // Matches PicnicYunaRigState's 0.78-scaled natural child stride so each foot travel equals body advance 1:1.
        public const float NaturalCycleDistance = 0.29f;

        // Compatibility helper; presentation uses measured displacement, never a clock-only stride.
        public static PicnicYunaRigPose Evaluate(float elapsed) => EvaluateDistance(elapsed * 0.18f, elapsed, true);

        public static PicnicYunaRigPose EvaluateDistance(float distance, float elapsed, bool moving = true)
        {
            if (!moving)
            {
                var idle = PicnicYunaRigState.Evaluate(true, 0f, 0f, PicnicTerrain.Wood, 0f, elapsed, false, false, 0f);
                return new PicnicYunaRigPose(
                    PicnicYunaMotionKind.Idle, idle.HipsBobY, -1.5f, 0f, idle.SkirtSwayDeg, idle.SkirtFlare, 2f,
                    idle.FrontPigtailDeg, idle.FrontPigtailTipDeg, idle.BackPigtailDeg, idle.BackPigtailTipDeg,
                    idle.FrontLegDeg, idle.FrontKneeDeg, idle.FrontAnkleDeg,
                    idle.BackLegDeg, idle.BackKneeDeg, idle.BackAnkleDeg,
                    idle.FrontArmDeg, idle.FrontElbowDeg, idle.BackArmDeg, idle.BackElbowDeg,
                    1f, 1f, PicnicYunaExpression.Happy);
            }

            float cycles = distance / NaturalCycleDistance;
            float phase = cycles - (float)System.Math.Floor(cycles);
            var walk = PicnicYunaRigState.Evaluate(
                onGround: true,
                vx: 110f,
                vy: 0f,
                terrain: PicnicTerrain.Wood,
                discomfort: 0f,
                time: elapsed,
                hasBalancePose: false,
                isPanic: false,
                hurtRemaining: 0f,
                strideDistancePx: phase * PicnicYunaRigState.StridePixelsPerCycle);

            // Natural upright child walk reusing PicnicYunaRigState's approved gait:
            // hips rise gently on stance, supporting knee extends, torso stays upright and eager.
            return new PicnicYunaRigPose(
                walk.Motion,
                walk.HipsBobY * 0.65f,
                -2.0f + walk.TorsoLeanDeg * 0.12f,
                walk.ChestBendDeg * 0.25f,
                walk.SkirtSwayDeg * 0.55f,
                walk.SkirtFlare * 0.50f,
                1.5f + walk.HeadTiltDeg * 0.25f,
                walk.FrontPigtailDeg * 0.55f,
                walk.FrontPigtailTipDeg * 0.55f,
                walk.BackPigtailDeg * 0.55f,
                walk.BackPigtailTipDeg * 0.55f,
                walk.FrontLegDeg * 0.78f,
                walk.FrontKneeDeg * 0.78f,
                walk.FrontAnkleDeg * 0.72f,
                walk.BackLegDeg * 0.78f,
                walk.BackKneeDeg * 0.78f,
                walk.BackAnkleDeg * 0.72f,
                walk.FrontArmDeg * 0.72f,
                walk.FrontElbowDeg * 0.80f,
                walk.BackArmDeg * 0.72f,
                walk.BackElbowDeg * 0.80f,
                1f,
                1f,
                PicnicYunaExpression.Happy);
        }
    }
}
