using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Medidor puro da locomoção REAL da Yuna: transforma o
    /// deslocamento medido do corpo (delta de posição por tempo) na
    /// velocidade que alimenta GirlSpeed, o ciclo de passos
    /// (GirlSkipCycle), a pose do rig e o som dos passinhos.
    ///
    /// Bug corrigido (Sérgio, 2026-12-21, visto no vídeo do
    /// checkpoint e antes no celular): andando para cima e travando
    /// no mapa, ela "trocava o passo parada no lugar". A causa era o
    /// caminho do NavMesh reportar ao sim a velocidade DESEJADA do
    /// steering (intenção), não o deslocamento: contra um obstáculo
    /// ou borda, o passo era grampeado a ~zero mas a velocidade
    /// reportada seguia cheia, e o ciclo de andar avançava sem o
    /// corpo sair do lugar. A regra dele: "se ela parou de se
    /// movimentar fisicamente, ela tem que parar de movimentar os
    /// pés".
    ///
    /// Este medidor é a única fonte da velocidade reportada pelo
    /// caminho externo: ele só conhece deslocamento medido. A
    /// suavização exponencial (constante de tempo curta) mais a
    /// histerese de limiares (entrar em movimento exige mais do que
    /// sair dele) evitam a piscada liga/desliga no movimento lento
    /// legítimo — deslize ao longo de uma parede, aproximação final
    /// de um stand, passo lateral de destravamento: enquanto há
    /// deslocamento real sustentado acima do limiar de saída, ela
    /// continua "andando" e o ciclo avança proporcionalmente à
    /// distância real percorrida.
    /// </summary>
    public sealed class GirlLocomotionActivity
    {
        /// <summary>
        /// Velocidade medida suavizada (m/s) a partir da qual ela é
        /// considerada andando. Bem abaixo das marchas reais dela
        /// (2,65-2,95 m/s, x1,6 em fuga) e bem acima do jitter de
        /// posição de um corpo grampeado contra um obstáculo.
        /// </summary>
        public const float EnterMovingSpeedMetersPerSecond = 0.30f;

        /// <summary>
        /// Velocidade medida suavizada (m/s) abaixo da qual ela é
        /// considerada parada. A banda entre este limiar e o de
        /// entrada é a histerese: movimento lento legítimo já em
        /// curso não desliga a locomoção.
        /// </summary>
        public const float ExitMovingSpeedMetersPerSecond = 0.10f;

        /// <summary>
        /// Constante de tempo da suavização exponencial da
        /// velocidade medida, em segundos: rápida o bastante para os
        /// pés pararem ~0,2 s depois do corpo, lenta o bastante para
        /// um frame isolado sem deslocamento não apagar a marcha.
        /// </summary>
        public const float SmoothingTimeConstantSeconds = 0.06f;

        /// <summary>Velocidade real suavizada (m/s), medida — nunca intenção.</summary>
        public float SmoothedSpeedMetersPerSecond { get; private set; }

        /// <summary>Há locomoção real sustentada (com histerese).</summary>
        public bool IsMoving { get; private set; }

        /// <summary>
        /// Velocidade a reportar ao sim: a medida suavizada enquanto
        /// andando; exatamente 0 quando parada — é o zero que congela
        /// o ciclo de passos e leva o rig à pose parada.
        /// </summary>
        public float EffectiveSpeedMetersPerSecond => IsMoving ? SmoothedSpeedMetersPerSecond : 0f;

        /// <summary>
        /// Alimenta o medidor com o deslocamento REAL realizado neste
        /// tick (distância entre a posição antes e depois do passo,
        /// já resolvidas todas as colisões/grampos) e o dt do tick.
        /// </summary>
        public void Tick(float measuredDisplacementMeters, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            float displacement = measuredDisplacementMeters < 0f ? 0f : measuredDisplacementMeters;
            float instantaneousSpeed = displacement / dt;
            float alpha = 1f - (float)Math.Exp(-dt / SmoothingTimeConstantSeconds);
            SmoothedSpeedMetersPerSecond += (instantaneousSpeed - SmoothedSpeedMetersPerSecond) * alpha;

            if (IsMoving)
            {
                if (SmoothedSpeedMetersPerSecond <= ExitMovingSpeedMetersPerSecond)
                {
                    IsMoving = false;
                }
            }
            else if (SmoothedSpeedMetersPerSecond >= EnterMovingSpeedMetersPerSecond)
            {
                IsMoving = true;
            }
        }

        public void Reset()
        {
            SmoothedSpeedMetersPerSecond = 0f;
            IsMoving = false;
        }
    }
}
