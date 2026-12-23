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
                    return to == TheatreActOneState.ActComplete;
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
            return TryTransition(TheatreActOneState.Traversal);
        }

        public bool TryComplete()
        {
            return TryTransition(TheatreActOneState.ActComplete);
        }

        public bool TryReset()
        {
            if (State != TheatreActOneState.MusicStarts && State != TheatreActOneState.Traversal)
            {
                return false;
            }

            return Apply(TheatreActOneState.Entering);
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
