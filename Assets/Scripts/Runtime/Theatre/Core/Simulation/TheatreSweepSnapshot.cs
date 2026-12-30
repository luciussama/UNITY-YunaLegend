namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Instantâneo puro do facho de luz frontal do palco em um instante do BeatClock.
    /// </summary>
    public readonly struct TheatreSweepSnapshot
    {
        public TheatreSweepSnapshot(
            TheatreSweepPhase phase,
            int beatInCycle,
            double phaseProgress,
            float centerX,
            float minX,
            float maxX)
        {
            Phase = phase;
            BeatInCycle = beatInCycle;
            PhaseProgress = phaseProgress;
            CenterX = centerX;
            MinX = minX;
            MaxX = maxX;
        }

        public TheatreSweepPhase Phase { get; }

        public int BeatInCycle { get; }

        /// <summary>Progresso normalizado (0..1) dentro da subfase atual (Warning ou Sweeping).</summary>
        public double PhaseProgress { get; }

        public float CenterX { get; }

        public float MinX { get; }

        public float MaxX { get; }

        public bool IsActive
        {
            get { return Phase != TheatreSweepPhase.Off; }
        }
    }
}
