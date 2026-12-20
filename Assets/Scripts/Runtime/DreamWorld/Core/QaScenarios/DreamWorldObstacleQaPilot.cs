using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Bounded opt-in obstacle scenarios; all movement uses the ordinary simulation inputs.</summary>
    public sealed class DreamWorldObstacleQaPilot
    {
        public string Scenario { get; }
        public int InitialCheckpointIndex { get; }
        public bool Complete { get; private set; }
        public bool Failed { get; private set; }
        public string FailureReason { get; private set; } = string.Empty;

        public DreamWorldObstacleQaPilot(string scenario)
        {
            Scenario = (scenario ?? string.Empty).Trim().ToLowerInvariant();
            switch (Scenario)
            {
                case "webs":
                    InitialCheckpointIndex = DreamWorldConfig.GlideCheckpointIndex - 1;
                    break;
                case "glide":
                case "thorn-contact":
                    InitialCheckpointIndex = DreamWorldConfig.GlideCheckpointIndex;
                    break;
                case "shelters":
                    InitialCheckpointIndex = DreamWorldConfig.MudEscapeCheckpointIndex;
                    break;
                default:
                    throw new ArgumentException("Unknown DreamWorld obstacle QA scenario.", nameof(scenario));
            }
        }

        public DreamWorldInput Read(DreamWorldSimulation sim)
        {
            if (sim == null || Complete || Failed)
            {
                return DreamWorldInput.None;
            }
            if (Scenario == "thorn-contact" && sim.Falls > 0 && sim.Phase == DreamWorldPhase.GlideFalling)
            {
                Complete = true;
                return DreamWorldInput.None;
            }
            if (sim.Falls > 0 || sim.Phase == DreamWorldPhase.GameOver
                || (Scenario == "shelters" && sim.CockroachStrikeCount > 0))
            {
                Failed = true;
                FailureReason = "Unexpected obstacle impact at " + sim.Phase;
                return DreamWorldInput.None;
            }
            if (ReachedDestination(sim))
            {
                Complete = true;
                return DreamWorldInput.None;
            }
            if (Scenario == "thorn-contact" && sim.Phase == DreamWorldPhase.Gliding
                && sim.X >= sim.Layout.Thorns[0].X - 300f)
            {
                return new DreamWorldInput(0f, 1f, false);
            }
            return DreamWorldQaPilot.ComputeInput(sim);
        }

        private bool ReachedDestination(DreamWorldSimulation sim)
        {
            switch (Scenario)
            {
                case "webs":
                    return sim.Phase == DreamWorldPhase.Gliding;
                case "glide":
                    return sim.Phase == DreamWorldPhase.NightmareIntro || sim.Phase == DreamWorldPhase.NightmareReveal;
                case "shelters":
                    return sim.Phase == DreamWorldPhase.NightmareFinalCapture || sim.Phase == DreamWorldPhase.Finished;
                default:
                    return false;
            }
        }
    }
}
