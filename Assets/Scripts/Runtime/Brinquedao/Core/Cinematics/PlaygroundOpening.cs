using System;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;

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

        public static float ArrivalStartSeconds => ReadingDuration(0, 5);
        public static float FullDurationSeconds => ReadingDuration(0, Beats.Length);
        public static float CampaignDurationSeconds => ReadingDuration(3, Beats.Length);

        private static readonly Beat[] Beats =
        {
            new Beat(DialogueVoice.Narrator, "O grito tinha passado.\nO medo, ainda não.", 3.2f, 1.5f),
            new Beat(DialogueVoice.Yuna, "Eu não gostei daquele sonho…", 3.0f, 1.4f),
            new Beat(DialogueVoice.Nanda, "Já passou, Yuna. Estou aqui com você.", 3.2f, 1.5f),
            new Beat(DialogueVoice.Nanda, "Vamos ao Brinquedão? A gente pode correr pelas pontes e voar nos tobogãs!", 4.6f, 2.4f),
            new Beat(DialogueVoice.Yuna, "Você vai comigo?", 2.6f, 1.2f),
            new Beat(DialogueVoice.Nanda, "Até o último escorregador!", 1.8f, 0.9f),
            new Beat(DialogueVoice.Narrator, "Naquele convite cabia\num pouquinho de coragem.", 2.2f, 1.0f)
        };

        public bool FromNightmare { get; }
        public int Index { get; private set; }
        public float Elapsed { get; private set; }
        public float ArrivalElapsed { get; private set; }
        public bool Finished => Index == Beats.Length;
        public Beat Current => Beats[Math.Min(Index, Beats.Length - 1)];
        public bool CanAdvance => Index < 5 || Elapsed >= Current.Minimum;

        public PlaygroundOpening(bool fromNightmare)
        {
            FromNightmare = fromNightmare;
            Index = fromNightmare ? 3 : 0;
        }

        public void Step(float delta, bool advance)
        {
            if (Finished) return;
            float remaining = Math.Max(0f, delta);
            int beat = Index;
            float local = Elapsed;
            while (remaining > 0f && beat < Beats.Length)
            {
                float consumed = Math.Min(remaining, DialogueCommandContract.ReadingSeconds(Beats[beat].Text) - local);
                if (beat >= 5) ArrivalElapsed += consumed;
                remaining -= consumed;
                local = 0f;
                beat++;
            }
            if (CinematicCommandController.ShouldAdvanceDialogue(Current.Text, Elapsed, advance, CanAdvance) && advance)
            {
                Index++;
                Elapsed = 0f;
                return;
            }
            Elapsed += Math.Max(0f, delta);
            while (!Finished && CinematicCommandController.ShouldAdvanceDialogue(Current.Text, Elapsed + CinematicCommandContract.BoundaryEpsilon, false, CanAdvance))
            {
                Elapsed = Math.Max(0f, Elapsed - DialogueCommandContract.ReadingSeconds(Current.Text));
                Index++;
            }
        }
        private static float ReadingDuration(int first, int end)
        {
            float duration = 0f;
            for (int index = first; index < end; index++)
            {
                duration += DialogueCommandContract.ReadingSeconds(Beats[index].Text);
            }
            return duration;
        }
    }
}
