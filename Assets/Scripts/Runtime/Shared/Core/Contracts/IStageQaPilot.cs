namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Opt-in deterministic QA Auto-Play pilot contract for any stage bounded context.
    /// </summary>
    public interface IStageQaPilot<in TRun, out TInput>
    {
        void Reset();

        TInput Decide(TRun run, float dt);
    }
}
