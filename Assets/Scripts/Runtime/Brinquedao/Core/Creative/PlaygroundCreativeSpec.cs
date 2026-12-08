namespace YunaLegend.Brinquedao.Core
{
    public readonly struct PlaygroundCreativeSpec
    {
        public readonly PlaygroundCreativeKind Kind;
        public readonly float Start, End, Gate;
        public PlaygroundCreativeSpec(PlaygroundCreativeKind kind, float start, float end, float gate)
        {
            Kind = kind;
            Start = start;
            End = end;
            Gate = gate;
        }
    }
}
