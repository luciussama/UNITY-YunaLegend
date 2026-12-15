namespace YunaLegend.Dialogue.Core
{
    /// <summary>Render-frame semantic pulses survive until one simulation step, without replay or raw-input leakage.</summary>
    public sealed class NarrativeCommandBuffer
    {
        private bool advance;
        private bool confirm;
        private bool skip;

        public void Queue(bool advanceRequested, bool confirmRequested = false, bool skipRequested = false)
        {
            skip |= skipRequested;
            advance |= advanceRequested;
            confirm |= confirmRequested;
        }

        public NarrativeCommandFrame Take()
        {
            var result = new NarrativeCommandFrame(!skip && advance, !skip && confirm, skip);
            Clear();
            return result;
        }

        public void Clear()
        {
            advance = false;
            confirm = false;
            skip = false;
        }
    }
}
