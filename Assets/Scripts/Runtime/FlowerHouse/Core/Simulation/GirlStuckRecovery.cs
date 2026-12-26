namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Ação de recuperação pedida por <see cref="GirlStuckRecovery"/>.
    /// </summary>
    public enum GirlStuckAction
    {
        None = 0,
        Repath = 1,
        Sidestep = 2
    }

    /// <summary>
    /// Detector puro de travamento para o steering runtime (NavMesh) da
    /// Yuna. O piloto da simulação pura tem a própria lógica anti-canto,
    /// mas o caminho runtime (NavMeshAgent + steering manual do
    /// GirlAIController) não tinha nenhuma: no vão sul da fonte, com o
    /// destino do outro lado da bacia/canteiros, ela empurrava a face do
    /// obstáculo para sempre (playtest 2026-12-20).
    ///
    /// Regra: havendo destino de movimento e distância ao alvo acima da
    /// chegada, se o deslocamento real ficar abaixo de
    /// <see cref="ProgressThresholdMeters"/> por uma janela de
    /// <see cref="StuckWindowSeconds"/>, escala: 1ª janela -> Repath
    /// (recalcular o caminho); janelas seguintes -> Sidestep, com o
    /// sinal alternando de lado a cada pedido. Desde a regra de Sérgio
    /// de 2026-12-20 (lateral -> norte -> nunca descer), esse sinal é
    /// só a PREFERÊNCIA de lado: quem resolve a direção concreta do
    /// passo é o GirlProgressGuard.ResolveEscapeDirection, que testa a
    /// liberdade dos corredores laterais e empurra para o norte quando
    /// nenhum lateral está livre — o passo nunca resolve descendo.
    /// Progresso real ou chegada ao alvo zeram a escalada. Não conhece
    /// o piso de progresso nem os estados da simulação: só mede
    /// deslocamento, então não interfere em admiração, fuga ou chamado
    /// — quem chama decide quando há destino de movimento.
    /// </summary>
    public sealed class GirlStuckRecovery
    {
        public const float StuckWindowSeconds = 0.8f;
        public const float ProgressThresholdMeters = 0.12f;
        public const float ArriveDistanceMeters = 0.45f;

        private float _anchorX;
        private float _anchorZ;
        private float _windowSeconds;
        private int _escalation;
        private bool _hasAnchor;

        public int EscalationLevel => _escalation;

        // Diagnóstico QA (girl_trace, 2026-12-21): leitura do relógio
        // da janela atual e da âncora de deslocamento. Somente leitura
        // — nenhuma regra de escalada muda por causa destas leituras.
        public float StuckWindowElapsedSeconds => _windowSeconds;
        public bool HasStuckAnchor => _hasAnchor;

        public void Reset()
        {
            _hasAnchor = false;
            _windowSeconds = 0f;
            _escalation = 0;
        }

        /// <summary>
        /// Chamado pelo controlador runtime quando um pedido de
        /// <see cref="GirlStuckAction.Sidestep"/> encontra tanto as
        /// laterais quanto o norte bloqueados por parede sólida: em vez
        /// de empurrar (0, +1) contra a parede, converte a ação deste
        /// ciclo em <see cref="GirlStuckAction.Repath"/> preservando a
        /// paridade da escalada.
        /// </summary>
        public GirlStuckAction FallbackWhenEscapeBlocked()
        {
            _windowSeconds = 0f;
            return GirlStuckAction.Repath;
        }

        public GirlStuckAction Tick(
            bool hasMoveTarget,
            float targetDistance,
            float girlX,
            float girlZ,
            float dt,
            out float sidestepSign)
        {
            sidestepSign = 0f;
            if (!hasMoveTarget || targetDistance <= ArriveDistanceMeters || dt <= 0f)
            {
                Reset();
                return GirlStuckAction.None;
            }

            if (!_hasAnchor)
            {
                _anchorX = girlX;
                _anchorZ = girlZ;
                _windowSeconds = 0f;
                _hasAnchor = true;
                return GirlStuckAction.None;
            }

            float dx = girlX - _anchorX;
            float dz = girlZ - _anchorZ;
            if (dx * dx + dz * dz >= ProgressThresholdMeters * ProgressThresholdMeters)
            {
                _anchorX = girlX;
                _anchorZ = girlZ;
                _windowSeconds = 0f;
                _escalation = 0;
                return GirlStuckAction.None;
            }

            _windowSeconds += dt;
            if (_windowSeconds < StuckWindowSeconds)
            {
                return GirlStuckAction.None;
            }

            _windowSeconds = 0f;
            _anchorX = girlX;
            _anchorZ = girlZ;
            _escalation++;
            if (_escalation == 1)
            {
                return GirlStuckAction.Repath;
            }

            sidestepSign = (_escalation % 2 == 0) ? 1f : -1f;
            return GirlStuckAction.Sidestep;
        }
    }
}
