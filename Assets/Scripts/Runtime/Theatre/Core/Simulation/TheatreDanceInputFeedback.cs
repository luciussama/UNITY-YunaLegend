using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Input acknowledgement, separate from timing judgement and driven by unscaled UI time.</summary>
    public sealed class TheatreDanceInputFeedback
    {
        public const double PulseSeconds = 0.20;
        private readonly double[] pressedAt = { double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity };

        public bool UsesTouch { get; private set; }

        public TheatreDanceInputFeedback(bool usesTouch)
        {
            UsesTouch = usesTouch;
        }

        public void Receive(TheatreDanceDirection directions, bool usesTouch, double uiTime)
        {
            if (directions == TheatreDanceDirection.None)
            {
                return;
            }

            UsesTouch = usesTouch;
            Pulse(directions, uiTime);
        }

        public void Pulse(TheatreDanceDirection directions, double uiTime)
        {
            for (int lane = 0; lane < 4; lane++)
            {
                if (((int)directions & (1 << lane)) != 0)
                {
                    pressedAt[lane] = uiTime;
                }
            }
        }

        public float Intensity(TheatreDanceDirection direction, double uiTime)
        {
            int lane = Lane(direction);
            double elapsed = uiTime - pressedAt[lane];
            return (float)Math.Max(0.0, Math.Min(1.0, 1.0 - elapsed / PulseSeconds));
        }

        public static int Lane(TheatreDanceDirection direction)
        {
            switch (direction)
            {
                case TheatreDanceDirection.Left: return 0;
                case TheatreDanceDirection.Down: return 1;
                case TheatreDanceDirection.Up: return 2;
                case TheatreDanceDirection.Right: return 3;
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        public static string KeyName(TheatreDanceDirection direction)
        {
            switch (direction)
            {
                case TheatreDanceDirection.Left: return "A";
                case TheatreDanceDirection.Down: return "S";
                case TheatreDanceDirection.Up: return "W";
                case TheatreDanceDirection.Right: return "D";
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        public static string DirectionName(TheatreDanceDirection direction)
        {
            switch (direction)
            {
                case TheatreDanceDirection.Left: return "Esquerda";
                case TheatreDanceDirection.Down: return "Baixo";
                case TheatreDanceDirection.Up: return "Cima";
                case TheatreDanceDirection.Right: return "Direita";
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }
    }
}
