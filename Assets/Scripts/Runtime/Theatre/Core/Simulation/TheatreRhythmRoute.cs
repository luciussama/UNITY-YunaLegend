using System;

namespace YunaLegend.Theatre.Core
{
    public enum TheatreSupportKind
    {
        Scaffold,
        Lantern,
        LightBox,
        SceneryBar,
        Spotlight,
        RoofBeam,
        Truss,
        RopeBar,
        GridWalkway,
        GridDeck,
        Drum
    }

    /// <summary>Frozen rhythmic supports 0–71; the curtain entry is a separate cinematic anchor.</summary>
    public static class TheatreRhythmRoute
    {
        public const int Count = 72;

        public const float Width = 1.4f;
        public const int FirstCheckpointIndex = 36;
        public const int SecondCheckpointIndex = 54;

        /// <summary>Índices de checkpoint da rota (v4.7: a cada 18 apoios).</summary>
        public static readonly int[] CheckpointIndices = { 18, 36, 54 };

        private static readonly float[] Xs = new float[Count];
        private static readonly float[] Tops = new float[Count];
        private static readonly float[] Widths = new float[Count];
        private static readonly TheatreSupportKind[] Kinds = new TheatreSupportKind[Count];

        static TheatreRhythmRoute()
        {
            double[] dxPattern = { 2.55, 2.85, 2.40, 2.90 };
            Xs[0] = -10.6f;
            Tops[0] = 7.2f;
            for (int i = 1; i < Count; i++)
            {
                double dx = dxPattern[i % 4];
                if (i == FirstCheckpointIndex)
                {
                    dx = 2.50;
                }
                Xs[i] = Xs[i - 1] + (float)dx;
                Tops[i] = RawTop(i);
            }

            // Passe de limitação: nenhum degrau acima do alcance do pulo.
            for (int i = 1; i < Count; i++)
            {
                float dy = Tops[i] - Tops[i - 1];
                if (dy > 1.55f)
                {
                    Tops[i] = Tops[i - 1] + 1.55f;
                }
                else if (dy < -2.20f)
                {
                    Tops[i] = Tops[i - 1] - 2.20f;
                }
            }

            for (int i = 0; i < Count; i++)
            {
                Widths[i] = 2.0f + 0.15f * ((i * 7) % 3);
                Kinds[i] = KindFor(i);
            }
            Widths[0] = 6f;
            for (int c = 0; c < CheckpointIndices.Length; c++)
            {
                Widths[CheckpointIndices[c]] = 3.2f;
            }
        }

        private static float RawTop(int i)
        {
            if (i < 10)
            {
                return 7.2f + 0.15f * (float)Math.Sin(i * 0.9) + i * 0.06f;
            }
            if (i < 25)
            {
                return 8.0f + (i - 9) * 0.12f + 0.10f * (float)Math.Sin(i * 1.3);
            }
            if (i < 45)
            {
                return 9.8f + 0.60f * (float)Math.Sin((i - 25) * 0.55);
            }
            if (i < 70)
            {
                return 11.1f + 0.50f * (float)Math.Sin((i - 45) * 0.50);
            }
            if (i < 90)
            {
                return 10.9f - (i - 69) * 0.15f + 0.15f * (float)Math.Sin(i * 0.8);
            }
            return 7.9f - (i - 89) * 0.04f + 0.12f * (float)Math.Sin(i * 0.7);
        }

        private static TheatreSupportKind KindFor(int i)
        {
            if (IsDrum(i))
            {
                return TheatreSupportKind.Drum;
            }
            if (i < 10)
            {
                return i % 2 == 0 ? TheatreSupportKind.Scaffold : TheatreSupportKind.Lantern;
            }
            if (i < 25)
            {
                return TheatreSupportKind.Spotlight;
            }
            if (i < 45)
            {
                return i % 2 == 0 ? TheatreSupportKind.SceneryBar : TheatreSupportKind.LightBox;
            }
            if (i < 70)
            {
                return i % 2 == 0 ? TheatreSupportKind.GridDeck : TheatreSupportKind.GridWalkway;
            }
            return i % 2 == 0 ? TheatreSupportKind.RopeBar : TheatreSupportKind.Lantern;
        }

        // A espera acontece sobre o andaime inicial, a um voo de 1 batida
        // do primeiro apoio suspenso (mesma relação do v4.1).
        public static float FirstJumpX => X(1) - TheatreRhythmRules.MoveSpeed * (float)TheatreRhythmRules.FlightSeconds;

        public static float X(int index)
        {
            return Xs[index];
        }

        public static float SupportWidth(int index)
        {
            return Widths[index];
        }

        public static float Top(int index)
        {
            return Tops[index];
        }

        public static TheatreSupportKind Kind(int index)
        {
            return Kinds[index];
        }

        public static bool IsCheckpoint(int index)
        {
            for (int c = 0; c < CheckpointIndices.Length; c++)
            {
                if (CheckpointIndices[c] == index)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Respawn section: supports18/36/54 and the separate curtain checkpoint.</summary>
        public static int CheckpointBar(int respawnIndex)
        {
            if (TheatreCurtainSlide.IsEntry(respawnIndex))
            {
                return 52;
            }
            if (respawnIndex >= 54)
            {
                return 36;
            }
            if (respawnIndex >= FirstCheckpointIndex)
            {
                return 28;
            }
            if (respawnIndex >= 18)
            {
                return 20;
            }
            return 0;
        }

        public static string CheckpointId(int respawnIndex)
        {
            if (TheatreCurtainSlide.IsEntry(respawnIndex))
            {
                return "ato1-descida";
            }
            if (respawnIndex >= 54)
            {
                return "ato1-meio-3";
            }
            if (respawnIndex >= FirstCheckpointIndex)
            {
                return "ato1-meio-2";
            }
            if (respawnIndex >= 18)
            {
                return "ato1-meio-1";
            }
            return "ato1-musica";
        }

        public static bool IsMoving(int index) => index >= 45 && index <= 59;
        public static bool IsDrum(int index) => index == 60 || index == 63 || index == 66 || index == 69;
        public static int BeatGapAfter(int index) => 2;

        public static int NextIndex(float x)
        {
            // Destination is the first platform whose center has not been
            // reached yet; reaching a center advances the destination.
            // Compare against the real centers so float rounding at a
            // center cannot flip the result.
            for (int i = 0; i < Count; i++)
            {
                if (X(i) > x + 0.001f)
                {
                    return i;
                }
            }
            return Count - 1;
        }
    }
}
