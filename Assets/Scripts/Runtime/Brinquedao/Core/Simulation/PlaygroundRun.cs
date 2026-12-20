using System;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundRun
    {
        public const float StepSeconds = 1f / 120f;
        // Balanceamento 2026-12-20 (auditoria item 5): limiar de hits 3 no Normal
        // e 5 no Easy; teto de velocidade pos-acerto de bola 18 (era 13).
        public const int NormalHitLimit = 3;
        public const int EasyHitLimit = 5;
        public const float PostHitSpeedCap = 18f;
        private const int BreakawayCheckpoint = 6;
        private const int CastleCheckpoint = 7;

        // Checkpoints-bandeira (pedido do jogador, 2026-12-20): apenas 2 dos 12
        // checkpoints restauram (zeram os Hits) e sao desenhados com bandeira no
        // cenario; os demais sao so posicao de retomada. Bandeiras: 6 = entrada
        // da ponte Breakaway (BreakawayStart) e 10 = inicio do sprint final da
        // secao Creative (WeaveStart, onde comeca o FinalSprint).
        public const int BreakawayFlagCheckpoint = BreakawayCheckpoint;
        public const int FinalSprintFlagCheckpoint = 10;
        public static readonly System.Collections.Generic.IReadOnlyList<int> FlagCheckpoints =
            new[] { BreakawayFlagCheckpoint, FinalSprintFlagCheckpoint };
        public static bool IsFlagCheckpoint(int index) =>
            index == BreakawayFlagCheckpoint || index == FinalSprintFlagCheckpoint;

        // Assistencia oculta (pedido do jogador, 2026-12-20): 3 Lose no mesmo
        // trecho (checkpoint ativo) ligam os parametros Easy so naquele trecho
        // na 4a tentativa, sem aviso; alcancar um checkpoint novo desliga.
        // Nao existe no Easy explicito (o jogador ja escolheu o modo facil).
        public const int AssistLoseThreshold = 3;
        private const int MatBallCount = 44;
        private readonly PlaygroundMatBall[] matBalls = new PlaygroundMatBall[MatBallCount];
        public System.Collections.Generic.IReadOnlyList<PlaygroundMatBall> MatBalls => matBalls;
        public float NapTime { get; private set; }
        private int finaleSegment = -1;
        private float openingBridgeEnteredAt = -1f;
        public float OpeningBridgeTime => openingBridgeEnteredAt < 0f ? 0f : Time - openingBridgeEnteredAt;
        private float jumpBuffer;
        private float flight;
        private float flightStart;
        private int checkpoint;
        // Hits gravados ao alcancar o checkpoint ativo: o Retry apos um Lose
        // restaura exatamente esse valor (nem zera de graca num checkpoint de
        // posicao, nem acumula hits de tentativas anteriores).
        private int hitsAtCheckpoint;
        private readonly float[] bridgeEntry = { -1f, -1f, -1f };
        private int activeBridge = -1;
        public bool LostToCollapse { get; private set; }
        public float CollapseOriginY { get; private set; }
        public bool CollapseFinished => LostToCollapse && Y < CollapseOriginY - 40f;
        public float BridgeAge(int bridge) => bridgeEntry[bridge] < 0f ? -1f : Time - bridgeEntry[bridge];

        public float X { get; private set; }
        public float Y { get; private set; } = PlaygroundCourse.Height(0f);
        public float Speed { get; private set; } = 7f;
        public float VerticalSpeed { get; private set; }
        public float Time { get; private set; }
        public float Hurt { get; private set; }
        public int Hits { get; private set; }
        public bool EasyMode { get; }
        public int Checkpoint => checkpoint;
        public int SegmentLoseCount { get; private set; }
        public bool AssistActive { get; private set; }
        // Parametros Easy valem no Easy explicito ou com a assistencia oculta
        // ativa no trecho; a assistencia nao zera Hits (so bandeira zera),
        // mas o HitLimit maior da margem para concluir o trecho.
        public bool UsesEasyParams => EasyMode || AssistActive;
        public int HitLimit => UsesEasyParams ? EasyHitLimit : NormalHitLimit;
        public float BreakawayTimeLimit => PlaygroundCourse.BreakawayTimeFor(UsesEasyParams);
        public float EffectiveCannonPeriod(int index) => PlaygroundCourse.CannonPeriod(index, UsesEasyParams);
        public bool Grounded { get; private set; } = true;
        public bool Lost { get; private set; }
        public float LoseTime { get; private set; }
        public float BouncePhase => flight;
        public PlaygroundSection Section => PlaygroundCourse.Section(X);
        public event Action<int> CheckpointReached;
        public event Action<string> Cue;
        public event Action<int> CreativeNotePlayed;
        public PlaygroundCreativeProgress Creative { get; private set; }
        public bool EchoLeap { get; private set; }

        public PlaygroundRun(int savedCheckpoint = 0, bool easyMode = false)
        {
            EasyMode = easyMode;
            for (int i = 0; i < matBalls.Length; i++)
                matBalls[i] = new PlaygroundMatBall(PlaygroundEpilogue.MatStart + 1.35f + i * 0.86f);
            checkpoint = Math.Max(0, Math.Min(11, savedCheckpoint));
            Retry();
        }

        public void Tick(float steer, bool jump, bool invulnerable = false)
        {
            const float dt = StepSeconds;
            Time += dt;
            if (Lost)
            {
                LoseTime += dt;
                if (LostToCollapse)
                {
                    Grounded = false;
                    VerticalSpeed -= 31f * dt;
                    Y += VerticalSpeed * dt;
                }
                return;
            }
            if (Section == PlaygroundSection.Finished) return;

            Hurt = Math.Max(0f, Hurt - dt);
            jumpBuffer = jump ? 0.12f : Math.Max(0f, jumpBuffer - dt);
            Speed = EchoLeap
                ? Math.Max(-PlaygroundMomentum.MaxSpeed, Math.Min(PlaygroundMomentum.MaxSpeed, Speed + steer * 3f * dt))
                : PlaygroundMomentum.Step(X, Speed, steer, !Grounded && !PlaygroundCourse.InLoops(X), Hurt > 0f);
            switch (Section)
            {
                case PlaygroundSection.Bridges:
                    CrossBridges(steer, invulnerable);
                    break;
                case PlaygroundSection.Trampolines:
                    Bounce();
                    break;
                case PlaygroundSection.BallPit:
                    X = Math.Max(0f, X + Speed * dt);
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
                    if (Speed > 18f) Speed = 18f;
                    X = Math.Min(PlaygroundEpilogue.Start, X + Speed * dt);
                    FollowSurface();
                    if (Section == PlaygroundSection.Epilogue) Cue?.Invoke("bounce");
                    break;
                case PlaygroundSection.Creative:
                    TickCreative();
                    break;
                case PlaygroundSection.Epilogue:
                    RideEpilogue();
                    break;
                default:
                    X = Math.Max(0f, X + PlaygroundMomentum.ProgressStep(X, Speed));
                    UpdateGroundMotion(PlaygroundCourse.Height(X));
                    break;
            }
            RecordCheckpoint();
        }

        private void CrossBridges(float steer, bool invulnerable)
        {
            const float dt = StepSeconds;
            if (openingBridgeEnteredAt < 0f) openingBridgeEnteredAt = Time;
            X = Math.Max(0f, X + Speed * dt);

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
                    float phase = PlaygroundCourse.CannonPhase(i, OpeningBridgeTime, UsesEasyParams);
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
                        if (Hits >= HitLimit) Lose();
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
            if (Grounded && Speed <= 0f)
            {
                X = Math.Max(0f, X + Speed * StepSeconds);
                FollowSurface();
                return;
            }
            if (Grounded)
            {
                flightStart += StepSeconds;
                if (flightStart < PlaygroundTrampolineSurface.ContactDelay)
                {
                    X = PlaygroundCourse.Launch;
                    Y = PlaygroundCourse.Height(X) - PlaygroundTrampolineSurface.Compression(flightStart);
                    return;
                }
                Speed = Math.Max(23f, Speed);
            }
            float previousY = Y;
            X = Math.Min(PlaygroundCourse.CastleStart, X + Speed * StepSeconds);
            flight = Math.Max(0f, Math.Min(1f, (X - PlaygroundCourse.Launch) /
                (PlaygroundCourse.CastleStart - PlaygroundCourse.Launch)));
            Y = PlaygroundCourse.Height(X) + 64f * flight * (1f - flight);
            VerticalSpeed = (Y - previousY) / StepSeconds;
            Grounded = false;
            if (X >= PlaygroundCourse.CastleStart)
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
            float end = section == PlaygroundSection.MegaLoop ? PlaygroundCourse.SideBounceStart :
                section == PlaygroundSection.SideBounces ? PlaygroundCourse.LoopTubeStart :
                section == PlaygroundSection.LoopTube ? PlaygroundCourse.SprintStart : PlaygroundCourse.BreakawayStart;
            X = Math.Max(0f, Math.Min(end, X + PlaygroundMomentum.ProgressStep(X, Speed)));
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
            if (onBreakaway && Hurt > 0f && Speed > PostHitSpeedCap) Speed = PostHitSpeedCap;
            float end = onBreakaway ? PlaygroundFinale.Start : PlaygroundCourse.FastTubeStart;
            X = Math.Min(end, Math.Max(0f, X + Speed * StepSeconds));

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
                if (Hits >= HitLimit) Lose();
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
            if (segment != finaleSegment && Speed > 0f)
            {
                if (PlaygroundFinale.Motion(X) != FinaleMotion.Tube)
                    Speed = Math.Max(Speed, PlaygroundFinale.RideSpeed(X));
                finaleSegment = segment;
            }
            X = Math.Max(0f, Math.Min(PlaygroundFinale.PoolStart, X + Speed * StepSeconds));
            FollowSurface();
            if (Section == PlaygroundSection.FinishPool)
            {
                Cue?.Invoke("splash");
                return;
            }

            int next = PlaygroundFinale.Segment(X);
            Grounded = PlaygroundFinale.Motion(X) == FinaleMotion.Tube;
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
                if (NapTime >= PlaygroundNapCinematic.TotalDuration) X = PlaygroundEpilogue.Finished;
                return;
            }

            if (Grounded && Speed == 0f && PlaygroundEpilogue.IsFlight(X))
            {
                return;
            }
            float before = X;
            float previousY = Y;
            if (PlaygroundEpilogue.IsFlight(X) && Grounded && Speed > 0f)
            {
                Speed = Math.Max(Speed, 22f);
            }
            X = Math.Min(PlaygroundEpilogue.Rest, X + Speed * StepSeconds);
            FollowSurface();
            Grounded = !PlaygroundEpilogue.IsFlight(X);
            if (X >= PlaygroundEpilogue.MatStart && X < PlaygroundEpilogue.MatEnd)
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
                    ball.Tick(X < PlaygroundEpilogue.MatEnd ? X : float.PositiveInfinity, Y, StepSeconds);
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

        private void TickCreative()
        {
            bool chargedBefore = Creative.Echo.Solved;
            float previous = X;
            X = Creative.Move(previous, X + Speed * StepSeconds, Y - PlaygroundEpilogue.MatHeight);
            if (Creative.Parcel.Pushing) Speed = Math.Sign(Speed) * Math.Min(Math.Abs(Speed), 5f);
            float support = Creative.SupportHeight(X, Y);
            if (Grounded && Y > support + 0.05f) Grounded = false;
            UpdateGroundMotion(support);
            Creative.Tick(X, Grounded);
            if (PlaygroundCreativeCatalog.At(X).Kind == PlaygroundCreativeKind.Weave)
            {
                if (Creative.FinalSprint.TryTriggerSpring(X, Grounded, StepSeconds))
                {
                    Grounded = false;
                    jumpBuffer = 0f;
                    Speed = Math.Max(Speed, PlaygroundCreativeCatalog.FinalSpringMinSpeed);
                    VerticalSpeed = PlaygroundCreativeCatalog.FinalSpringVerticalSpeed;
                    Cue?.Invoke("bounce");
                }
                else if (Creative.FinalSprint.TryBumpHurdle(previous, X, Y - PlaygroundEpilogue.MatHeight))
                {
                    Grounded = false;
                    Speed = Math.Max(14f, Speed * 0.72f);
                    VerticalSpeed = Math.Max(VerticalSpeed, 9.2f);
                    Cue?.Invoke("bounce");
                }
            }
            if (EchoLeap && Grounded) EchoLeap = false;
            if (!chargedBefore && Creative.Echo.Solved)
            {
                EchoLeap = true;
                Grounded = false;
                jumpBuffer = 0f;
                Speed = PlaygroundCreativeCatalog.EchoLaunchSpeed;
                VerticalSpeed = PlaygroundCreativeCatalog.EchoLaunchVerticalSpeed;
                Cue?.Invoke("launch");
            }
            if (Grounded && PlaygroundCreativeCatalog.At(X).Kind == PlaygroundCreativeKind.Echo)
                Y = Creative.Echo.SupportHeight(X);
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
                if (age >= BreakawayTimeLimit)
                {
                    LostToCollapse = true;
                    CollapseOriginY = Y;
                    Grounded = false;
                    VerticalSpeed = Math.Min(0f, VerticalSpeed);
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
            int reached = X >= PlaygroundCreativeCatalog.End ? 11 :
                X >= PlaygroundCreativeCatalog.WeaveStart ? 10 :
                X >= PlaygroundCreativeCatalog.ParcelStart ? 9 :
                X >= PlaygroundCreativeCatalog.Start ? 8 :
                X >= PlaygroundEpilogue.Start ? CastleCheckpoint :
                X >= PlaygroundCourse.BreakawayStart ? BreakawayCheckpoint :
                X >= PlaygroundCourse.PoolEnd ? 5 : X >= PlaygroundCourse.PoolStart ? 4 : X >= PlaygroundCourse.SlidesStart ? 3 : X >= PlaygroundCourse.Launch ? 2 : X >= 44f ? 1 : 0;
            if (reached > checkpoint)
            {
                checkpoint = reached;
                // Bandeiras (e o Easy explicito, por generosidade do modo)
                // zeram os Hits; checkpoints de posicao apenas gravam o
                // valor atual para o Retry ser justo e deterministico.
                if (EasyMode || IsFlagCheckpoint(reached)) Hits = 0;
                hitsAtCheckpoint = Hits;
                // Trecho novo: a assistencia oculta desliga e o contador de
                // Lose recomeca do zero.
                SegmentLoseCount = 0;
                AssistActive = false;
                CheckpointReached?.Invoke(reached);
            }
        }

        private void UpdateGroundMotion(float surface)
        {
            if (PlaygroundCourse.InLoops(X))
            {
                FollowSurface();
                return;
            }
            if (Grounded && jumpBuffer > 0f)
            {
                jumpBuffer = 0f;
                Grounded = false;
                VerticalSpeed = 12.4f;
                Cue?.Invoke("jump");
            }
            if (Grounded)
            {
                Y = surface;
                return;
            }
            VerticalSpeed -= 25f * StepSeconds;
            Y += VerticalSpeed * StepSeconds;
            if (VerticalSpeed <= 0f && Y <= surface)
            {
                Y = surface;
                VerticalSpeed = 0f;
                Grounded = true;
                Cue?.Invoke("land");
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
            // Assistencia oculta: apos 3 Lose no mesmo trecho, a proxima
            // tentativa roda com parametros Easy so neste trecho (sem aviso
            // ao jogador). No Easy explicito nao ha assistencia.
            if (!EasyMode)
            {
                SegmentLoseCount++;
                if (SegmentLoseCount >= AssistLoseThreshold) AssistActive = true;
            }
            Cue?.Invoke("lose");
        }

        public void Retry()
        {
            X = checkpoint >= 11 ? PlaygroundCreativeCatalog.End :
                checkpoint == 10 ? PlaygroundCreativeCatalog.WeaveStart :
                checkpoint == 9 ? PlaygroundCreativeCatalog.ParcelStart :
                checkpoint == 8 ? PlaygroundCreativeCatalog.Start :
                checkpoint == CastleCheckpoint ? PlaygroundEpilogue.Start :
                checkpoint == BreakawayCheckpoint ? PlaygroundCourse.BreakawayStart - 6f :
                checkpoint == 5 ? PlaygroundCourse.PoolEnd : checkpoint == 4 ? PlaygroundCourse.PoolStart : checkpoint == 3 ? PlaygroundCourse.SlidesStart : checkpoint == 2 ? PlaygroundCourse.Launch : checkpoint == 1 ? 44f : PlaygroundCourse.SlideEntry;
            EchoLeap = false;
            Creative = new PlaygroundCreativeProgress(checkpoint);
            Creative.NotePlayed += note => CreativeNotePlayed?.Invoke(note);
            Speed = 0f;
            finaleSegment = -1;
            NapTime = 0f;
            openingBridgeEnteredAt = -1f;
            foreach (PlaygroundMatBall ball in matBalls) ball.Reset();
            activeBridge = -1;
            LostToCollapse = false;
            CollapseOriginY = 0f;
            for (int i = 0; i < bridgeEntry.Length; i++) bridgeEntry[i] = -1f;
            // Retry restaura os Hits gravados no checkpoint ativo (0 numa
            // bandeira, o valor de chegada num checkpoint de posicao). A
            // assistencia oculta e o contador de Lose do trecho persistem
            // entre tentativas — e assim que a 4a tentativa fica mais facil.
            Hits = hitsAtCheckpoint;
            Hurt = Time = LoseTime = flight = flightStart = jumpBuffer = 0f;
            Lost = false;
            FollowSurface();
        }

    }

}
