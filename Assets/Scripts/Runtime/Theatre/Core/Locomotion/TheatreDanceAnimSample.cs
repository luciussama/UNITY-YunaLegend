namespace YunaLegend.Theatre.Core
{
    public readonly struct TheatreDanceAnimSample
    {
        public TheatreDanceClipId Clip { get; }
        public string StateName { get; }
        public int TriggerKey { get; }
        public bool IsError { get; }
        public bool IsImprov { get; }
        public bool IsBow { get; }
        public double Progress { get; }
        public double Duration { get; }
        public float ClipLengthSeconds { get; }

        public TheatreDanceAnimSample(
            TheatreDanceClipId clip,
            int triggerKey,
            bool isError,
            bool isImprov,
            bool isBow,
            double progress = 0.0,
            double duration = 0.5,
            float clipLengthSeconds = 1.0f,
            string stateNameOverride = null)
        {
            Clip = clip;
            StateName = string.IsNullOrEmpty(stateNameOverride)
                ? TheatreDanceChoreographyState.ClipStateName(clip)
                : stateNameOverride;
            TriggerKey = triggerKey;
            IsError = isError;
            IsImprov = isImprov;
            IsBow = isBow;
            Progress = progress;
            Duration = duration;
            ClipLengthSeconds = clipLengthSeconds;
        }
    }
}
