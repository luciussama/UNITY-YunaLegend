using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Regras puras do Ato I v2 ("a cena tem relógio"), derivadas exclusivamente
    /// de <see cref="BeatClock"/>, <see cref="TheatreActOneState"/> e
    /// <see cref="TheatreActOneCheckpoints"/> sem dependências da Unity:
    /// - Ciclo de 8 batidas do facho frontal (1 aviso + 2 varredura E→D + 5 apagado);
    /// - Detecção de "Vista!" apenas em Traversal + grounded no piso + dentro da faixa varrida
    ///   (segura em Entering, sobre mobília e dentro do lugar iluminado da saída);
    /// - Olhar da maestrina para trás a cada 4 compassos por 2 batidas;
    /// - Timeout aos 32 compassos (TraversalBars) com retorno ao checkpoint ato1-musica.
    /// </summary>
    public static class TheatreActOneClockRules
    {
        public const int SweepCycleBeats = 8;
        public const int SweepWarningBeats = 1;
        public const int SweepActiveBeats = 2;
        public const int SweepOffBeats = 5;

        /// <summary>Centro inicial do facho na frente do palco (diante da casinha, à direita do spawn -10,6).</summary>
        public const float DefaultSweepStartX = -8.6f;

        /// <summary>Centro final do facho na frente do palco (diante das atrizes, antes da escadinha).</summary>
        public const float DefaultSweepEndX = 2.2f;

        /// <summary>Meia-largura da faixa varrida pelo facho no chão do palco.</summary>
        public const float DefaultSweepHalfWidth = 1.15f;

        /// <summary>A partir deste X (o lugar iluminado dela na saída), a Yuna já está segura.</summary>
        public const float SafeHerSpotMinX = 9.8f;

        public const int MaestrinaLookBackPeriodBars = 4;
        public const int MaestrinaLookBackDurationBeats = 2;

        public static TheatreSweepSnapshot EvaluateSweep(
            TheatreActOneState state,
            BeatClock clock,
            double musicTimeSeconds,
            float sweepStartX = DefaultSweepStartX,
            float sweepEndX = DefaultSweepEndX,
            float beamHalfWidth = DefaultSweepHalfWidth)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            // Entering (antes da musica) e ActComplete (ja chegou) nao tem facho.
            if (state != TheatreActOneState.Traversal)
            {
                return new TheatreSweepSnapshot(
                    TheatreSweepPhase.Off,
                    beatInCycle: 0,
                    phaseProgress: 0.0,
                    centerX: sweepStartX,
                    minX: sweepStartX - beamHalfWidth,
                    maxX: sweepStartX + beamHalfWidth);
            }

            double beatPosition = clock.BeatPositionAt(musicTimeSeconds);
            if (beatPosition < 0.0)
            {
                return new TheatreSweepSnapshot(
                    TheatreSweepPhase.Off,
                    beatInCycle: 0,
                    phaseProgress: 0.0,
                    centerX: sweepStartX,
                    minX: sweepStartX - beamHalfWidth,
                    maxX: sweepStartX + beamHalfWidth);
            }

            double cycleIndex = Math.Floor(beatPosition / SweepCycleBeats);
            double posInCycle = beatPosition - (cycleIndex * SweepCycleBeats);
            int beatInCycle = (int)Math.Floor(posInCycle);
            if (beatInCycle < 0)
            {
                beatInCycle = 0;
            }
            else if (beatInCycle >= SweepCycleBeats)
            {
                beatInCycle = SweepCycleBeats - 1;
            }

            if (posInCycle < SweepWarningBeats)
            {
                double warnProgress = Clamp01(posInCycle / SweepWarningBeats);
                return new TheatreSweepSnapshot(
                    TheatreSweepPhase.Warning,
                    beatInCycle,
                    warnProgress,
                    sweepStartX,
                    sweepStartX - beamHalfWidth,
                    sweepStartX + beamHalfWidth);
            }

            double sweepEndBeat = SweepWarningBeats + SweepActiveBeats;
            if (posInCycle < sweepEndBeat)
            {
                double sweepProgress = Clamp01((posInCycle - SweepWarningBeats) / SweepActiveBeats);
                float centerX = sweepStartX + (sweepEndX - sweepStartX) * (float)sweepProgress;
                return new TheatreSweepSnapshot(
                    TheatreSweepPhase.Sweeping,
                    beatInCycle,
                    sweepProgress,
                    centerX,
                    centerX - beamHalfWidth,
                    centerX + beamHalfWidth);
            }

            double offProgress = Clamp01((posInCycle - sweepEndBeat) / SweepOffBeats);
            return new TheatreSweepSnapshot(
                TheatreSweepPhase.Off,
                beatInCycle,
                offProgress,
                sweepEndX,
                sweepEndX - beamHalfWidth,
                sweepEndX + beamHalfWidth);
        }

        public static bool IsPlayerSpotted(
            TheatreActOneState state,
            BeatClock clock,
            double musicTimeSeconds,
            float playerX,
            bool isGroundedOnStageFloor,
            bool isOnFurniture,
            float sweepStartX = DefaultSweepStartX,
            float sweepEndX = DefaultSweepEndX,
            float beamHalfWidth = DefaultSweepHalfWidth,
            float safeHerSpotMinX = SafeHerSpotMinX)
        {
            if (state != TheatreActOneState.Traversal)
            {
                return false;
            }

            if (isOnFurniture || !isGroundedOnStageFloor)
            {
                return false;
            }

            if (playerX >= safeHerSpotMinX)
            {
                return false;
            }

            TheatreSweepSnapshot sweep = EvaluateSweep(
                state,
                clock,
                musicTimeSeconds,
                sweepStartX,
                sweepEndX,
                beamHalfWidth);

            if (sweep.Phase != TheatreSweepPhase.Sweeping)
            {
                return false;
            }

            return playerX >= sweep.MinX && playerX <= sweep.MaxX;
        }

        public static bool IsMaestrinaLookingBack(
            TheatreActOneState state,
            BeatClock clock,
            double musicTimeSeconds)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (state != TheatreActOneState.Traversal)
            {
                return false;
            }

            int bar = clock.BarIndexAt(musicTimeSeconds);
            if (bar <= 0 || bar >= TheatreActOneCheckpoints.TraversalBars)
            {
                return false;
            }

            if (bar % MaestrinaLookBackPeriodBars != 0)
            {
                return false;
            }

            int beatInBar = clock.BeatInBarAt(musicTimeSeconds);
            return beatInBar >= 0 && beatInBar < MaestrinaLookBackDurationBeats;
        }

        public static bool HasTraversalTimedOut(
            TheatreActOneState state,
            BeatClock clock,
            double musicTimeSeconds)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (state != TheatreActOneState.Traversal)
            {
                return false;
            }

            return clock.BarIndexAt(musicTimeSeconds) >= TheatreActOneCheckpoints.TraversalBars;
        }

        public static ActOneCheckpoint ResolveRetryCheckpoint()
        {
            return TheatreActOneCheckpoints.MusicStart;
        }

        private static double Clamp01(double value)
        {
            if (value < 0.0)
            {
                return 0.0;
            }

            if (value > 1.0)
            {
                return 1.0;
            }

            return value;
        }
    }
}
