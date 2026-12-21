using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Driver puro do efeito "ela entrou na grama" (protótipo para
    /// aprovação de Sérgio, decisão de 2026-12-21): quando os pés da
    /// Yuna estão sobre a classe VEGETAÇÃO da máscara da auditoria, a
    /// intensidade sobe suavemente até 1; fora da vegetação, desce.
    /// O Runtime traduz a intensidade em (a) fade de alfa na parte
    /// inferior do sprite + afundamento (efeito alfa/afundar) e
    /// (b) força da distorção ótica do painel (spike "grama se
    /// abrindo"). Este tipo só decide números — nenhum rendering.
    ///
    /// O alvo NÃO é binário: ele vem da fração do disco sólido dela
    /// (r = 0,44 m) sobre vegetação, com uma zona morta inferior —
    /// tufos decorativos pintados sobre a pedra (dúvida D6) cobrem
    /// uma fração pequena do disco e não disparam o efeito; o efeito
    /// pleno exige o disco majoritariamente sobre vegetação.
    /// </summary>
    public sealed class GirlGrassEffect
    {
        /// <summary>Fração do disco abaixo da qual o alvo é zero (tufos D6).</summary>
        public const float FractionDeadZone = 0.15f;

        /// <summary>Fração do disco em que o alvo satura em 1.</summary>
        public const float FractionFull = 0.75f;

        /// <summary>Velocidade de entrada (intensidade/segundo).</summary>
        public const float EnterRatePerSecond = 2.5f;

        /// <summary>Velocidade de saída (intensidade/segundo).</summary>
        public const float ExitRatePerSecond = 1.8f;

        /// <summary>Afundamento máximo do sprite nos pés, em metros.</summary>
        public const float MaxSinkMeters = 0.16f;

        /// <summary>Intensidade atual, sempre em [0, 1].</summary>
        public float Intensity { get; private set; }

        /// <summary>Afundamento atual do sprite, em metros.</summary>
        public float SinkMeters => Intensity * MaxSinkMeters;

        /// <summary>
        /// Mapeia a fração do disco sobre vegetação para o alvo de
        /// intensidade: 0 até a zona morta, rampa linear até a
        /// saturação, 1 daí em diante.
        /// </summary>
        public static float TargetIntensityForVegetationFraction(float vegetationFraction)
        {
            if (vegetationFraction <= FractionDeadZone)
            {
                return 0f;
            }

            if (vegetationFraction >= FractionFull)
            {
                return 1f;
            }

            return (vegetationFraction - FractionDeadZone) / (FractionFull - FractionDeadZone);
        }

        /// <summary>
        /// Avança a intensidade em direção ao alvo com a taxa da
        /// direção (entrar é mais rápido que sair), sem overshoot.
        /// </summary>
        public void Tick(float targetIntensity, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            float target = Clamp01(targetIntensity);
            if (target > Intensity)
            {
                Intensity = Math.Min(target, Intensity + EnterRatePerSecond * dt);
            }
            else if (target < Intensity)
            {
                Intensity = Math.Max(target, Intensity - ExitRatePerSecond * dt);
            }
        }

        public void Reset()
        {
            Intensity = 0f;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
