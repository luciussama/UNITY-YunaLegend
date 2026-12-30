using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Grade de batidas da fase "A Grande Peça" (Teatro).
    /// Valores oficiais medidos da faixa aprovada por Sérgio em 2026-12-24
    /// (arranjo circo/fanfarra do tema da FlowerHouse, variante 1 do Suno,
    /// song 1dbfc6b5-b8f8-4fb0-9086-8c803a554ec8): 112,35 BPM reais (o Suno
    /// não entregou os 120 pedidos), período nominal de batida de 0,5341 s e
    /// compasso 4/4 de 2,1364 s. O loop em Resources foi cortado nas
    /// fronteiras dos compassos 1→57 da faixa (119,664 s).
    ///
    /// v4.7 (decisão de Sérgio em 2026-12-25, após o playtest do v4.6):
    /// a grade oficial deixou de ser a constante — a faixa desvia dela em
    /// ~70 ms na mediana e passa de 200 ms (a janela de acerto inteira) em
    /// 46 batidas do loop, então tocar em cima da batida ouvida era julgado
    /// erro. A grade oficial agora é a MEDIDA: OfficialBeatTimesSeconds traz
    /// os 228 tempos reais de batida dentro do loop (coordenadas do arquivo
    /// de loop, extraídos do beat tracking da faixa), e o BeatClock resolve
    /// índice, fase e janela por essa tabela, repetida a cada
    /// OfficialLoopDurationSeconds. O período constante segue como valor
    /// nominal (referência e física do pulo) e como comportamento das
    /// grades sem tabela. O offset (âncora) é parâmetro de cada trecho: é
    /// o instante, no relógio de quem chama, em que a batida 0 acontece.
    /// Quirk conhecido: a emenda do loop tem intervalo de 0,151 s entre a
    /// última batida (119,563) e a primeira do ciclo seguinte (0,050) — a
    /// tabela espelha o áudio como ele é.
    /// </summary>
    public readonly struct BeatGrid
    {
        public const double OfficialBpm = 112.35;
        public const double OfficialBeatPeriodSeconds = 0.5341;
        public const int OfficialBeatsPerBar = 4;
        public const double DefaultHitWindowSeconds = 0.200;
        public const double EasyHitWindowSeconds = 0.300;
        public const double OfficialLoopDurationSeconds = 119.664;

        /// <summary>Tempos medidos das batidas do loop oficial, em segundos no arquivo de loop.</summary>
        public static readonly double[] OfficialBeatTimesSeconds =
        {
            0.0500, 0.5840, 1.0950, 1.6060, 2.1160, 2.6270,
            3.1380, 3.6490, 4.1600, 4.6710, 5.1810, 5.6920,
            6.2030, 6.7140, 7.2480, 7.7590, 8.2700, 8.8040,
            9.3380, 9.8490, 10.3590, 10.8700, 11.3810, 11.8920,
            12.4030, 12.9370, 13.4240, 13.9350, 14.4460, 14.9800,
            15.4910, 16.0020, 16.5130, 17.0470, 17.5580, 18.0680,
            18.5790, 19.1130, 19.6240, 20.1580, 20.6690, 21.2030,
            21.7140, 22.2250, 22.7360, 23.2470, 23.7570, 24.2910,
            24.8020, 25.3360, 25.8470, 26.3580, 26.8690, 27.3800,
            27.8910, 28.4250, 28.9590, 29.4930, 30.0270, 30.5380,
            31.0720, 31.5820, 32.0930, 32.6270, 33.1380, 33.6720,
            34.2060, 34.7400, 35.2510, 35.7850, 36.2960, 36.8070,
            37.3410, 37.8750, 38.4090, 38.9430, 39.4540, 39.9880,
            40.5220, 41.0330, 41.5440, 42.0550, 42.5890, 43.1230,
            43.6570, 44.1910, 44.7020, 45.2360, 45.7470, 46.2810,
            46.8150, 47.3260, 47.8360, 48.3940, 48.9280, 49.4620,
            49.9730, 50.5070, 51.0410, 51.5750, 52.1090, 52.6430,
            53.1770, 53.6880, 54.2220, 54.7560, 55.2900, 55.8240,
            56.3350, 56.8690, 57.4030, 57.9370, 58.4480, 58.9820,
            59.5160, 60.0500, 60.5840, 61.0950, 61.6290, 62.1630,
            62.6740, 63.2080, 63.7420, 64.2760, 64.8100, 65.3440,
            65.8550, 66.3890, 66.9230, 67.4570, 67.9680, 68.5020,
            69.0360, 69.5700, 70.1040, 70.6380, 71.1730, 71.7070,
            72.2410, 72.7750, 73.3090, 73.8430, 74.3770, 74.9110,
            75.4450, 75.9790, 76.5130, 77.0240, 77.5580, 78.0920,
            78.6260, 79.1600, 79.6940, 80.2280, 80.7390, 81.2730,
            81.8070, 82.3410, 82.8520, 83.3860, 83.9200, 84.4540,
            84.9650, 85.4990, 86.0330, 86.5670, 87.1010, 87.6120,
            88.1460, 88.6800, 89.1910, 89.7250, 90.2590, 90.8170,
            91.3510, 91.8850, 92.4190, 92.9530, 93.4640, 93.9980,
            94.5320, 95.0660, 95.6000, 96.1340, 96.6680, 97.2020,
            97.7360, 98.2700, 98.8040, 99.3380, 99.8490, 100.3830,
            100.9170, 101.4510, 101.9620, 102.4960, 103.0540, 103.5880,
            104.1220, 104.6320, 105.1670, 105.7010, 106.2350, 106.7690,
            107.3030, 107.8370, 108.3710, 108.9050, 109.4390, 109.9730,
            110.5070, 111.0410, 111.5520, 112.0860, 112.6200, 113.1540,
            113.6880, 114.2220, 114.7560, 115.2900, 115.8480, 116.3820,
            116.9160, 117.4270, 117.9610, 118.4950, 119.0290, 119.5630,
        };

        public BeatGrid(double beatPeriodSeconds, int beatsPerBar, double anchorOffsetSeconds)
            : this(beatPeriodSeconds, beatsPerBar, anchorOffsetSeconds, null, 0.0)
        {
        }

        public BeatGrid(double beatPeriodSeconds, int beatsPerBar, double anchorOffsetSeconds, double[] beatTimesSeconds, double loopDurationSeconds)
        {
            if (beatPeriodSeconds <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(beatPeriodSeconds));
            }

            if (beatsPerBar <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(beatsPerBar));
            }

            if (beatTimesSeconds != null && loopDurationSeconds <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(loopDurationSeconds));
            }

            BeatPeriodSeconds = beatPeriodSeconds;
            BeatsPerBar = beatsPerBar;
            AnchorOffsetSeconds = anchorOffsetSeconds;
            BeatTimesSeconds = beatTimesSeconds;
            LoopDurationSeconds = loopDurationSeconds;
        }

        public double BeatPeriodSeconds { get; }

        public int BeatsPerBar { get; }

        public double AnchorOffsetSeconds { get; }

        /// <summary>Tabela de batidas medidas (null = grade constante).</summary>
        public double[] BeatTimesSeconds { get; }

        /// <summary>Duração do ciclo da tabela medida (0 quando não há tabela).</summary>
        public double LoopDurationSeconds { get; }

        public bool UsesMeasuredBeats
        {
            get { return BeatTimesSeconds != null && BeatTimesSeconds.Length > 0; }
        }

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
            get { return new BeatGrid(OfficialBeatPeriodSeconds, OfficialBeatsPerBar, 0.0, OfficialBeatTimesSeconds, OfficialLoopDurationSeconds); }
        }

        public BeatGrid WithAnchor(double anchorOffsetSeconds)
        {
            return new BeatGrid(BeatPeriodSeconds, BeatsPerBar, anchorOffsetSeconds, BeatTimesSeconds, LoopDurationSeconds);
        }

        public static double HitWindowFor(TheatreDifficulty difficulty)
        {
            return difficulty == TheatreDifficulty.Easy
                ? EasyHitWindowSeconds
                : DefaultHitWindowSeconds;
        }
    }
}
