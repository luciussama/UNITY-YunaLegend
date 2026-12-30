using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Máquina de estados pura do Ato I. Transições fora da ordem são
    /// recusadas (retornam false) sem mudar o estado: Entering →
    /// MusicStarts → Traversal → ActComplete. TryReset volta a Entering a
    /// partir de MusicStarts ou Traversal (retry do ato); de ActComplete ou
    /// do próprio Entering, é recusado.
    /// </summary>
    public sealed class TheatreActOneMachine
    {
        public TheatreActOneMachine()
        {
            State = TheatreActOneState.Entering;
        }

        public TheatreActOneState State { get; private set; }

        public event Action<TheatreActOneState, TheatreActOneState> StateChanged;

        public static bool CanTransition(TheatreActOneState from, TheatreActOneState to)
        {
            switch (from)
            {
                case TheatreActOneState.Entering:
                    return to == TheatreActOneState.MusicStarts || to == TheatreActOneState.Approach;
                case TheatreActOneState.Approach:
                    return to == TheatreActOneState.Dialogue;
                case TheatreActOneState.Dialogue:
                    return to == TheatreActOneState.MusicStarts;
                case TheatreActOneState.Falling:
                    return to == TheatreActOneState.Disturbance;
                case TheatreActOneState.MusicStarts:
                    return to == TheatreActOneState.Traversal;
                case TheatreActOneState.Sliding:
                    return to == TheatreActOneState.ActComplete;
                case TheatreActOneState.Traversal:
                    return to == TheatreActOneState.Sliding || to == TheatreActOneState.ActComplete || to == TheatreActOneState.Disturbance;
                case TheatreActOneState.Disturbance:
                    return to == TheatreActOneState.Traversal;
                default:
                    return false;
            }
        }

        public bool TryStartMusic()
        {
            return TryTransition(TheatreActOneState.MusicStarts);
        }

        public bool TryBeginTraversal()
        {
            if (State != TheatreActOneState.MusicStarts)
            {
                return false;
            }
            ResetWaiting();
            return TryTransition(TheatreActOneState.Traversal);
        }

        public bool TryComplete()
        {
            return TryTransition(TheatreActOneState.ActComplete);
        }

        public bool TryReset()
        {
            if (State != TheatreActOneState.MusicStarts && State != TheatreActOneState.Traversal && State != TheatreActOneState.Disturbance)
            {
                return false;
            }

            RespawnJumpIndex = 0;
            ResetWaiting();
            return Apply(TheatreActOneState.Entering);
        }

        public float SlidingElapsedSeconds { get; private set; }

        public bool AdvanceSliding(float dt)
        {
            if (State != TheatreActOneState.Sliding)
            {
                return false;
            }
            SlidingElapsedSeconds = Math.Min(TheatreCurtainSlide.DurationSeconds,
                SlidingElapsedSeconds + Math.Max(0f, dt));
            if (SlidingElapsedSeconds + 0.00001f < TheatreCurtainSlide.DurationSeconds)
            {
                return false;
            }
            SlidingElapsedSeconds = TheatreCurtainSlide.DurationSeconds;
            return Apply(TheatreActOneState.ActComplete);
        }

        private void StartSlide()
        {
            RespawnJumpIndex = TheatreCurtainSlide.EntryIndex;
            SlidingElapsedSeconds = 0f;
            Apply(TheatreActOneState.Sliding);
        }

        private float disturbanceAge;
        public int MusicRestartRevision { get; private set; }

        public int AutoLaunchBeatIndex { get; private set; } = -1;

        public int RequiredBeatIndex { get; private set; } = 1;
        public int JumpCount { get; private set; }

        /// <summary>
        /// Índice do apoio onde o respawn acontece: 0 (início) ou o último
        /// checkpoint alcançado (18/36/54 ou cortina). Atualizado no
        /// pouso sobre um apoio-checkpoint; TryReset volta a 0.
        /// </summary>
        public int RespawnJumpIndex { get; private set; }
        public bool TraversalStarted { get; private set; }
        public int FirstInputBeatIndex { get; private set; } = -1;
        public bool JumpInProgress { get; private set; }
        public bool IsWaiting => State == TheatreActOneState.Traversal && !JumpInProgress;
        public bool AutoWalk => false;
        public bool RouteSupportsEnabled => State != TheatreActOneState.Falling;

        private void ResetWaiting()
        {
            AutoLaunchBeatIndex = -1;
            TraversalStarted = false;
            JumpInProgress = false;
            FirstInputBeatIndex = -1;
            RequiredBeatIndex = 1;
            JumpCount = RespawnJumpIndex;
        }
        public bool DialogueSeen { get; private set; }
        public int DialogueIndex { get; private set; }
        public float PhaseAge { get; private set; }

        public void AdvanceOpening(float dt)
        {
            PhaseAge += Math.Max(0f, dt);
            if (State == TheatreActOneState.Entering && PhaseAge >= 2f)
            {
                Apply(TheatreActOneState.Approach);
            }
            else if (State == TheatreActOneState.Approach && PhaseAge >= 1.1f)
            {
                Apply(DialogueSeen ? TheatreActOneState.MusicStarts : TheatreActOneState.Dialogue);
            }
        }

        public bool AdvanceDialogue()
        {
            if (State != TheatreActOneState.Dialogue) return false;
            DialogueIndex++;
            if (DialogueIndex >= 7)
            {
                DialogueSeen = true;
                Apply(TheatreActOneState.MusicStarts);
            }
            return true;
        }

        public TheatreLandingResult ReportJumpInput(double time)
        {
            return ReportJumpInput(time, TheatreRhythmRules.LandingWindowSeconds);
        }

        public TheatreLandingResult ReportJumpInput(double time, double windowSeconds)
        {
            if (State != TheatreActOneState.Traversal) return TheatreLandingResult.Ignored;
            var clock = new BeatClock(BeatGrid.Official);
            var result = TheatreRhythmRules.ClassifyInput(clock, time, windowSeconds);
            if (result == TheatreLandingResult.OffBeat)
            {
                Apply(TheatreActOneState.Falling);
                return result;
            }
            if (JumpInProgress || JumpCount >= TheatreCurtainSlide.EntryIndex)
            {
                return TheatreLandingResult.Ignored;
            }
            int beat = (int)Math.Round(clock.BeatPositionAt(time));
            if (TraversalStarted && beat < RequiredBeatIndex)
            {
                return TheatreLandingResult.Ignored;
            }
            if (!TraversalStarted)
            {
                FirstInputBeatIndex = beat;
                TraversalStarted = true;
            }
            AutoLaunchBeatIndex = -1;
            JumpInProgress = true;
            JumpCount++;
            RequiredBeatIndex = beat + 1;
            return TheatreLandingResult.OnBeat;
        }

        public void ReportJumpLanded()
        {
            if (State != TheatreActOneState.Traversal)
            {
                return;
            }
            JumpInProgress = false;
            if (TheatreRhythmRoute.IsCheckpoint(JumpCount))
            {
                RespawnJumpIndex = JumpCount;
            }
            if (TheatreCurtainSlide.IsEntry(JumpCount))
            {
                StartSlide();
                return;
            }
            if (TheatreRhythmRoute.IsDrum(JumpCount) && JumpCount < TheatreRhythmRoute.Count - 1)
            {
                AutoLaunchBeatIndex = RequiredBeatIndex + 1;
            }
        }

        public bool TryAutoLaunch(double time)
        {
            if (!IsWaiting || AutoLaunchBeatIndex < 0) return false;
            var clock = new BeatClock(BeatGrid.Official);
            if (time + 1e-9 < clock.TimeOfBeat(AutoLaunchBeatIndex)) return false;
            int beat = (int)Math.Round(clock.BeatPositionAt(time));
            if (beat < AutoLaunchBeatIndex) return false;
            AutoLaunchBeatIndex = -1;
            JumpInProgress = true;
            JumpCount++;
            RequiredBeatIndex = beat + 1;
            if (!TraversalStarted)
            {
                TraversalStarted = true;
                FirstInputBeatIndex = beat;
            }
            return true;
        }

        // Compatibility API: the clock never turns silence into a failure.
        public bool AdvanceTraversal(double time)
        {
            return false;
        }

        public bool ReportStageFloor()
        {
            if (IsWaiting)
            {
                return false;
            }
            if (State == TheatreActOneState.Traversal) Apply(TheatreActOneState.Falling);
            if (State != TheatreActOneState.Falling) return false;
            disturbanceAge = 0f;
            return Apply(TheatreActOneState.Disturbance);
        }

        public TheatreLandingResult ReportLanding(double time, bool stageFloor)
        {
            if (!stageFloor)
            {
                ReportJumpLanded();
                return TheatreLandingResult.Ignored;
            }
            return ReportStageFloor() ? TheatreLandingResult.StageFloor : TheatreLandingResult.Ignored;
        }

        public bool AdvanceDisturbance(float dt)
        {
            if (State != TheatreActOneState.Disturbance || dt <= 0f)
            {
                return false;
            }
            disturbanceAge += dt;
            if (disturbanceAge + 0.00001f < TheatreRhythmRules.DisturbanceSeconds)
            {
                return false;
            }
            ResetWaiting();
            MusicRestartRevision++;
            Apply(TheatreActOneState.Traversal);
            if (TheatreCurtainSlide.IsEntry(RespawnJumpIndex)) StartSlide();
            return true;
        }

        private bool TryTransition(TheatreActOneState target)
        {
            if (!CanTransition(State, target))
            {
                return false;
            }

            return Apply(target);
        }

        private bool Apply(TheatreActOneState target)
        {
            TheatreActOneState previous = State;
            State = target;
            PhaseAge = 0f;
            StateChanged?.Invoke(previous, target);
            return true;
        }
    }
}
