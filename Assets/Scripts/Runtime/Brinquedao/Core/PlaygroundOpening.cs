using System;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.Brinquedao.Core
{
    public sealed class PlaygroundOpening
    {
        public readonly struct Beat
        {
            public readonly DialogueVoice Voice;
            public readonly string Text;
            public readonly float Duration;
            public readonly float Minimum;

            public Beat(DialogueVoice voice, string text, float duration, float minimum)
            {
                Voice = voice;
                Text = text;
                Duration = duration;
                Minimum = minimum;
            }
        }

        private static readonly Beat[] Beats =
        {
            new Beat(DialogueVoice.Narrator, "O grito tinha passado.\nO medo, ainda não.", 5f, 2.4f),
            new Beat(DialogueVoice.Yuna, "Eu não gostei daquele sonho…", 5f, 2f),
            new Beat(DialogueVoice.Nanda, "Já passou, Yuna. Estou aqui com você.", 5f, 2.2f),
            new Beat(DialogueVoice.Nanda, "Vamos ao Brinquedão? A gente pode correr pelas pontes e voar nos tobogãs!", 7f, 3.8f),
            new Beat(DialogueVoice.Yuna, "Você vai comigo?", 4f, 1.7f),
            new Beat(DialogueVoice.Nanda, "Até o último escorregador!", 4f, 1.8f),
            new Beat(DialogueVoice.Narrator, "Naquele convite cabia\num pouquinho de coragem.", 5f, 2.6f)
        };

        public bool FromNightmare { get; }
        public int Index { get; private set; }
        public float Elapsed { get; private set; }
        public bool Finished => Index == Beats.Length;
        public Beat Current => Beats[Math.Min(Index, Beats.Length - 1)];

        public PlaygroundOpening(bool fromNightmare)
        {
            FromNightmare = fromNightmare;
            Index = fromNightmare ? 3 : 0;
        }

        public void Step(float delta, bool advance)
        {
            if (Finished) return;
            if (advance && Elapsed >= Current.Minimum)
            {
                Index++;
                Elapsed = 0f;
                return;
            }
            Elapsed += Math.Max(0f, delta);
            while (!Finished && Elapsed >= Current.Duration)
            {
                Elapsed -= Current.Duration;
                Index++;
            }
        }
    }
}
