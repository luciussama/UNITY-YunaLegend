namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Stage audio adapter contract for lifecycle pause and mute control.
    /// </summary>
    public interface IStageAudioPort
    {
        bool IsMuted { get; }

        void ToggleMute();

        void SetPaused(bool paused);
    }
}
