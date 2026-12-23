namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Piloto QA determinístico do Ato I (seção 9 do AGENTS.md): dirige a
    /// máquina de estados pela sequência inteira do ato sobre a grade
    /// oficial e sonda os checkpoints como dados. Não conhece Unity nem o
    /// palco: prova que o Core sustenta o ato de ponta a ponta — entrada,
    /// música, travessia de <see cref="TheatreActOneCheckpoints.TraversalBars"/>
    /// compassos e conclusão — e que transições fora de ordem são recusadas.
    /// </summary>
    public sealed class TheatreQaPilot
    {
        private readonly TheatreActOneMachine machine;
        private readonly BeatClock clock;

        public TheatreQaPilot()
            : this(new TheatreActOneMachine(), new BeatClock(BeatGrid.Official))
        {
        }

        public TheatreQaPilot(TheatreActOneMachine machine, BeatClock clock)
        {
            this.machine = machine;
            this.clock = clock;
        }

        /// <summary>Primeira falha encontrada na condução; vazio se nenhuma.</summary>
        public string Failure { get; private set; } = string.Empty;

        /// <summary>Etapas verificadas na última condução completa.</summary>
        public int VerifiedSteps { get; private set; }

        /// <summary>Verdadeiro quando a última condução terminou sem falha.</summary>
        public bool IsVerified => Failure.Length == 0 && VerifiedSteps > 0;

        public TheatreActOneState State => machine.State;

        public void Reset()
        {
            Failure = string.Empty;
            VerifiedSteps = 0;
        }

        /// <summary>
        /// Conduz o ato inteiro a partir do estado atual da máquina (que deve
        /// estar em Entering). Retorna false e registra <see cref="Failure"/>
        /// na primeira sonda que não bater.
        /// </summary>
        public bool DriveActOne()
        {
            Reset();

            if (!Probe(machine.State == TheatreActOneState.Entering,
                    "estado inicial deveria ser Entering, mas é " + machine.State))
            {
                return false;
            }

            if (!Probe(TheatreActOneCheckpoints.Start.State == machine.State,
                    "checkpoint ato1-inicio não casa com o estado inicial"))
            {
                return false;
            }

            if (!Probe(machine.TryStartMusic(), "TryStartMusic recusado a partir de Entering"))
            {
                return false;
            }

            if (!Probe(clock.BeatIndexAt(0.0) == 0 && clock.BarIndexAt(0.0) == 0,
                    "a grade deveria ancorar a batida 0 no compasso 0"))
            {
                return false;
            }

            if (!Probe(machine.TryBeginTraversal(), "TryBeginTraversal recusado a partir de MusicStarts"))
            {
                return false;
            }

            if (!WalkTraversal())
            {
                return false;
            }

            if (!Probe(machine.TryComplete(), "TryComplete recusado a partir de Traversal"))
            {
                return false;
            }

            if (!Probe(TheatreActOneCheckpoints.End.State == machine.State,
                    "checkpoint ato1-fim não casa com o estado final"))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Sonda negativa: numa máquina nova, concluir ou começar a travessia
        /// antes da música tem que ser recusado sem mudar o estado.
        /// </summary>
        public bool ProbeOutOfOrderRefused()
        {
            var fresh = new TheatreActOneMachine();

            if (fresh.TryComplete() || fresh.TryBeginTraversal())
            {
                Failure = "transição fora de ordem foi aceita a partir de Entering";
                return false;
            }

            if (fresh.State != TheatreActOneState.Entering)
            {
                Failure = "transição recusada mudou o estado da máquina";
                return false;
            }

            return true;
        }

        private bool WalkTraversal()
        {
            int bars = TheatreActOneCheckpoints.TraversalBars;

            for (int bar = 0; bar < bars; bar++)
            {
                double t = clock.TimeOfBar(bar);
                if (clock.BarIndexAt(t) != bar)
                {
                    Failure = "BarIndexAt(TimeOfBar(" + bar + ")) deveria ser " + bar +
                              ", mas é " + clock.BarIndexAt(t);
                    return false;
                }

                VerifiedSteps++;
            }

            double endTime = clock.TimeOfBar(bars);
            int expectedBeats = bars * clock.Grid.BeatsPerBar;
            if (clock.BeatIndexAt(endTime) != expectedBeats)
            {
                Failure = "fim da travessia deveria ser a batida " + expectedBeats +
                          ", mas é " + clock.BeatIndexAt(endTime);
                return false;
            }

            if (TheatreActOneCheckpoints.End.BarIndex != bars)
            {
                Failure = "checkpoint ato1-fim deveria ancorar no compasso " + bars +
                          ", mas ancora em " + TheatreActOneCheckpoints.End.BarIndex;
                return false;
            }

            VerifiedSteps++;
            return true;
        }

        private bool Probe(bool condition, string failure)
        {
            if (!condition)
            {
                Failure = failure;
                return false;
            }

            VerifiedSteps++;
            return true;
        }
    }
}
