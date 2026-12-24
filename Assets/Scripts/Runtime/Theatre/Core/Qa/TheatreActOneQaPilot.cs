namespace YunaLegend.Theatre.Core
{
    public readonly struct TheatreActOneQaObservation
    {
        public TheatreActOneQaObservation(
            TheatreActOneState state,
            double musicTimeSeconds,
            float playerX,
            float playerY,
            bool isGroundedOnStageFloor,
            bool isOnFurniture)
        {
            State = state;
            MusicTimeSeconds = musicTimeSeconds;
            PlayerX = playerX;
            PlayerY = playerY;
            IsGroundedOnStageFloor = isGroundedOnStageFloor;
            IsOnFurniture = isOnFurniture;
        }

        public TheatreActOneState State { get; }

        public double MusicTimeSeconds { get; }

        public float PlayerX { get; }

        public float PlayerY { get; }

        public bool IsGroundedOnStageFloor { get; }

        public bool IsOnFurniture { get; }
    }

    public readonly struct TheatreActOneQaCommand
    {
        public TheatreActOneQaCommand(float moveAxis, bool jumpPressed)
        {
            MoveAxis = moveAxis;
            JumpPressed = jumpPressed;
        }

        public float MoveAxis { get; }

        public bool JumpPressed { get; }

        public static TheatreActOneQaCommand Idle
        {
            get { return new TheatreActOneQaCommand(0f, false); }
        }
    }

    /// <summary>Deterministic rhythm pilot; negative scenarios are injected by the opt-in adapter.</summary>
    public sealed class TheatreActOneQaPilot
    {
        public const int WaitingBeats = 2;
        private readonly BeatClock clock;
        private readonly string scenario;
        private int lastCommandBeat;
        private int firstBeat;
        private bool auditAttempted;

        public TheatreActOneQaPilot(BeatClock clock = null, string scenario = null)
        {
            this.clock = clock ?? new BeatClock(BeatGrid.Official);
            this.scenario = scenario;
            Reset();
        }

        public void Reset()
        {
            lastCommandBeat = -1;
            firstBeat = -1;
        }

        public TheatreActOneQaCommand Decide(TheatreActOneQaObservation obs, float dt)
        {
            if (obs.State != TheatreActOneState.Traversal)
            {
                return TheatreActOneQaCommand.Idle;
            }
            int beat = clock.BeatIndexAt(obs.MusicTimeSeconds);
            double phase = clock.PhaseInBeatAt(obs.MusicTimeSeconds);
            int waitBeats = scenario == "omission" || scenario == "wait" ? 24 : WaitingBeats;
            if (firstBeat < 0)
            {
                bool first = beat >= waitBeats && phase < 0.14;
                if (first)
                {
                    firstBeat = beat;
                    lastCommandBeat = beat;
                }
                return new TheatreActOneQaCommand(0f, first);
            }
            // Each jump ends on a support. Leave a full quiet beat between
            // commands, so QA proves the permanent resting state too.
            int gapBeats = firstBeat == lastCommandBeat && waitBeats == 24 ? 24 : 2;
            if (beat < lastCommandBeat + gapBeats || !obs.IsOnFurniture)
            {
                return TheatreActOneQaCommand.Idle;
            }
            if (!auditAttempted && scenario == "offbeat")
            {
                bool wrong = phase >= 0.45 && phase <= 0.55;
                if (wrong)
                {
                    auditAttempted = true;
                }
                return new TheatreActOneQaCommand(0f, wrong);
            }
            bool jump = phase < 0.14;
            if (jump)
            {
                lastCommandBeat = beat;
            }
            return new TheatreActOneQaCommand(0f, jump);
        }
    }
}
