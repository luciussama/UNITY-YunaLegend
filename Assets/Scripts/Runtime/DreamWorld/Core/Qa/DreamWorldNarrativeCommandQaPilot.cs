namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Opt-in control audit: starts at the real mud checkpoint and waits for a natural cockroach strike.</summary>
    public sealed class DreamWorldNarrativeCommandQaPilot
    {
        private bool sawStrike;
        public bool Complete { get; private set; }
        public int InitialCheckpointIndex => DreamWorldConfig.MudEscapeCheckpointIndex;

        public DreamWorldInput Read(DreamWorldSimulation simulation)
        {
            if (simulation == null || Complete)
            {
                return DreamWorldInput.None;
            }
            if (simulation.CockroachStrikeCount > 0)
            {
                sawStrike = true;
            }
            if (sawStrike && simulation.Phase == DreamWorldPhase.Grounded && simulation.CockroachStrikeCount == 0)
            {
                Complete = true;
                return DreamWorldInput.None;
            }
            if (simulation.Phase == DreamWorldPhase.Grounded && !sawStrike
                && simulation.X < DreamWorldConfig.MudEscapeSafeEntryX + 12f)
            {
                return new DreamWorldInput(1f, 0f, false);
            }
            return DreamWorldInput.None;
        }
    }
}
