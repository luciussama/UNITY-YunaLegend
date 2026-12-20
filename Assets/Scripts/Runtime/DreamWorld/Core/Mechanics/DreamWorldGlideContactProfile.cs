using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Opaque-alpha contact strips of the canonical Picnic rig in its DreamWorld Reach flight pose.
    /// Measured with alpha >= 16/255, actual coarse-mesh triangle interpolation, and RigScale.
    /// Includes head, hair, dress and separate limbs; the independently animated leaf is not body.
    /// Each strip is at most 14 stage units tall, avoiding the empty corners of one global box.
    /// </summary>
    public static class DreamWorldGlideContactProfile
    {
        public const float RigScale = 1.48f;
        public const float Height = 141.153f;
        public const float CenterOffset = 68.0975f;
        private const float EnvelopeRadius = 145f;
        private const float PitchToRigTilt = 1.4f;
        private const float MaximumAngularStep = 0.02f;

        // Left, top, right, bottom, relative to feet. Positive stage Y points downward.
        private static readonly float[,] Strips =
        {
            { -29.621f, -138.674f, 21.064f, -126.491f }, // head_strain
            { -33.642f, -126.491f, 24.487f, -114.308f }, // head_strain
            { -33.851f, -114.308f, 24.161f, -102.125f }, // head_strain
            { -31.916f, -102.125f, 22.479f, -89.942f }, // head_strain
            { -23.104f, -89.942f, 21.235f, -77.760f }, // head_strain
            { -12.877f, -79.992f, 13.775f, -67.139f }, // torso_dress
            { -19.458f, -67.139f, 17.121f, -54.286f }, // torso_dress
            { -30.917f, -54.286f, 29.964f, -41.434f }, // torso_dress
            { -30.966f, -41.434f, 29.928f, -28.581f }, // torso_dress
            { -20.388f, -110.883f, -8.252f, -100.236f }, // arm_front
            { -18.123f, -100.236f, -6.892f, -89.590f }, // arm_front
            { -22.139f, -89.590f, -6.883f, -78.943f }, // arm_front
            { -22.255f, -78.943f, -6.721f, -68.297f }, // arm_front
            { 13.267f, -112.576f, 25.283f, -101.927f }, // arm_back
            { 11.938f, -101.927f, 23.128f, -91.278f }, // arm_back
            { 7.727f, -91.278f, 23.034f, -80.628f }, // arm_back
            { 7.502f, -80.628f, 23.215f, -69.979f }, // arm_back
            { -7.309f, -56.026f, 10.464f, -44.325f }, // leg_front
            { -7.078f, -44.325f, 11.108f, -32.624f }, // leg_front
            { -11.739f, -32.624f, 11.143f, -20.923f }, // leg_front
            { -20.282f, -20.923f, 9.391f, -9.222f }, // leg_front
            { -20.147f, -9.222f, 4.301f, 2.479f }, // leg_front
            { -9.322f, -55.742f, 8.831f, -44.484f }, // leg_back
            { -10.529f, -44.484f, 8.642f, -33.227f }, // leg_back
            { -27.102f, -33.227f, 5.126f, -21.969f }, // leg_back
            { -30.789f, -21.969f, -0.412f, -10.712f }, // leg_back
            { -26.130f, -10.712f, -10.559f, 0.546f }, // leg_back
            { -40.319f, -127.471f, -13.966f, -115.108f }, // pigtail_back
            { -50.688f, -115.108f, -14.036f, -102.745f }, // pigtail_back
            { -53.504f, -102.745f, -25.588f, -90.381f }, // pigtail_back
            { -53.535f, -90.381f, -27.465f, -78.018f }, // pigtail_back
            { 9.503f, -130.968f, 32.200f, -119.629f }, // pigtail_far
            { 9.978f, -119.629f, 39.858f, -108.290f }, // pigtail_far
            { 18.179f, -108.290f, 42.595f, -96.950f }, // pigtail_far
            { 20.342f, -96.950f, 41.222f, -85.611f }, // pigtail_far
        };

        public static bool Touches(DreamWorldThornPairSpec thorn,
            float previousX, float previousFeetY, float previousGlidePitch,
            float x, float feetY, float glidePitch, float gapBonus = 0f)
        {
            if (!DreamWorldThornContact.Touches(thorn, previousX, previousFeetY, x, feetY,
                EnvelopeRadius, -EnvelopeRadius, EnvelopeRadius, gapBonus))
            {
                return false;
            }

            float fromAngle = previousGlidePitch * PitchToRigTilt;
            float totalAngle = (glidePitch - previousGlidePitch) * PitchToRigTilt;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(totalAngle) / MaximumAngularStep));
            float angleStep = totalAngle / steps;
            // Bounds of the small rotational arc between each pair of linear sweep endpoints.
            float arcPadding = EnvelopeRadius * angleStep * angleStep / 8f;
            for (int step = 0; step < steps; step++)
            {
                float t0 = step / (float)steps;
                float t1 = (step + 1f) / steps;
                float a0 = fromAngle + totalAngle * t0;
                float a1 = fromAngle + totalAngle * t1;
                float c0 = (float)Math.Cos(a0);
                float s0 = (float)Math.Sin(a0);
                float c1 = (float)Math.Cos(a1);
                float s1 = (float)Math.Sin(a1);
                float px0 = previousX + (x - previousX) * t0;
                float py0 = previousFeetY + (feetY - previousFeetY) * t0;
                float px1 = previousX + (x - previousX) * t1;
                float py1 = previousFeetY + (feetY - previousFeetY) * t1;
                for (int strip = 0; strip < Strips.GetLength(0); strip++)
                {
                    float cx = (Strips[strip, 0] + Strips[strip, 2]) * 0.5f;
                    float cy = (Strips[strip, 1] + Strips[strip, 3]) * 0.5f;
                    float hw = (Strips[strip, 2] - Strips[strip, 0]) * 0.5f;
                    float hh = (Strips[strip, 3] - Strips[strip, 1]) * 0.5f;
                    float width0 = Math.Abs(c0) * hw + Math.Abs(s0) * hh;
                    float width1 = Math.Abs(c1) * hw + Math.Abs(s1) * hh;
                    float height0 = Math.Abs(s0) * hw + Math.Abs(c0) * hh;
                    float height1 = Math.Abs(s1) * hw + Math.Abs(c1) * hh;
                    float width = Math.Max(width0, width1) + arcPadding;
                    float height = Math.Max(height0, height1) + arcPadding;
                    if (DreamWorldThornContact.Touches(thorn,
                        px0 + cx * c0 - cy * s0, py0 + cx * s0 + cy * c0,
                        px1 + cx * c1 - cy * s1, py1 + cx * s1 + cy * c1,
                        width, -height, height, gapBonus))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
