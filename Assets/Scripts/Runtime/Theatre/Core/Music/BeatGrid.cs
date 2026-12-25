using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Grade de batidas da fase "A Grande Peça" (Teatro).
    /// Valores oficiais medidos da faixa aprovada por Sérgio em 2026-12-24
    /// (arranjo circo/fanfarra do tema da FlowerHouse, variante 1 do Suno,
    /// song 1dbfc6b5-b8f8-4fb0-9086-8c803a554ec8): 112,35 BPM reais (o Suno
    /// não entregou os 120 pedidos), período de batida de 0,5341 s e
    /// compasso 4/4 de 2,1364 s, desvio mediano de ~70 ms da grade
    /// constante — mais estável que a faixa metal anterior (117,42 BPM,
    /// 0,5108 s, ~93 ms), que fica como histórico. O período é a fonte de
    /// verdade do relógio; o BPM é o valor nominal medido. O offset
    /// (âncora) é parâmetro de cada trecho: é o instante, no relógio de
    /// quem chama, em que a batida 0 acontece. O loop em Resources foi
    /// cortado nas fronteiras dos compassos 1→57 da faixa (119,64 s).
    /// </summary>
    public readonly struct BeatGrid
    {
        public const double OfficialBpm = 112.35;
        public const double OfficialBeatPeriodSeconds = 0.5341;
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
