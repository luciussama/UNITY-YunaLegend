using System;

namespace YunaLegend.Brinquedao.Core
{
    public readonly struct PlaygroundFootTarget
    {
        public readonly float X;
        public readonly float Y;
        public readonly bool Planted;
        public PlaygroundFootTarget(float x, float y, bool planted)
        {
            X = x;
            Y = y;
            Planted = planted;
        }
    }

    public readonly struct PlaygroundLegAngles
    {
        public readonly float Hip;
        public readonly float Knee;
        public readonly float Ankle;
        public PlaygroundLegAngles(float hip, float knee, float ankle)
        {
            Hip = hip;
            Knee = knee;
            Ankle = ankle;
        }
    }

    public static class PlaygroundFootPlant
    {
        public const float WalkCycleDistance = 0.36f;
        public const float UpperLeg = 0.1743f;
        public const float LowerLeg = 0.10375f;
        public const float WalkHipBob = -0.030f;
        public const float HipHeight = 0.44f + WalkHipBob - 0.075f;
        public const float FrontSoleX = 0.03594081f;
        public const float FrontSoleY = -0.07939299f;
        public const float BackSoleX = 0.03613249f;
        public const float BackSoleY = -0.08060426f;

        public static float Phase(float distance, bool front)
        {
            float cycles = distance / WalkCycleDistance + (front ? 0f : 0.5f);
            return cycles - (float)Math.Floor(cycles);
        }

        public static PlaygroundFootTarget Target(float distance, bool front)
        {
            float phase = Phase(distance, front);
            const float reach = WalkCycleDistance * 0.25f;
            if (phase < 0.5f)
                return new PlaygroundFootTarget(0.03f + reach - WalkCycleDistance * phase, 0f, true);
            float t = (phase - 0.5f) * 2f;
            float smooth = t * t * (3f - 2f * t);
            return new PlaygroundFootTarget(0.03f - reach + reach * 2f * smooth,
                0.065f * (float)Math.Sin(t * Math.PI), false);
        }

        public static PlaygroundLegAngles Solve(PlaygroundFootTarget foot, bool front)
        {
            float hipX = front ? -0.014f : 0.014f;
            float soleX = front ? FrontSoleX : BackSoleX;
            float soleY = front ? FrontSoleY : BackSoleY;
            double dx = foot.X - soleX - hipX;
            double dy = foot.Y - soleY - HipHeight;
            double cosine = (dx * dx + dy * dy - UpperLeg * UpperLeg - LowerLeg * LowerLeg)
                / (2f * UpperLeg * LowerLeg);
            double knee = -Math.Acos(Math.Max(-1, Math.Min(1, cosine)));
            double hip = Math.Atan2(dx, -dy) - Math.Atan2(LowerLeg * Math.Sin(knee), UpperLeg + LowerLeg * Math.Cos(knee));
            const double toDegrees = 180 / Math.PI;
            return new PlaygroundLegAngles((float)(hip * toDegrees), (float)(knee * toDegrees), (float)(-(hip + knee) * toDegrees));
        }

        public static float DistanceInRigUnits(float travelPixels, float imagePixels, float cameraHalfHeight) =>
            imagePixels > 0f ? travelPixels * (2f * cameraHalfHeight) / imagePixels : 0f;
    }
}
