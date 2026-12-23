using System.Collections.Generic;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Especificação dos checkpoints do Ato I, em ordem: início do ato
    /// (entrada, ainda sem música), início da música (âncora da grade,
    /// compasso 0) e fim do ato (depois da travessia, cujo comprimento em
    /// compassos é <see cref="TraversalBars"/>).
    /// </summary>
    public static class TheatreActOneCheckpoints
    {
        /// <summary>Comprimento da travessia do Ato I em compassos da grade oficial.</summary>
        public const int TraversalBars = 32;

        private static readonly ActOneCheckpoint[] All =
        {
            new ActOneCheckpoint("ato1-inicio", 0, TheatreActOneState.Entering, 0),
            new ActOneCheckpoint("ato1-musica", 1, TheatreActOneState.MusicStarts, 0),
            new ActOneCheckpoint("ato1-fim", 2, TheatreActOneState.ActComplete, TraversalBars)
        };

        public static IReadOnlyList<ActOneCheckpoint> InOrder
        {
            get { return All; }
        }

        public static ActOneCheckpoint Start
        {
            get { return All[0]; }
        }

        public static ActOneCheckpoint MusicStart
        {
            get { return All[1]; }
        }

        public static ActOneCheckpoint End
        {
            get { return All[All.Length - 1]; }
        }
    }
}
