using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.DreamWorld.Core
{
    public sealed class DreamWorldBeat
    {
        public DreamWorldBeat(string shot, float duration, float minimum, DialogueVoice voice, string text)
        {
            Shot = shot;
            Duration = duration;
            Minimum = minimum;
            Voice = voice;
            Text = text;
        }

        public string Shot { get; }
        public float Duration { get; }
        public float Minimum { get; }
        public DialogueVoice Voice { get; }
        public string Speaker => DialogueVoicePolicy.GetDisplayName(Voice);
        public string Text { get; }
        public bool HasDialogue => !string.IsNullOrEmpty(Text);
    }

    /// <summary>
    /// Abertura silenciosa de 7 beats (38s) com Nanda dormindo em tamanho humano.
    /// Avanco manual permitido apos o minimo de leitura de cada beat.
    /// </summary>
    public sealed class DreamWorldOpeningTimeline
    {
        public static readonly IReadOnlyList<DreamWorldBeat> Beats = new[]
        {
            new DreamWorldBeat("lost", 3f, 3f, DialogueVoice.Narrator, string.Empty),
            new DreamWorldBeat("discover", 6f, 2f, DialogueVoice.Narrator, "Ao olhar para trás, Yuna encontrou Nanda.\nEstranhamente, a fadinha tinha o mesmo tamanho que ela."),
            new DreamWorldBeat("shake", 7f, 3f, DialogueVoice.Yuna, "Nanda, onde estamos? Está frio aqui."),
            new DreamWorldBeat("wait", 3f, 3f, DialogueVoice.Narrator, string.Empty),
            new DreamWorldBeat("plead", 7f, 3f, DialogueVoice.Yuna, "Nanda, estou com medo! Me fale como sair daqui."),
            new DreamWorldBeat("alone", 8f, 3f, DialogueVoice.Narrator, "Sem a orientação da irmã fadinha, Yuna se sentiu perdida.\nSem escolha, decidiu seguir em frente e deixar Nanda dormindo."),
            new DreamWorldBeat("leave", 4f, 4f, DialogueVoice.Narrator, string.Empty)
        };

        public int BeatIndex { get; private set; }
        public float BeatElapsed { get; private set; }
        public bool IsFinished => BeatIndex >= Beats.Count;
        public bool MusicStarted => BeatIndex >= Beats.Count - 1;
        public DreamWorldBeat Current => IsFinished ? null : Beats[BeatIndex];

        public static float TotalDuration
        {
            get
            {
                float total = 0f;
                foreach (DreamWorldBeat beat in Beats)
                {
                    total += beat.Duration;
                }

                return total;
            }
        }

        public bool CanAdvance => !IsFinished && BeatElapsed >= Beats[BeatIndex].Minimum;

        /// <summary>Avanca o tempo; retorna true quando muda de beat.</summary>
        public bool Tick(float dt, bool advancePressed)
        {
            if (IsFinished)
            {
                return false;
            }

            BeatElapsed += dt;
            bool manual = advancePressed && CanAdvance;
            if (!manual && BeatElapsed < Beats[BeatIndex].Duration)
            {
                return false;
            }

            BeatIndex++;
            BeatElapsed = 0f;
            return true;
        }

        public void Skip()
        {
            BeatIndex = Beats.Count;
            BeatElapsed = 0f;
        }
    }
}
