using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Relógio de batida puro da fase do Teatro. Converte instantes (no
    /// relógio de quem chama: dspTime, tempo de áudio ou tempo desde o Play)
    /// para batida, compasso e fase usando uma <see cref="BeatGrid"/>.
    /// Não conhece UnityEngine: quem chama fornece o tempo já traduzido.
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
            return (timeSeconds - Grid.AnchorOffsetSeconds) / Grid.BeatPeriodSeconds;
        }

        /// <summary>Índice da batida que contém o instante (piso). Antes da âncora, é negativo.</summary>
        public int BeatIndexAt(double timeSeconds)
        {
            return (int)Math.Floor(BeatPositionAt(timeSeconds));
        }

        /// <summary>Índice do compasso que contém o instante.</summary>
        public int BarIndexAt(double timeSeconds)
        {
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
            double position = BeatPositionAt(timeSeconds);
            double phase = position - Math.Floor(position);
            return phase;
        }

        /// <summary>Instante exato da batida indicada, no relógio de quem chama.</summary>
        public double TimeOfBeat(int beatIndex)
        {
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
    }
}
