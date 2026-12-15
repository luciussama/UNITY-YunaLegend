namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Pure deterministic stage simulation contract shared across bounded contexts.
    /// </summary>
    public interface IStageSimulation<in TInput>
    {
        bool IsComplete { get; }

        float ElapsedSeconds { get; }

        void Reset();

        void Advance(TInput input, float dt);
    }
}
