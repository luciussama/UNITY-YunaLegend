namespace YunaLegend.Brinquedao.Core
{
    public readonly struct PlaygroundTrampolineSpec
    {
        public readonly float Station;
        public readonly float Width;
        public readonly float RollDegrees;

        public PlaygroundTrampolineSpec(float station, float width, float rollDegrees = 0f)
        {
            Station = station;
            Width = width;
            RollDegrees = rollDegrees;
        }
    }
}
