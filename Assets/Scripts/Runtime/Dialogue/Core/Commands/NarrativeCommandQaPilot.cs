using System.Collections.Generic;

namespace YunaLegend.Dialogue.Core
{
    /// <summary>Pure, bounded hardware-probe script. Only the opt-in runtime bridge emits these requests.</summary>
    public sealed class NarrativeCommandQaPilot
    {
        private sealed class ProbeState
        {
            public string Context;
            public int Index;
            public double Since;
            public bool Requested;
        }
        private readonly Dictionary<string, ProbeState> states = new Dictionary<string, ProbeState>();
        private static readonly string[] Desktop = { "pointer", "pointer_hold", "enter", "space" };
        private static readonly string[] Mobile = { "touch", "touch_hold", "enter", "space" };
        private static readonly string[] Retry = { "pointer", "enter", "space", "r" };

        public string Observe(string kind, string context, double time, bool mobile)
        {
            if (kind == "Skip")
            {
                return null;
            }
            if (!states.TryGetValue(kind, out ProbeState state))
            {
                state = new ProbeState { Context = context, Since = time };
                states.Add(kind, state);
            }
            if (state.Context != context)
            {
                state.Context = context;
                state.Since = time;
                state.Requested = false;
            }
            if (state.Requested || state.Index >= Desktop.Length || time - state.Since < 0.35)
            {
                return null;
            }
            state.Requested = true;
            return kind == "Retry" && !mobile ? Retry[state.Index] : (mobile ? Mobile[state.Index] : Desktop[state.Index]);
        }

        public void Accepted(string kind, string context, double time)
        {
            if (states.TryGetValue(kind, out ProbeState state) && state.Context == context && state.Requested)
            {
                state.Index++;
                state.Since = time;
                state.Requested = false;
            }
        }
    }
}
