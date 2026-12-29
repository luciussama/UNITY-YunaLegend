using System;
using YunaLegend.Picnic.Core;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Placeholder choreography on the existing articulated puppet; all three share this evaluator.</summary>
    public static class TheatreDancePose
    {
        public static PicnicYunaRigPose Sample(TheatreDanceRun run, double time, bool isYuna)
        {
            double beat = run.Clock.BeatPositionAt(time);
            float stride = (float)Math.Sin(beat * Math.PI);
            float pulse = (float)Math.Sin(run.Clock.PhaseInBeatAt(time) * Math.PI);
            bool funny = isYuna && run.ImprovisingAt(time);
            bool bow = time >= run.Chart.beatTimes[400];
            float bowAmount = bow ? (float)Math.Sin(Math.PI * Math.Max(0, Math.Min(1,
                (time - run.Chart.beatTimes[400]) / (run.Chart.duration - run.Chart.beatTimes[400])))) : 0f;
            TheatreDanceDirection step = run.ChoreographyAt(time);
            float side = (step & TheatreDanceDirection.Left) != 0 ? -1f
                : (step & TheatreDanceDirection.Right) != 0 ? 1f : 0f;
            bool up = (step & TheatreDanceDirection.Up) != 0;
            float lift = up && !bow ? 44f * pulse : 0f;
            float leg = bow ? 0f : stride * (funny ? 48f : 22f);
            return new PicnicYunaRigPose(PicnicYunaMotionKind.Idle,
                hipsBobY: bow ? -0.035f * bowAmount : pulse * (up ? 0.07f : 0.035f),
                torsoLeanDeg: bow ? -35f * bowAmount : funny ? stride * 26f : side * 9f * pulse,
                chestBendDeg: bow ? -20f * bowAmount : stride * 3f,
                skirtSwayDeg: stride * (funny ? 16f : 6f), skirtFlare: funny ? 0.12f : 0.03f,
                headTiltDeg: bow ? 20f * bowAmount : -stride * 7f,
                frontPigtailDeg: -stride * 12f, frontPigtailTipDeg: -stride * 18f,
                backPigtailDeg: stride * 12f, backPigtailTipDeg: stride * 18f,
                frontLegDeg: leg, frontKneeDeg: -Math.Abs(leg) * 0.8f, frontAnkleDeg: -leg * 0.3f,
                backLegDeg: -leg, backKneeDeg: -Math.Abs(leg) * 0.8f, backAnkleDeg: leg * 0.3f,
                frontArmDeg: -leg + lift, frontElbowDeg: funny ? 80f : 20f,
                backArmDeg: leg + lift, backElbowDeg: funny ? 80f : 20f,
                scaleX: 1f, scaleY: 1f - (((step & TheatreDanceDirection.Down) != 0 && !bow) ? 0.05f * pulse : 0f),
                expression: PicnicYunaExpression.Happy);
        }
    }
}
