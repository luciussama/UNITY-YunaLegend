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
                    return to == TheatreActOneState.MusicStarts;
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

            return Apply(TheatreActOneState.Entering);
        }

        private float disturbanceAge;
        public int MusicRestartRevision { get; private set; }

        public TheatreLandingResult ReportLanding(double musicTimeSeconds, bool stageFloor)
        {
            if (State != TheatreActOneState.Traversal)
            {
                return TheatreLandingResult.Ignored;
            }

            TheatreLandingResult result = TheatreRhythmRules.ClassifyLanding(new BeatClock(BeatGrid.Official), musicTimeSeconds, stageFloor);
            if (result != TheatreLandingResult.OnBeat)
            {
                disturbanceAge = 0f;
                Apply(TheatreActOneState.Disturbance);
            }
            return result;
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
            StateChanged?.Invoke(previous, target);
            return true;
        }
    }
}
