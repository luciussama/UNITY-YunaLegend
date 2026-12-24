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
        // Plan the command ahead of the target beat; physical flight and the hit window stay unchanged.
        public const double CommandLeadSeconds = 0.060;
        private readonly BeatClock clock;
        private readonly string scenario;
        private int target;
        private bool airborne;
        private double lastJumpTime;
        private bool auditAttempted;
        private bool floorAttemptActive;

        public TheatreActOneQaPilot(BeatClock clock = null, string scenario = null)
        {
            this.clock = clock ?? new BeatClock(BeatGrid.Official);
            this.scenario = scenario;
            Reset();
        }

        public void Reset()
        {
            // A checkpoint resets locomotion, not the audit scenario's history.
            if (floorAttemptActive)
            {
                auditAttempted = true;
            }
            target = 0;
            airborne = false;
            lastJumpTime = -10;
            floorAttemptActive = false;
        }

        public TheatreActOneQaCommand Decide(TheatreActOneQaObservation obs, float dt)
        {
            if (obs.State != TheatreActOneState.Traversal)
            {
                if (obs.State == TheatreActOneState.Disturbance && floorAttemptActive)
                {
                    auditAttempted = true;
                }
                return TheatreActOneQaCommand.Idle;
            }

            if (scenario == "floor" && !auditAttempted)
            {
                floorAttemptActive = true;
                return new TheatreActOneQaCommand(1f, false);
            }

            bool grounded = obs.IsOnFurniture || obs.IsGroundedOnStageFloor;
            bool jump = false;
            bool previousFlightFinished = obs.MusicTimeSeconds - lastJumpTime > TheatreRhythmRules.FlightSeconds * 0.7;
            if (grounded && airborne && previousFlightFinished)
            {
                airborne = false;
            }

            double phase = clock.PhaseInBeatAt(obs.MusicTimeSeconds);
            bool offbeatAttempt = scenario == "offbeat" && !auditAttempted;
            bool launchWindow = offbeatAttempt
                ? phase >= 0.39 && phase <= 0.48
                : clock.PhaseInBeatAt(obs.MusicTimeSeconds + CommandLeadSeconds) < 0.09;
            if (grounded && !airborne && previousFlightFinished && launchWindow && target < TheatreRhythmRoute.Count - 1)
            {
                target++;
                lastJumpTime = obs.MusicTimeSeconds;
                airborne = true;
                jump = true;
                if (offbeatAttempt)
                {
                    auditAttempted = true;
                }
            }

            float delta = TheatreRhythmRoute.X(target) - obs.PlayerX;
            double frameTravel = System.Math.Max(0.001, TheatreRhythmRules.MoveSpeed * dt);
            float axis = (float)System.Math.Max(-1.0, System.Math.Min(1.0, delta / frameTravel));
            if (target == TheatreRhythmRoute.Count - 1 && grounded && !airborne)
            {
                axis = 1f;
            }
            return new TheatreActOneQaCommand(axis, jump);
        }
    }
}
