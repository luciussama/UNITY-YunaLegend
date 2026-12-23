using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Grade de batidas da fase "A Grande Peça" (Teatro).
    /// Valores oficiais medidos da faixa aprovada por Sérgio em 2026-12-23
    /// ("Flower House Baroque Theme (Circus Prog Cover)", variante 1):
    /// 117,42 BPM nominais, período de batida de 0,5108 s e compasso 4/4 de
    /// 2,0432 s. O período é a fonte de verdade do relógio; o BPM é o valor
    /// nominal medido (60 / 0,5108 = 117,46, dentro do desvio mediano de
    /// ~93 ms da faixa gerada). O offset (âncora) é parâmetro de cada trecho:
    /// é o instante, no relógio de quem chama, em que a batida 0 acontece.
    /// </summary>
    public readonly struct BeatGrid
    {
        public const double OfficialBpm = 117.42;
        public const double OfficialBeatPeriodSeconds = 0.5108;
        public const int OfficialBeatsPerBar = 4;
        public const double DefaultHitWindowSeconds = 0.200;
        public const double EasyHitWindowSeconds = 0.300;

        public BeatGrid(double beatPeriodSeconds, int beatsPerBar, double anchorOffsetSeconds)
        {
            if (beatPeriodSeconds <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(beatPeriodSeconds));
            }

            if (beatsPerBar <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(beatsPerBar));
            }

            BeatPeriodSeconds = beatPeriodSeconds;
            BeatsPerBar = beatsPerBar;
            AnchorOffsetSeconds = anchorOffsetSeconds;
        }

        public double BeatPeriodSeconds { get; }

        public int BeatsPerBar { get; }

        public double AnchorOffsetSeconds { get; }

        public double BarDurationSeconds
        {
            get { return BeatPeriodSeconds * BeatsPerBar; }
        }

        public double Bpm
        {
            get { return 60.0 / BeatPeriodSeconds; }
        }

        public static BeatGrid Official
        {
            get { return new BeatGrid(OfficialBeatPeriodSeconds, OfficialBeatsPerBar, 0.0); }
        }

        public BeatGrid WithAnchor(double anchorOffsetSeconds)
        {
            return new BeatGrid(BeatPeriodSeconds, BeatsPerBar, anchorOffsetSeconds);
        }

        public static double HitWindowFor(TheatreDifficulty difficulty)
        {
            return difficulty == TheatreDifficulty.Easy
                ? EasyHitWindowSeconds
                : DefaultHitWindowSeconds;
        }
    }
}
