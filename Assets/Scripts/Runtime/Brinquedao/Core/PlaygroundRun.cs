using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundRun
    {
        public const float StepSeconds = 1f / 120f;
        private const int BreakawayCheckpoint = 6;
        private const int CastleCheckpoint = 7;
        private const int MatBallCount = 44;
        private readonly PlaygroundMatBall[] matBalls = new PlaygroundMatBall[MatBallCount];
        public System.Collections.Generic.IReadOnlyList<PlaygroundMatBall> MatBalls => matBalls;
        public float NapTime { get; private set; }
        private const float FastTubeSpeed = 45f;
        private float openingBridgeEnteredAt = -1f;
        public float OpeningBridgeTime => openingBridgeEnteredAt < 0f ? 0f : Time - openingBridgeEnteredAt;
        private float jumpBuffer;
        private float flight;
        private float flightStart;
        private int checkpoint;
        private readonly float[] bridgeEntry = { -1f, -1f, -1f };
        private int activeBridge = -1;
        public bool LostToCollapse { get; private set; }
        public float BridgeAge(int bridge) => bridgeEntry[bridge] < 0f ? -1f : Time - bridgeEntry[bridge];

        public float X { get; private set; }
        public float Y { get; private set; } = PlaygroundCourse.Height(0f);
        public float Speed { get; private set; } = 7f;
        public float VerticalSpeed { get; private set; }
        public float Time { get; private set; }
        public float Hurt { get; private set; }
        public int Hits { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Lost { get; private set; }
        public float LoseTime { get; private set; }
        public float BouncePhase => flight;
        public PlaygroundSection Section => PlaygroundCourse.Section(X);
        public event Action<int> CheckpointReached;
        public event Action<string> Cue;

        public PlaygroundRun(int savedCheckpoint = 0)
        {
            for (int i = 0; i < matBalls.Length; i++)
                matBalls[i] = new PlaygroundMatBall(PlaygroundEpilogue.MatStart + 1.35f + i * 0.86f);
            checkpoint = Math.Max(0, Math.Min(CastleCheckpoint, savedCheckpoint));
            Retry();
        }

        public void Tick(float steer, bool jump, bool invulnerable = false)
        {
            const float dt = StepSeconds;
            Time += dt;
            if (Lost)
            {
                LoseTime += dt;
                return;
            }
            if (Section == PlaygroundSection.Finished) return;

            Hurt = Math.Max(0f, Hurt - dt);
            jumpBuffer = jump ? 0.12f : Math.Max(0f, jumpBuffer - dt);
            switch (Section)
            {
                case PlaygroundSection.Bridges:
                    CrossBridges(steer, invulnerable);
                    break;
                case PlaygroundSection.Trampolines:
                    Bounce();
                    break;
                case PlaygroundSection.BallPit:
                    float effort = steer > 0f ? 13f : steer < 0f ? -4f : 0f;
                    Speed = Approach(Speed, effort, (Speed > 13f ? 30f : 13f) * dt);
                    X = Math.Max(PlaygroundCourse.PoolStart, X + Speed * dt);
                    if (X >= PlaygroundCourse.PoolEnd) X = PlaygroundCourse.PoolEnd;
                    FollowSurface();
                    break;
                case PlaygroundSection.MegaLoop:
                case PlaygroundSection.SideBounces:
                case PlaygroundSection.LoopTube:
                case PlaygroundSection.FastTube:
                    RideExtension();
                    break;
                case PlaygroundSection.Sprint:
                case PlaygroundSection.Breakaway:
                    RunExtension(steer, invulnerable);
                    break;
                case PlaygroundSection.Finale:
                    RideFinale();
                    break;
                case PlaygroundSection.FinishPool:
                    Speed = Approach(Speed, 7f, 21f * dt);
                    X = Math.Min(PlaygroundEpilogue.Start, X + Speed * dt);
                    FollowSurface();
                    if (Section == PlaygroundSection.Epilogue) Cue?.Invoke("bounce");
                    break;
                case PlaygroundSection.Epilogue:
                    RideEpilogue();
                    break;
                default:
                    float target = Section == PlaygroundSection.Spiral ? 23f :
                        Section == PlaygroundSection.Castle ? 21f : 34f;
                    float slope = (PlaygroundCourse.Height(X) - PlaygroundCourse.Height(X + 0.18f)) / 0.18f;
                    if (PlaygroundCourse.InLoops(X)) target = 37f;
                    else if (Section == PlaygroundSection.Slides) target += Math.Max(-5f, Math.Min(5f, slope * 8f));
                    Speed = Approach(Speed, target, 10f * dt);
                    X += Speed * dt;
                    FollowSurface();
                    break;
            }
            RecordCheckpoint();
        }

        private void CrossBridges(float steer, bool invulnerable)
        {
            const float dt = StepSeconds;
            if (openingBridgeEnteredAt < 0f) openingBridgeEnteredAt = Time;
            float target = steer > 0f ? 22f : steer < 0f ? -8f : 0f;
            Speed = Approach(Speed, target, (steer == 0f ? 2f : 19f) * dt);
            X = Math.Max(44f, X + Speed * dt);

            if (Grounded && jumpBuffer > 0f)
            {
                jumpBuffer = 0f;
                Grounded = false;
                VerticalSpeed = 9.8f;
                Cue?.Invoke("jump");
            }

            float surface = PlaygroundCourse.Height(X);
            if (Grounded)
            {
                Y = surface;
            }
            else
            {
                VerticalSpeed -= 22f * dt;
                Y += VerticalSpeed * dt;
                if (VerticalSpeed < 0f && Y <= surface)
                {
                    FollowSurface();
                    Cue?.Invoke("land");
                }
            }

            if (!invulnerable && Hurt <= 0f)
            {
                for (int i = 0; i < PlaygroundCourse.Cannons.Length; i++)
                {
                    float phase = PlaygroundCourse.CannonPhase(i, OpeningBridgeTime);
                    float x = PlaygroundCourse.Cannons[i];
                    float y = PlaygroundCourse.Height(x) + PlaygroundCourse.BallHeight(phase);
                    if (phase <= 1.1f && Math.Abs(X - x) < 0.64f && Math.Abs(Y + 0.68f - y) < 0.82f)
                    {
                        Hits++;
                        Hurt = 0.95f;
                        Speed = -4.5f;
                        Grounded = false;
                        VerticalSpeed = 3.5f;
                        Cue?.Invoke("hit");
                        if (Hits == 3) Lose();
                        break;
                    }
                }
            }

            if (!Lost && X >= PlaygroundCourse.Launch)
            {
                X = PlaygroundCourse.Launch;
                FollowSurface();
                Cue?.Invoke("bounce");
            }
        }

        private void Bounce()
        {
            const float duration = 1.85f;
            const float arc = 16f;
            flightStart += StepSeconds;
            flight = Math.Max(0f, Math.Min(1f, (flightStart - 0.09f) / duration));
            X = PlaygroundCourse.Launch + (PlaygroundCourse.CastleStart - PlaygroundCourse.Launch) * flight;
            Y = PlaygroundCourse.Height(X) + 4f * arc * flight * (1f - flight);
            VerticalSpeed = (PlaygroundCourse.CastleHeight - PlaygroundCourse.Height(PlaygroundCourse.Launch)
                + 4f * arc * (1f - 2f * flight)) / duration;
            Grounded = flight <= 0f;
            Speed = (PlaygroundCourse.CastleStart - PlaygroundCourse.Launch) / duration;
            if (flight >= 1f)
            {
                FollowSurface();
                Cue?.Invoke("land");
            }
        }

        private void RideExtension()
        {
            PlaygroundSection section = Section;
            float previousX = X;
            float previousY = Y;
            float end;
            switch (section)
            {
                case PlaygroundSection.MegaLoop:
                    end = PlaygroundCourse.SideBounceStart;
                    float crestDistance = Math.Max(0f, Math.Abs(X - PlaygroundCourse.MegaArcTop) - 0.12f);
                    if (X < PlaygroundCourse.MegaArcStart)
                        Speed = Approach(Speed, 33f, 46f * StepSeconds);
                    else if (X <= PlaygroundCourse.MegaArcTop)
                        Speed = 0.95f + 28f * (float)Math.Sqrt(Math.Min(1f, crestDistance / 12f));
                    else
                        Speed = 0.95f + 48f * (float)Math.Sqrt(Math.Min(1f, crestDistance / 12f));
                    break;
                case PlaygroundSection.SideBounces:
                    end = PlaygroundCourse.LoopTubeStart;
                    Speed = 25f;
                    break;
                case PlaygroundSection.LoopTube:
                    end = PlaygroundCourse.SprintStart;
                    Speed = 34f;
                    break;
                default:
                    end = PlaygroundCourse.BreakawayStart;
                    Speed = Approach(Speed, FastTubeSpeed, 30f * StepSeconds);
                    break;
            }

            float progressStep = Speed * StepSeconds;
            if (section == PlaygroundSection.MegaLoop)
            {
                const float sample = 0.025f;
                float next = X + sample;
                float dx = PlaygroundCourse.WorldX(next) - PlaygroundCourse.WorldX(X);
                float dy = PlaygroundCourse.Height(next) - PlaygroundCourse.Height(X);
                float dz = PlaygroundCourse.Depth(next) - PlaygroundCourse.Depth(X);
                float worldPerProgress = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / sample;
                progressStep /= Math.Max(1f, worldPerProgress);
            }
            X = Math.Min(end, X + progressStep);
            if (Section == PlaygroundSection.Breakaway)
                Speed = PlaygroundCourse.BreakawayRunSpeed;
            FollowSurface();
            if (Section == PlaygroundSection.SideBounces)
            {
                float distance = X - PlaygroundCourse.SideBounceStart;
                flight = distance / 15f % 1f;
                Grounded = false;
                VerticalSpeed = (Y - previousY) / StepSeconds;
                if (section != Section || (int)(distance / 15f) != (int)((previousX - PlaygroundCourse.SideBounceStart) / 15f))
                    Cue?.Invoke("bounce");
            }
        }

        private void RunExtension(float steer, bool invulnerable)
        {
            bool onBreakaway = Section == PlaygroundSection.Breakaway;
            float ground = onBreakaway ? PlaygroundCourse.BreakawayHeight : PlaygroundCourse.SprintHeight;
            float target = steer < 0f ? 0f : steer > 0f ? 32f : 24f;
            if (onBreakaway)
                target = Math.Min(target, Hurt > 0f ? 13f : PlaygroundCourse.BreakawayRunSpeed);
            Speed = Approach(Speed, target, (Hurt > 0f ? 15f : 35f) * StepSeconds);
            float start = onBreakaway ? PlaygroundCourse.BreakawayStart : PlaygroundCourse.SprintStart;
            float end = onBreakaway ? PlaygroundFinale.Start : PlaygroundCourse.FastTubeStart;
            X = Math.Min(end, Math.Max(start, X + Speed * StepSeconds));

            if (Grounded && jumpBuffer > 0f)
            {
                jumpBuffer = 0f;
                Grounded = false;
                VerticalSpeed = onBreakaway ? 11.6f : 10.4f;
                Cue?.Invoke("jump");
            }
            if (!Grounded)
            {
                VerticalSpeed -= 31f * StepSeconds;
                Y += VerticalSpeed * StepSeconds;
                if (VerticalSpeed < 0f && Y <= ground)
                {
                    Y = ground;
                    VerticalSpeed = 0f;
                    Grounded = true;
                    Cue?.Invoke("land");
                }
            }

            if (onBreakaway)
                CheckBreakaway(invulnerable);
            else if (!invulnerable && Hurt <= 0f && Array.Exists(PlaygroundCourse.Triangles,
                triangle => Y - ground < PlaygroundCourse.TriangleTop(X - triangle)))
            {
                Hits++;
                Hurt = 0.72f;
                Speed = -6.5f;
                Grounded = false;
                VerticalSpeed = 2.8f;
                Cue?.Invoke("trip");
                if (Hits >= 3) Lose();
            }

            if (!Lost && X >= end)
            {
                FollowSurface();
                if (onBreakaway) Cue?.Invoke("launch");
            }
        }

        private void RideFinale()
        {
            int segment = PlaygroundFinale.Segment(X);
            float previousY = Y;
            Speed = PlaygroundFinale.RideSpeed(X);
            X = Math.Min(PlaygroundFinale.PoolStart, X + Speed * StepSeconds);
            FollowSurface();
            if (Section == PlaygroundSection.FinishPool)
            {
                Cue?.Invoke("splash");
                return;
            }

            int next = PlaygroundFinale.Segment(X);
            Grounded = false;
            VerticalSpeed = (Y - previousY) / StepSeconds;
            flight = PlaygroundFinale.Phase(X);
            if (next != segment)
            {
                FinaleMotion motion = PlaygroundFinale.Motion(X);
                Cue?.Invoke(motion == FinaleMotion.Tube ? "boost" :
                    motion == FinaleMotion.BalloonFlight ? "launch" :
                    motion == FinaleMotion.BallLaunch ? "splash" : "bounce");
            }
        }

        private void RideEpilogue()
        {
            if (X >= PlaygroundEpilogue.Rest)
            {
                NapTime += StepSeconds;
                if (NapTime >= 2.4f) X = PlaygroundEpilogue.Finished;
                return;
            }

            float before = X;
            float previousY = Y;
            float target = X >= PlaygroundEpilogue.RunoutStart
                ? 2f + 18f * Math.Max(0f, (PlaygroundEpilogue.Rest - X) /
                    (PlaygroundEpilogue.Rest - PlaygroundEpilogue.RunoutStart))
                : 22f;
            Speed = Approach(Speed, target, 24f * StepSeconds);
            X = Math.Min(PlaygroundEpilogue.Rest, X + Speed * StepSeconds);
            FollowSurface();
            Grounded = !PlaygroundEpilogue.IsFlight(X);
            if (X >= PlaygroundEpilogue.MatStart && X < PlaygroundEpilogue.RunoutStart)
            {
                float t = (X - PlaygroundEpilogue.MatStart) / 3.9f;
                float hop = t - (float)Math.Floor(t);
                Y += 2.6f * hop * (1f - hop);
                Grounded = hop < 0.09f;
                if ((int)t != (int)((before - PlaygroundEpilogue.MatStart) / 3.9f)) Cue?.Invoke("hop");
            }

            if (X >= PlaygroundEpilogue.MatStart)
            {
                foreach (PlaygroundMatBall ball in matBalls)
                    ball.Tick(X < PlaygroundEpilogue.RunoutStart ? X : float.PositiveInfinity, Y, StepSeconds);
            }

            VerticalSpeed = (Y - previousY) / StepSeconds;
            if (before < PlaygroundEpilogue.SecondLaunch && X >= PlaygroundEpilogue.SecondLaunch ||
                before < PlaygroundEpilogue.MatStart && X >= PlaygroundEpilogue.MatStart)
                Cue?.Invoke("bounce");
            if (X >= PlaygroundEpilogue.Rest)
            {
                Speed = 0f;
                NapTime = StepSeconds;
                Cue?.Invoke("nap");
            }
        }

        private void CheckBreakaway(bool invulnerable)
        {
            for (int i = 0; i < PlaygroundCourse.BreakawayBridges.Length; i++)
            {
                float start = PlaygroundCourse.BreakawayBridges[i];
                if (X < start || X >= start + PlaygroundCourse.BreakawaySpan) continue;
                if (activeBridge != i)
                {
                    activeBridge = i;
                    bridgeEntry[i] = Time;
                    Cue?.Invoke("creak");
                }

                float age = BridgeAge(i);
                if (age >= PlaygroundCourse.BreakawayTime)
                {
                    LostToCollapse = true;
                    Cue?.Invoke("collapse");
                    Lose();
                    return;
                }
                float ballX = PlaygroundCourse.BreakawayBallX(i);
                float ballHeight = PlaygroundCourse.BreakawayBallHeight(Time);
                if (!invulnerable && Hurt <= 0f && Math.Abs(X - ballX) < 0.86f &&
                    Math.Abs(Y - PlaygroundCourse.BreakawayHeight + 0.66f - ballHeight) < 0.82f)
                {
                    Speed = 5f;
                    Hurt = 0.67f;
                    Cue?.Invoke("hit");
                }
                return;
            }
        }

        private void RecordCheckpoint()
        {
            if (Lost) return;
            int reached = X >= PlaygroundEpilogue.Start ? CastleCheckpoint :
                X >= PlaygroundCourse.BreakawayStart ? BreakawayCheckpoint :
                X >= PlaygroundCourse.PoolEnd ? 5 : X >= PlaygroundCourse.PoolStart ? 4 : X >= PlaygroundCourse.SlidesStart ? 3 : X >= PlaygroundCourse.Launch ? 2 : X >= 44f ? 1 : 0;
            if (reached > checkpoint)
            {
                checkpoint = reached;
                CheckpointReached?.Invoke(reached);
            }
        }

        private void FollowSurface()
        {
            Y = PlaygroundCourse.Height(X);
            VerticalSpeed = 0f;
            Grounded = true;
        }

        private void Lose()
        {
            Lost = true;
            Speed = 0f;
            Cue?.Invoke("lose");
        }

        public void Retry()
        {
            X = checkpoint == CastleCheckpoint ? PlaygroundEpilogue.Start :
                checkpoint == BreakawayCheckpoint ? PlaygroundCourse.BreakawayStart :
                checkpoint == 5 ? PlaygroundCourse.PoolEnd : checkpoint == 4 ? PlaygroundCourse.PoolStart : checkpoint == 3 ? PlaygroundCourse.SlidesStart : checkpoint == 2 ? PlaygroundCourse.Launch : checkpoint == 1 ? 44f : PlaygroundCourse.SlideEntry;
            Speed = checkpoint == BreakawayCheckpoint ? PlaygroundCourse.BreakawayRunSpeed : checkpoint == 0 ? 23f : checkpoint >= 4 ? 4f : 16f;
            NapTime = 0f;
            openingBridgeEnteredAt = -1f;
            foreach (PlaygroundMatBall ball in matBalls) ball.Reset();
            activeBridge = -1;
            LostToCollapse = false;
            for (int i = 0; i < bridgeEntry.Length; i++) bridgeEntry[i] = -1f;
            Hits = 0;
            Hurt = Time = LoseTime = flight = flightStart = jumpBuffer = 0f;
            Lost = false;
            FollowSurface();
        }

        private static float Approach(float value, float target, float delta) =>
            value < target ? Math.Min(target, value + delta) : Math.Max(target, value - delta);
    }

    public static class PlaygroundQaPilot
    {
        public static bool Jump(PlaygroundRun run)
        {
            if (!run.Grounded) return false;
            switch (run.Section)
            {
                case PlaygroundSection.Bridges:
                    return Array.Exists(PlaygroundCourse.Cannons, x => x - run.X >= 2.8f && x - run.X <= 3.1f);
                case PlaygroundSection.Sprint:
                    return Array.Exists(PlaygroundCourse.Triangles, x => x - run.X >= 4.4f && x - run.X <= 4.8f);
                case PlaygroundSection.Breakaway:
                    for (int i = 0; i < PlaygroundCourse.BreakawayBridges.Length; i++)
                    {
                        float distance = PlaygroundCourse.BreakawayBallX(i) - run.X;
                        if (distance >= PlaygroundCourse.BreakawayJumpLead &&
                            distance < PlaygroundCourse.BreakawayJumpLead + 0.4f) return true;
                    }
                    return false;
                default:
                    return false;
            }
        }
    }

    public static class PlaygroundMobileCameraFraming
    {
        public static float HalfHeight(float aspect) => Math.Max(5.1f, 5.7f / Math.Max(0.35f, aspect));
        public static float CrestFocus(float progress)
        {
            float weight = Math.Max(0f, 1f - Math.Abs(progress - PlaygroundCourse.MegaArcTop) / 13f);
            return weight * weight * (3f - 2f * weight);
        }

        public static float Blend(float dt) => 1f - (float)Math.Exp(-7.5f * dt);
    }
}
