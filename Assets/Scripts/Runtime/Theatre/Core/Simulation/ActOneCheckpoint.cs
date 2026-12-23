namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Checkpoint do Ato I como dado puro: id estável, ordem na sequência,
    /// estado da máquina em que ele é alcançado e compasso da grade em que
    /// ele se ancora (o checkpoint da música ancora na batida 0 da grade).
    /// </summary>
    public readonly struct ActOneCheckpoint
    {
        public ActOneCheckpoint(string id, int order, TheatreActOneState state, int barIndex)
        {
            Id = id;
            Order = order;
            State = state;
            BarIndex = barIndex;
        }

        public string Id { get; }

        public int Order { get; }

        public TheatreActOneState State { get; }

        public int BarIndex { get; }
    }
}
