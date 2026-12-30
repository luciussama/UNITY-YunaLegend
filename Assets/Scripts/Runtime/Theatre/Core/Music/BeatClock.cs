using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Relógio de batida puro da fase do Teatro. Converte instantes (no
    /// relógio de quem chama: dspTime, tempo de áudio ou tempo desde o Play)
    /// para batida, compasso e fase usando uma <see cref="BeatGrid"/>.
    /// Não conhece UnityEngine: quem chama fornece o tempo já traduzido.
    ///
    /// Em grades com tabela medida (v4.7: a grade oficial), índice, fase,
    /// tempos e janelas são resolvidos pelos tempos reais de batida da
    /// faixa, repetidos a cada duração do loop; em grades sem tabela, vale
    /// a matemática da grade constante, sem nenhuma mudança de
    /// comportamento.
    /// </summary>
    public sealed class BeatClock
    {
        private const double WindowEpsilon = 1e-9;

        public BeatClock(BeatGrid grid)
        {
            Grid = grid;
        }

        public BeatGrid Grid { get; }

        /// <summary>Posição contínua na grade: 0 é a batida 0 (âncora).</summary>
        public double BeatPositionAt(double timeSeconds)
        {
            if (Grid.UsesMeasuredBeats)
            {
                int index = BeatIndexAt(timeSeconds);
                return index + PhaseInBeatAt(timeSeconds);
            }

            return (timeSeconds - Grid.AnchorOffsetSeconds) / Grid.BeatPeriodSeconds;
        }

        /// <summary>Índice da batida que contém o instante (piso). Antes da âncora, é negativo.</summary>
        public int BeatIndexAt(double timeSeconds)
        {
            if (Grid.UsesMeasuredBeats)
            {
                return MeasuredBeatIndexAt(timeSeconds);
            }

            return (int)Math.Floor(BeatPositionAt(timeSeconds));
        }

        /// <summary>Índice do compasso que contém o instante.</summary>
        public int BarIndexAt(double timeSeconds)
        {
            if (Grid.UsesMeasuredBeats)
            {
                return FloorDiv(BeatIndexAt(timeSeconds), Grid.BeatsPerBar);
            }

            return (int)Math.Floor(BeatPositionAt(timeSeconds) / Grid.BeatsPerBar);
        }

        /// <summary>Batida dentro do compasso, de 0 a BeatsPerBar - 1.</summary>
        public int BeatInBarAt(double timeSeconds)
        {
            int beat = BeatIndexAt(timeSeconds);
            int mod = beat % Grid.BeatsPerBar;
            return mod < 0 ? mod + Grid.BeatsPerBar : mod;
        }

        /// <summary>Fase dentro da batida atual, de 0 (na batida) a 1 (véspera da próxima).</summary>
        public double PhaseInBeatAt(double timeSeconds)
        {
            if (Grid.UsesMeasuredBeats)
            {
                int index = BeatIndexAt(timeSeconds);
                double start = TimeOfBeat(index);
                double end = TimeOfBeat(index + 1);
                double phase = (timeSeconds - start) / (end - start);
                if (phase < 0.0)
                {
                    return 0.0;
                }

                return phase > 1.0 ? 1.0 : phase;
            }

            double position = BeatPositionAt(timeSeconds);
            double constantPhase = position - Math.Floor(position);
            return constantPhase;
        }

        /// <summary>Instante exato da batida indicada, no relógio de quem chama.</summary>
        public double TimeOfBeat(int beatIndex)
        {
            if (Grid.UsesMeasuredBeats)
            {
                double[] table = Grid.BeatTimesSeconds;
                int count = table.Length;
                int cycle = FloorDiv(beatIndex, count);
                int index = beatIndex - cycle * count;
                return Grid.AnchorOffsetSeconds + cycle * Grid.LoopDurationSeconds + table[index];
            }

            return Grid.AnchorOffsetSeconds + beatIndex * Grid.BeatPeriodSeconds;
        }

        /// <summary>Instante exato do início do compasso indicado.</summary>
        public double TimeOfBar(int barIndex)
        {
            return TimeOfBeat(barIndex * Grid.BeatsPerBar);
        }

        /// <summary>Primeira batida estritamente depois do instante.</summary>
        public double NextBeatTime(double timeSeconds)
        {
            return TimeOfBeat(BeatIndexAt(timeSeconds) + 1);
        }

        /// <summary>Desvio com sinal até a batida mais próxima (negativo = antes dela).</summary>
        public double SignedOffsetFromNearestBeat(double timeSeconds)
        {
            if (Grid.UsesMeasuredBeats)
            {
                int index = BeatIndexAt(timeSeconds);
                double current = TimeOfBeat(index);
                double next = TimeOfBeat(index + 1);
                return timeSeconds - current <= next - timeSeconds
                    ? timeSeconds - current
                    : timeSeconds - next;
            }

            double position = BeatPositionAt(timeSeconds);
            double nearest = Math.Round(position);
            return (position - nearest) * Grid.BeatPeriodSeconds;
        }

        /// <summary>
        /// Verdadeiro quando o instante cai dentro da janela de acerto
        /// (±windowSeconds, bordas incluídas) em torno da batida alvo.
        /// </summary>
        public bool IsWithinHitWindow(double timeSeconds, int targetBeatIndex, double windowSeconds)
        {
            if (windowSeconds < 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            }

            double delta = Math.Abs(timeSeconds - TimeOfBeat(targetBeatIndex));
            return delta <= windowSeconds + WindowEpsilon;
        }

        /// <summary>Verdadeiro quando o instante está dentro da janela da batida mais próxima.</summary>
        public bool IsWithinHitWindowOfNearestBeat(double timeSeconds, double windowSeconds)
        {
            return Math.Abs(SignedOffsetFromNearestBeat(timeSeconds)) <= windowSeconds + WindowEpsilon;
        }

        /// <summary>Janela de acerto da dificuldade na grade oficial (±200 ms Normal; maior no Easy).</summary>
        public bool IsWithinHitWindow(double timeSeconds, int targetBeatIndex, TheatreDifficulty difficulty)
        {
            return IsWithinHitWindow(timeSeconds, targetBeatIndex, BeatGrid.HitWindowFor(difficulty));
        }

        private int MeasuredBeatIndexAt(double timeSeconds)
        {
            double[] table = Grid.BeatTimesSeconds;
            int count = table.Length;
            double local = timeSeconds - Grid.AnchorOffsetSeconds;
            double cycle = Math.Floor(local / Grid.LoopDurationSeconds);
            double within = local - cycle * Grid.LoopDurationSeconds;

            // Último índice da tabela com tempo <= within (busca binária);
            // antes da primeira batida do ciclo, a batida que contém o
            // instante é a última do ciclo anterior (índice local -1).
            int lo = 0;
            int hi = count - 1;
            int found = -1;
            while (lo <= hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (table[mid] <= within + WindowEpsilon)
                {
                    found = mid;
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return (int)cycle * count + found;
        }

        private static int FloorDiv(int value, int divisor)
        {
            int quotient = value / divisor;
            if (value % divisor != 0 && (value < 0) != (divisor < 0))
            {
                quotient--;
            }

            return quotient;
        }
    }
}
