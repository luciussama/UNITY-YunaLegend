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

    /// <summary>
    /// Rota rítmica do Ato I v4.2: travessia longa (108 apoios, ~1–2 min de
    /// toques a cada 2 batidas) desenhada sobre o mapa da faixa circo v1
    /// (112,35 BPM): seis trechos temáticos casados com as seções da música
    /// (bastidores, holofotes, peças suspensas, telhado, descida pelas
    /// cordas, reta final) e checkpoints a cada 18 apoios (18, 36, 54, 72
    /// e 90, desde o v4.7), que retomam a faixa nas fronteiras de seção dos
    /// compassos 20, 28, 36, 52 e 52 do mapa da música. Gerada
    /// deterministicamente: ΔX em [2,40; 2,95] e, após o passe de
    /// limitação, subida ≤ 1,55 e descida ≤ 2,20 por degrau — sempre dentro
    /// do ápice do pulo de 1 batida (~2,14 com a grade de 0,5341 s).
    /// </summary>
    public static class TheatreRhythmRoute
    {
        public const int Count = 91;
        private const int LegacyCount = 108;
        public const float Width = 1.4f;
        public const int FirstCheckpointIndex = 36;
        public const int SecondCheckpointIndex = 72;

        /// <summary>Índices de checkpoint da rota (v4.7: a cada 18 apoios).</summary>
        public static readonly int[] CheckpointIndices = { 18, 36, 54, 72, 90 };

        private static readonly float[] Xs = new float[LegacyCount];
        private static readonly float[] Tops = new float[LegacyCount];
        private static readonly float[] Widths = new float[LegacyCount];
        private static readonly TheatreSupportKind[] Kinds = new TheatreSupportKind[LegacyCount];

        static TheatreRhythmRoute()
        {
            double[] dxPattern = { 2.55, 2.85, 2.40, 2.90 };
            Xs[0] = -10.6f;
            Tops[0] = 7.2f;
            for (int i = 1; i < LegacyCount; i++)
            {
                double dx = dxPattern[i % 4];
                if (i == FirstCheckpointIndex || i == SecondCheckpointIndex)
                {
                    dx = 2.50;
                }
                if (i == LegacyCount - 1)
                {
                    dx = 2.60;
                }
                Xs[i] = Xs[i - 1] + (float)dx;
                Tops[i] = RawTop(i);
            }

            // Passe de limitação: nenhum degrau acima do alcance do pulo.
            for (int i = 1; i < LegacyCount; i++)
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

            for (int i = 0; i < LegacyCount; i++)
            {
                Widths[i] = 2.0f + 0.15f * ((i * 7) % 3);
                Kinds[i] = KindFor(i);
            }
            Widths[0] = 6f;
            for (int c = 0; c < CheckpointIndices.Length; c++)
            {
                Widths[CheckpointIndices[c]] = 3.2f;
            }
            Widths[LegacyCount - 1] = 3.0f;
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
            if (i < 90)
            {
                return i % 2 == 0 ? TheatreSupportKind.RopeBar : TheatreSupportKind.Lantern;
            }
            if (i == LegacyCount - 1)
            {
                return TheatreSupportKind.Scaffold;
            }
            return i % 2 == 0 ? TheatreSupportKind.Scaffold : TheatreSupportKind.LightBox;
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

        /// <summary>Compasso da faixa em que o respawn deste índice retoma: fronteiras de seção do mapa da música (18→20, 36→28, 54→36, 72→52, 90→52; o apoio 90 retoma na seção 8, última fronteira dentro do loop).</summary>
        public static int CheckpointBar(int respawnIndex)
        {
            if (respawnIndex >= 90)
            {
                return 52;
            }
            if (respawnIndex >= SecondCheckpointIndex)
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
            if (respawnIndex >= 90)
            {
                return "ato1-meio-5";
            }
            if (respawnIndex >= SecondCheckpointIndex)
            {
                return "ato1-meio-4";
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
        public static bool IsRopeDestination(int index) => index >= 72 && index <= 89;
        public static int BeatGapAfter(int index) => index >= 90 && index < Count - 1 ? 1 : 2;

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
