using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Pulso visual da tela inteira na batida (Ato I v4.2): envelope puro a
    /// partir do relógio musical. Vale o máximo no instante da batida
    /// (com acento de 1,3 no tempo forte do compasso) e decai
    /// cubicamente até a batida seguinte. A câmera traduz o envelope em
    /// um "punch" de zoom de até ~2% e uma balançada lateral sutil.
    /// </summary>
    public static class TheatreBeatPulse
    {
        public const float Accent = 1.3f;
        public const float MaxOrthoReduction = 0.02f;
        public const float MaxSway = 0.045f;

        public static float Envelope(BeatClock clock, double time)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            double phase = clock.PhaseInBeatAt(time);
            double decay = 1.0 - phase;
            float accent = clock.BeatInBarAt(time) == 0 ? Accent : 1f;
            return (float)(decay * decay * decay) * accent;
        }

        /// <summary>Multiplicador do tamanho ortográfico: 1 fora da batida, até 1−2% nela.</summary>
        public static float OrthoScale(BeatClock clock, double time)
        {
            float normalized = Math.Min(Envelope(clock, time), Accent) / Accent;
            return 1f - MaxOrthoReduction * normalized;
        }

        /// <summary>Balançada lateral em unidades de mundo: sobe e volta dentro da batida, sem deslocar o enquadramento.</summary>
        public static float SwayX(BeatClock clock, double time)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            double phase = clock.PhaseInBeatAt(time);
            float accent = clock.BeatInBarAt(time) == 0 ? 1.25f : 1f;
            return MaxSway * accent * (float)Math.Sin(phase * Math.PI);
        }
    }
}
