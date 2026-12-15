using System;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Linha narrativa canonica do despertar no piquenique apos o ultimo golpe da barata
    /// (exatamente conforme NIGHTMARE_WAKE do projeto legado, com DialogueVoice canonico).
    /// </summary>
    public sealed class DreamWorldNightmareWakeTimeline
    {
        public const float MandatoryScreamHoldSeconds = 0.85f;

        public readonly struct Beat
        {
            public Beat(DialogueVoice voice, string text, float durationSeconds)
            {
                Voice = voice;
                Text = text;
                DurationSeconds = durationSeconds;
            }

            public DialogueVoice Voice { get; }
            public string Text { get; }
            public float DurationSeconds { get; }
            public string Speaker => DialogueVoicePolicy.GetDisplayName(Voice);
        }

        private static readonly Beat[] Beats =
        {
            new Beat(
                DialogueVoice.Narrator,
                "O susto saiu num grito.\nNanda abriu os olhos.",
                4.5f),
            new Beat(
                DialogueVoice.Nanda,
                "Yuna… estou aqui.",
                4.5f),
            new Beat(
                DialogueVoice.Narrator,
                "Era a toalha. Era o sol.\nO pesadelo tinha ficado do outro lado do sono.",
                5.5f),
            new Beat(
                DialogueVoice.Narrator,
                "O grito tinha passado.\nO medo, ainda não.",
                4.5f),
            new Beat(
                DialogueVoice.Yuna,
                "Eu não gostei daquele sonho…",
                4.5f),
            new Beat(
                DialogueVoice.Nanda,
                "Já passou, Yuna. Estou aqui com você.",
                5.0f),
        };

        public int BeatCount => Beats.Length;
        public int BeatIndex { get; private set; }
        public float BeatElapsed { get; private set; }
        public bool IsFinished => BeatIndex >= Beats.Length;
        public Beat CurrentBeat => IsFinished ? Beats[Beats.Length - 1] : Beats[BeatIndex];

        public void Reset()
        {
            BeatIndex = 0;
            BeatElapsed = 0f;
        }

        public bool CanAdvance => !IsFinished && BeatElapsed >= DialogueCommandContract.MinimumAdvanceSeconds
            && (BeatIndex > 0 || BeatElapsed >= MandatoryScreamHoldSeconds);

        public bool Step(float dt)
        {
            return Step(dt, false);
        }

        public bool Step(float dt, bool advancePressed)
        {
            if (IsFinished)
            {
                return true;
            }

            BeatElapsed += Math.Max(0f, dt);
            if (CinematicCommandController.ShouldAdvanceDialogue(CurrentBeat.Text, BeatElapsed, advancePressed, CanAdvance))
            {
                BeatIndex++;
                BeatElapsed = 0f;
            }
            return IsFinished;
        }

        public bool Advance()
        {
            if (IsFinished)
            {
                return true;
            }

            // Preserva o instante obrigatorio do grito no Beat 0 antes de permitir avanco manual.
            if (!CanAdvance)
            {
                return false;
            }

            BeatIndex++;
            BeatElapsed = 0f;
            return IsFinished;
        }
    }
}
