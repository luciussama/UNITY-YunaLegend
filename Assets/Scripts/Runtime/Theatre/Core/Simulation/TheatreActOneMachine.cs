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
                case TheatreActOneState.Traversal:
                    return to == TheatreActOneState.ActComplete || to == TheatreActOneState.Disturbance;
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

            ResetWaiting();
            return Apply(TheatreActOneState.Entering);
        }

        private float disturbanceAge;
        public int MusicRestartRevision { get; private set; }

        public int RequiredBeatIndex { get; private set; } = 1;
        public int JumpCount { get; private set; }
        public bool TraversalStarted { get; private set; }
        public int FirstInputBeatIndex { get; private set; } = -1;
        public bool IsWaiting => State == TheatreActOneState.Traversal && !TraversalStarted;
        public bool AutoWalk => State == TheatreActOneState.Traversal && TraversalStarted;
        public bool RouteSupportsEnabled => State != TheatreActOneState.Falling;

        private void ResetWaiting()
        {
            TraversalStarted = false;
            FirstInputBeatIndex = -1;
            RequiredBeatIndex = 1;
            JumpCount = 0;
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
            if (State != TheatreActOneState.Traversal) return TheatreLandingResult.Ignored;
            if (JumpCount >= TheatreRhythmRoute.Count - 1) return TheatreLandingResult.Ignored;
            var clock = new BeatClock(BeatGrid.Official);
            var result = TheatreRhythmRules.ClassifyInput(clock, time);
            if (IsWaiting)
            {
                if (result != TheatreLandingResult.OnBeat)
                {
                    return TheatreLandingResult.Ignored;
                }
                int firstBeat = (int)Math.Round(clock.BeatPositionAt(time));
                FirstInputBeatIndex = firstBeat;
                TraversalStarted = true;
                JumpCount = 1;
                RequiredBeatIndex = firstBeat + 1;
                return TheatreLandingResult.OnBeat;
            }
            if (result == TheatreLandingResult.OffBeat)
            {
                Apply(TheatreActOneState.Falling);
                return result;
            }
            int nearest = (int)Math.Round(clock.BeatPositionAt(time));
            if (nearest != RequiredBeatIndex) return TheatreLandingResult.Ignored;
            JumpCount++;
            RequiredBeatIndex++;
            return result;
        }

        public bool AdvanceTraversal(double time)
        {
            if (State != TheatreActOneState.Traversal || !TraversalStarted || JumpCount >= TheatreRhythmRoute.Count - 1) return false;
            var clock = new BeatClock(BeatGrid.Official);
            if (time <= clock.TimeOfBeat(RequiredBeatIndex) + 0.150 + 1e-9) return false;
            return Apply(TheatreActOneState.Falling);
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
            if (!stageFloor) return TheatreLandingResult.Ignored;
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
            return Apply(TheatreActOneState.Traversal);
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
