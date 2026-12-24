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
        private readonly BeatClock clock;
        private readonly string scenario;
        private int lastCommandBeat;
        private bool auditAttempted;

        public TheatreActOneQaPilot(BeatClock clock = null, string scenario = null)
        {
            this.clock = clock ?? new BeatClock(BeatGrid.Official);
            this.scenario = scenario;
            Reset();
        }

        public void Reset()
        {
            lastCommandBeat = 0;
        }

        public TheatreActOneQaCommand Decide(TheatreActOneQaObservation obs, float dt)
        {
            if (obs.State != TheatreActOneState.Traversal)
            {
                return TheatreActOneQaCommand.Idle;
            }
            int beat = clock.BeatIndexAt(obs.MusicTimeSeconds);
            double phase = clock.PhaseInBeatAt(obs.MusicTimeSeconds);
            if (!auditAttempted && (scenario == "omission" || scenario == "floor"))
            {
                if (obs.MusicTimeSeconds > clock.TimeOfBeat(1) + TheatreRhythmRules.LandingWindowSeconds)
                {
                    auditAttempted = true;
                    lastCommandBeat = 1;
                }
                return new TheatreActOneQaCommand(1f, false);
            }
            if (!auditAttempted && scenario == "offbeat")
            {
                // Before the first required window, ensuring this is an input error rather than omission.
                bool wrongPress = obs.MusicTimeSeconds >= clock.TimeOfBeat(1) - 0.24
                    && obs.MusicTimeSeconds <= clock.TimeOfBeat(1) - 0.19;
                if (wrongPress)
                {
                    auditAttempted = true;
                }
                return new TheatreActOneQaCommand(1f, wrongPress);
            }
            bool jump = beat >= 1 && beat > lastCommandBeat && phase < 0.14;
            if (jump)
            {
                lastCommandBeat = beat;
            }
            return new TheatreActOneQaCommand(1f, jump);
        }
    }
}
