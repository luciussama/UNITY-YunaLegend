using YunaLegend.Shared.Core;

namespace YunaLegend.Arena.Core
{
    /// <summary>
    /// Adapter implementing the global IStageQaPilot contract over ArenaQaPilot.
    /// </summary>
    public sealed class ArenaQaPilotAdapter : IStageQaPilot<ArenaCombatSimulation, ArenaInputState>
    {
        public void Reset()
        {
        }

        public ArenaInputState Decide(ArenaCombatSimulation run, float dt)
        {
            return ArenaQaPilot.ComputeInput(run);
        }
    }
}
