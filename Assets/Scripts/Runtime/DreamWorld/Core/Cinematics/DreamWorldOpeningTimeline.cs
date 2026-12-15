using System.Collections.Generic;
using YunaLegend.Dialogue.Core;
using YunaLegend.Cinematics.Core;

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
    /// Abertura de 7 beats com Nanda dormindo em tamanho humano.
    /// Falas seguem a leitura global; acoes silenciosas preservam sua duracao autoral.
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
                    total += beat.HasDialogue ? DialogueCommandContract.ReadingSeconds(beat.Text) : beat.Duration;
                }

                return total;
            }
        }

        public bool CanAdvance => !IsFinished && Current.HasDialogue
            && BeatElapsed >= DialogueCommandContract.MinimumAdvanceSeconds;

        /// <summary>Avanca o tempo; retorna true quando muda de beat.</summary>
        public bool Tick(float dt, bool advancePressed)
        {
            if (IsFinished)
            {
                return false;
            }

            BeatElapsed += dt;
            bool advance = Current.HasDialogue
                ? CinematicCommandController.ShouldAdvanceDialogue(Current.Text, BeatElapsed, advancePressed, CanAdvance)
                : BeatElapsed >= Current.Duration;
            if (!advance)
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

    /// <summary>
    /// Cinematica de transicao apos a queda do voo na folha (Documento 07 / legado):
    /// 2 beats no silencio escuro antes da revelacao gradual da barata gigante.
    /// </summary>
    public sealed class DreamWorldNightmareIntroTimeline
    {
        public static readonly IReadOnlyList<DreamWorldBeat> Beats = new[]
        {
            new DreamWorldBeat("look_around", 6f, 2f, DialogueVoice.Yuna, "Será que os bichos foram embora?"),
            new DreamWorldBeat("foul_smell", 14f, 3.5f, DialogueVoice.Narrator, "Um cheiro repugnante aparece no ar. Cheiro de comida que ninguém quer, cheiro de luz apagada, cheiro de vontade de ir pra casa, cheiro de tristeza.")
        };

        public int BeatIndex { get; private set; }
        public float BeatElapsed { get; private set; }
        public bool IsFinished => BeatIndex >= Beats.Count;
        public DreamWorldBeat Current => IsFinished ? null : Beats[BeatIndex];
        public bool CanAdvance => !IsFinished && Current.HasDialogue
            && BeatElapsed >= DialogueCommandContract.MinimumAdvanceSeconds;

        public void Reset()
        {
            BeatIndex = 0;
            BeatElapsed = 0f;
        }

        public bool Tick(float dt, bool advancePressed)
        {
            if (IsFinished)
            {
                return false;
            }

            BeatElapsed += dt;
            bool advance = Current.HasDialogue
                ? CinematicCommandController.ShouldAdvanceDialogue(Current.Text, BeatElapsed, advancePressed, CanAdvance)
                : BeatElapsed >= Current.Duration;
            if (!advance)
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
