using System;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundPose
    {
        public static PicnicYunaRigPose EvaluateTraversal(PlaygroundRun run, float stride)
        {
            float movement = Math.Abs(run.Speed);
            var basePose = PicnicYunaRigState.Evaluate(run.Grounded, movement * 32f, run.VerticalSpeed * 50f,
                PicnicTerrain.Wood, 0f, run.Time, false, run.LostToCollapse, run.Hurt, stride);
            if (run.Grounded && run.Creative.Parcel.Pushing)
                return EvaluateParcelPush(run, basePose);
            if (basePose.Motion != PicnicYunaMotionKind.Run) return basePose;

            float speed = Math.Min(1f, movement / 22f);
            float drivingStride = 1f + 0.20f * (1f - speed);
            float wind = speed * speed;
            bool inRunout = run.Section == PlaygroundSection.Epilogue && run.X >= PlaygroundEpilogue.RunoutStart;
            float fatigue = inRunout
                ? Math.Max(0f, Math.Min(1f, (run.X - PlaygroundEpilogue.RunoutStart) / (PlaygroundEpilogue.Rest - PlaygroundEpilogue.RunoutStart)))
                : 0f;
            float breath = (float)Math.Sin(run.Time * 9f) * fatigue;
            return new PicnicYunaRigPose(basePose.Motion,
                basePose.HipsBobY - fatigue * 0.035f + breath * 0.011f,
                basePose.TorsoLeanDeg - 12f * wind - 13f * fatigue,
                basePose.ChestBendDeg - 3f * wind - 10f * fatigue, basePose.SkirtSwayDeg,
                basePose.SkirtFlare + 0.32f * wind, basePose.HeadTiltDeg + 8f * wind + 4f * fatigue,
                basePose.FrontPigtailDeg - 26f * wind, basePose.FrontPigtailTipDeg - 18f * wind,
                basePose.BackPigtailDeg - 33f * wind, basePose.BackPigtailTipDeg - 21f * wind,
                basePose.FrontLegDeg * drivingStride, basePose.FrontKneeDeg, basePose.FrontAnkleDeg,
                basePose.BackLegDeg * drivingStride, basePose.BackKneeDeg, basePose.BackAnkleDeg,
                basePose.FrontArmDeg * (1f - 0.42f * fatigue), basePose.FrontElbowDeg,
                basePose.BackArmDeg * (1f - 0.42f * fatigue), basePose.BackElbowDeg,
                basePose.ScaleX, basePose.ScaleY, basePose.Expression);
        }

        private static PicnicYunaRigPose EvaluateParcelPush(PlaygroundRun run, PicnicYunaRigPose basePose)
        {
            float pulse = (float)Math.Sin(run.Time * 11f);
            float effort = Math.Abs(pulse);
            return new PicnicYunaRigPose(
                PicnicYunaMotionKind.Run,
                basePose.HipsBobY - 0.055f + effort * 0.014f,
                -21f - pulse * 2.5f,
                -8f - pulse * 2f,
                basePose.SkirtSwayDeg * 0.45f - 6f,
                0.18f,
                10f + pulse * 2f,
                basePose.FrontPigtailDeg - 14f, basePose.FrontPigtailTipDeg - 8f,
                basePose.BackPigtailDeg - 18f, basePose.BackPigtailTipDeg - 10f,
                basePose.FrontLegDeg * 1.12f - 8f, basePose.FrontKneeDeg, basePose.FrontAnkleDeg,
                basePose.BackLegDeg * 1.12f - 10f, basePose.BackKneeDeg, basePose.BackAnkleDeg,
                104f + pulse * 6f, 22f - pulse * 8f,
                96f - pulse * 6f, 28f + pulse * 8f,
                1.02f - effort * 0.02f, 0.98f + effort * 0.02f,
                PicnicYunaExpression.Strain);
        }

        public static PicnicYunaRigPose EvaluateShowFlight(PlaygroundRun run)
        {
            float wave = (float)Math.Sin(run.Time * 8f);
            float flutter = (float)Math.Sin(run.Time * 27f);
            float reveal = PlaygroundFinale.Closeup(run.X);
            float lean = PlaygroundFinale.Motion(run.X) == FinaleMotion.BackLaunch ? 11f : -11f;
            return new PicnicYunaRigPose(PicnicYunaMotionKind.JumpApex, 0.07f,
                lean + wave * 8f, -lean * 0.4f, 14f + flutter * 9f, 0.85f,
                -lean + wave * 8f + 6f * reveal,
                -36f + flutter * 10f, 17f + wave * 11f, -48f + flutter * 13f, 20f + wave * 12f,
                25f + wave * 23f, -34f + wave * 12f, 12f,
                -21f - wave * 18f, -49f - wave * 18f, -14f,
                91f + wave * 27f, 31f, 135f - wave * 20f, 48f,
                0.98f + wave * 0.04f, 1.04f - wave * 0.04f, PicnicYunaExpression.Happy);
        }

        public static PicnicYunaRigPose Evaluate(PlaygroundRun run, bool slide)
        {
            float wind = Math.Min(1f, run.Speed / 34f);
            float flutter = (float)Math.Sin(run.Time * 15f) * 7f;
            float flight = run.BouncePhase;
            bool compressed = !slide && flight <= 0f;
            bool rising = flight < 0.35f;
            float lean = slide ? -12f - 12f * wind : compressed ? -19f : rising ? 9f : -7f;
            return new PicnicYunaRigPose(
                slide ? PicnicYunaMotionKind.Idle : PicnicYunaMotionKind.JumpApex,
                slide ? -0.17f : compressed ? -0.17f : 0.04f,
                lean, lean * 0.28f, 8f + flutter * 0.36f, wind * 0.65f, -lean * 0.62f,
                -22f * wind + flutter, flutter * 0.55f, -32f * wind + flutter, flutter * 0.69f,
                slide ? 69f : compressed ? 36f : rising ? -19f : 29f,
                slide ? -32f : compressed ? -58f : -22f, 7f,
                slide ? 56f : compressed ? 24f : rising ? 28f : -24f,
                slide ? -24f : compressed ? -51f : -36f, 4f,
                slide ? 48f : compressed ? -31f : 123f, slide ? 32f : 24f,
                slide ? 25f : compressed ? -24f : 148f, 32f,
                compressed ? 1.07f : 1f, compressed ? 0.88f : 1f, PicnicYunaExpression.Happy);
        }
    }
}
