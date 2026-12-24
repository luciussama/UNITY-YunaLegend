namespace YunaLegend.Theatre.Core
{
    public readonly struct TheatreActOneQaObservation
    {
        public TheatreActOneQaObservation(
            TheatreActOneState state,
            double musicTimeSeconds,
            float playerX,
            float playerY,
            bool isGroundedOnStageFloor,
            bool isOnFurniture)
        {
            State = state;
            MusicTimeSeconds = musicTimeSeconds;
            PlayerX = playerX;
            PlayerY = playerY;
            IsGroundedOnStageFloor = isGroundedOnStageFloor;
            IsOnFurniture = isOnFurniture;
        }

        public TheatreActOneState State { get; }

        public double MusicTimeSeconds { get; }

        public float PlayerX { get; }

        public float PlayerY { get; }

        public bool IsGroundedOnStageFloor { get; }

        public bool IsOnFurniture { get; }
    }

    public readonly struct TheatreActOneQaCommand
    {
        public TheatreActOneQaCommand(float moveAxis, bool jumpPressed)
        {
            MoveAxis = moveAxis;
            JumpPressed = jumpPressed;
        }

        public float MoveAxis { get; }

        public bool JumpPressed { get; }

        public static TheatreActOneQaCommand Idle
        {
            get { return new TheatreActOneQaCommand(0f, false); }
        }
    }

    /// <summary>
    /// Piloto QA determinístico puro (§9 do AGENTS.md) para o Ato I v2 do Teatro:
    /// conduz a Yuna pela rota segura da mobília dos fundos (mesa esquerda → livros →
    /// janela apagada do facho → escadinha → mesa direita → saída), aguardando em
    /// abrigo seguro quando o facho frontal está em aviso ou varredura.
    /// </summary>
    public sealed class TheatreActOneQaPilot
    {
        private const float JumpCooldownSeconds = 0.42f;

        private readonly BeatClock clock;
        private float jumpCooldownRemaining;

        public TheatreActOneQaPilot(BeatClock clock = null)
        {
            this.clock = clock ?? new BeatClock(BeatGrid.Official);
        }

        public void Reset()
        {
            jumpCooldownRemaining = 0f;
        }

        public TheatreActOneQaCommand Decide(TheatreActOneQaObservation obs, float dt)
        {
            if (jumpCooldownRemaining > 0f && dt > 0f)
            {
                jumpCooldownRemaining -= dt;
                if (jumpCooldownRemaining < 0f)
                {
                    jumpCooldownRemaining = 0f;
                }
            }

            if (obs.State == TheatreActOneState.ActComplete)
            {
                return TheatreActOneQaCommand.Idle;
            }

            TheatreSweepSnapshot sweep = TheatreActOneClockRules.EvaluateSweep(
                obs.State,
                clock,
                obs.MusicTimeSeconds);

            bool beamThreateningFrontFloor = sweep.Phase == TheatreSweepPhase.Warning
                || sweep.Phase == TheatreSweepPhase.Sweeping;

            // 1. Antes da faixa do facho (spawn x <= -9.85): aguarda se o facho ja esta prestes a varrer a entrada.
            if (obs.IsGroundedOnStageFloor && !obs.IsOnFurniture && obs.PlayerX < -9.85f && beamThreateningFrontFloor)
            {
                return TheatreActOneQaCommand.Idle;
            }

            // 2. Abrigada sobre a mesa esquerda (-8.8..-6.2) ou sobre os livros (-3.2..-1.8):
            // se o facho estiver ativo/avisando no trecho seguinte, espera na mobilia segura ate apagar!
            if (obs.IsOnFurniture && beamThreateningFrontFloor)
            {
                bool nearTableLeftExit = obs.PlayerX >= -6.7f && obs.PlayerX <= -6.15f;
                bool nearBooksExit = obs.PlayerX >= -2.2f && obs.PlayerX <= -1.75f;
                if (nearTableLeftExit || nearBooksExit)
                {
                    return TheatreActOneQaCommand.Idle;
                }
            }

            // 3. Pulos da rota da mobilia (mesa esquerda -> livros -> escadinha -> mesa direita)
            // ou salto evasivo imediato caso esteja no chao com o facho se aproximando.
            bool shouldJump = false;
            bool canJumpNow = (obs.IsGroundedOnStageFloor || obs.IsOnFurniture) && jumpCooldownRemaining <= 0f;
            if (canJumpNow)
            {
                bool jumpOntoLeftTable = obs.IsGroundedOnStageFloor && obs.PlayerX >= -9.3f && obs.PlayerX <= -7.6f;
                bool jumpFromLeftTableTowardBooks = obs.IsOnFurniture && obs.PlayerX >= -6.5f && obs.PlayerX <= -6.1f;
                bool jumpOntoBooks = obs.IsGroundedOnStageFloor && obs.PlayerX >= -4.2f && obs.PlayerX <= -2.6f;
                bool jumpOntoSteps = (obs.IsGroundedOnStageFloor || obs.IsOnFurniture) && obs.PlayerX >= 1.1f && obs.PlayerX <= 4.3f;
                bool jumpOntoRightTable = obs.IsGroundedOnStageFloor && obs.PlayerX >= 6.1f && obs.PlayerX <= 7.8f;

                bool emergencyBeamJump = obs.IsGroundedOnStageFloor
                    && !obs.IsOnFurniture
                    && sweep.Phase == TheatreSweepPhase.Sweeping
                    && obs.PlayerX >= sweep.MinX - 0.9f
                    && obs.PlayerX <= sweep.MaxX + 0.4f;

                shouldJump = jumpOntoLeftTable
                    || jumpFromLeftTableTowardBooks
                    || jumpOntoBooks
                    || jumpOntoSteps
                    || jumpOntoRightTable
                    || emergencyBeamJump;
            }

            if (shouldJump)
            {
                jumpCooldownRemaining = JumpCooldownSeconds;
            }

            return new TheatreActOneQaCommand(1f, shouldJump);
        }
    }
}
