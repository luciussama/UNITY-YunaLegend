using YunaLegend.Shared.Core;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Adapter implementing the global IStageQaPilot contract over DreamWorldQaPilot.
    /// </summary>
    public sealed class DreamWorldQaPilotAdapter : IStageQaPilot<DreamWorldSimulation, DreamWorldInput>
    {
        public void Reset()
        {
        }

        public DreamWorldInput Decide(DreamWorldSimulation run, float dt)
        {
            return DreamWorldQaPilot.ComputeInput(run);
        }
    }
}
