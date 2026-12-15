using System;

namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Thin HUD presentation adapter contract injected into a stage Composition Root.
    /// </summary>
    public interface IStageHudView<in TState>
    {
        event Action OnRestartRequested;

        event Action OnReturnToTitleRequested;

        void Sync(TState state);
    }
}
