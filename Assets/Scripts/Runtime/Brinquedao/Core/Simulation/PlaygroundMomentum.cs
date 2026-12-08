using System;

namespace YunaLegend.Brinquedao.Core
{
    public static class PlaygroundMomentum
    {
        public const float Gravity = 22f;
        public const float MaxSpeed = 52f;

        public static float Step(float station, float speed, float steer, bool airborne, bool hurt)
        {
            const float dt = PlaygroundRun.StepSeconds;
            steer = Math.Max(-1f, Math.Min(1f, steer));
            if (airborne)
            {
                // Springs impart momentum; releasing a direction never freezes a jump.
                return station >= PlaygroundCreativeCatalog.Start && station < PlaygroundCreativeCatalog.End
                    ? Approach(speed, steer * 34f, 48f * dt)
                    : Clamp(speed + steer * 3f * dt);
            }
            if (PlaygroundCourse.InLoops(station))
            {
                if (speed == 0f && steer == 0f) return 0f;
                float gradient = HeightGradient(station);
                float drag = steer == 0f ? 7f : 0.3f;
                speed = Approach(speed, 0f, drag * dt);
                return Clamp(speed + (steer * 12f - Gravity * gradient) * dt);
            }
            float target = steer * RunSpeed(station, PlaygroundCourse.Section(station));
            float acceleration = hurt ? 15f : steer == 0f ? 90f : 40f;
            speed = Approach(speed, target, acceleration * dt);
            // Braking holds a released character still, even on the initial slide.
            if (steer == 0f) return speed;
            speed -= Gravity * HeightGradient(station) * dt;
            return Clamp(speed);
        }

        public static float ProgressStep(float station, float speed)
        {
            float metric = PlaygroundCourse.InLoops(station) ? TrackMetric(station) : 1f;
            return speed * PlaygroundRun.StepSeconds / metric;
        }

        public static int Facing(float speed, int previous)
        {
            return speed > 0.15f ? 1 : speed < -0.15f ? -1 : previous;
        }

        private static float RunSpeed(float station, PlaygroundSection section)
        {
            switch (section)
            {
                case PlaygroundSection.Spiral: return 26f;
                case PlaygroundSection.Bridges: return 22f;
                case PlaygroundSection.BallPit: return 13f;
                case PlaygroundSection.MegaLoop: return 40f;
                case PlaygroundSection.FastTube: return 45f;
                case PlaygroundSection.Breakaway: return PlaygroundCourse.BreakawayRunSpeed;
                case PlaygroundSection.FinishPool: return 7f;
                case PlaygroundSection.Epilogue:
                    if (station >= PlaygroundEpilogue.RunoutStart)
                    {
                        float t = Math.Max(0f, Math.Min(1f,
                            (station - PlaygroundEpilogue.RunoutStart) / (PlaygroundEpilogue.Rest - PlaygroundEpilogue.RunoutStart)));
                        float fatigue = t * t * (3f - 2f * t);
                        return 26f - 21.5f * fatigue;
                    }
                    return 30f;
                case PlaygroundSection.Creative: return 34f;
                default: return 34f;
            }
        }

        private static float HeightGradient(float station)
        {
            const float sample = 0.025f;
            float previous = Math.Max(0f, station - sample);
            float next = station + sample;
            float dy = PlaygroundCourse.Height(next) - PlaygroundCourse.Height(previous);
            float dx = PlaygroundCourse.WorldX(next) - PlaygroundCourse.WorldX(previous);
            float dz = PlaygroundCourse.Depth(next) - PlaygroundCourse.Depth(previous);
            float distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            return distance < 0.001f ? 0f : dy / distance;
        }

        private static float TrackMetric(float station)
        {
            const float sample = 0.025f;
            float dx = PlaygroundCourse.WorldX(station + sample) - PlaygroundCourse.WorldX(station);
            float dy = PlaygroundCourse.Height(station + sample) - PlaygroundCourse.Height(station);
            float dz = PlaygroundCourse.Depth(station + sample) - PlaygroundCourse.Depth(station);
            return Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / sample);
        }

        private static float Clamp(float value) => Math.Max(-MaxSpeed, Math.Min(MaxSpeed, value));
        private static float Approach(float value, float target, float delta) =>
            value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
    }
}
