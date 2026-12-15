namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Input sampling port allowing a stage Composition Root to swap player input and QA pilots cleanly.
    /// </summary>
    public interface IStageInputSource<out TInput>
    {
        TInput Sample(float dt);
    }
}
