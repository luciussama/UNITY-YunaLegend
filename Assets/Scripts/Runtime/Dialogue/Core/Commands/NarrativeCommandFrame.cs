namespace YunaLegend.Dialogue.Core
{
    public readonly struct NarrativeCommandFrame
    {
        public bool Advance { get; }
        public bool Confirm { get; }
        public bool Skip { get; }

        public NarrativeCommandFrame(bool advance, bool confirm, bool skip)
        {
            Advance = advance;
            Confirm = confirm;
            Skip = skip;
        }
    }
}
