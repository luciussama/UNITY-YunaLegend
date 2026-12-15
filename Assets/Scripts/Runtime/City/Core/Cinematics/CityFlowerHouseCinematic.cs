using YunaLegend.Cinematics.Core;
using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Short poetic interior cinematic for Casa 2 — A Casa das Flores (no mini-stage).
    /// Yuna looks around enchanted by the nocturnal flowers, Nanda reminds her the theater awaits, and they step back out.
    /// </summary>
    public sealed class CityFlowerHouseCinematic
    {
        private readonly IReadOnlyList<CityDialogueLine> _lines;
        private float _timer;

        public int CurrentIndex { get; private set; }
        public bool IsComplete => CurrentIndex >= _lines.Count;
        public float ElapsedSeconds { get; private set; }

        public CityDialogueLine CurrentLine =>
            !IsComplete ? _lines[CurrentIndex] : default;

        public CityFlowerHouseCinematic()
        {
            _lines = new[]
            {
                new CityDialogueLine(
                    DialogueVoice.Narrator,
                    "Por um instante, o barulho da cidade ficou do lado de fora.\nLá dentro, só existiam vasos, folhas e perfume de noite calma.",
                    "A CASA DAS FLORES"),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Que lindo… quantas flores! Parece um jardim escondido dentro de casa."),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "É maravilhoso mesmo, mas esse também não é o teatro, Yuna! Vem, seus amigos já devem estar entrando no palco!"),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Tá bom, tá bom! Só mais uma olhadinha… pronto, vamos!")
            };
        }

        public void Begin()
        {
            CurrentIndex = 0;
            _timer = 0f;
            ElapsedSeconds = 0f;
        }

        public void Step(float dt, bool advanceRequested)
        {
            if (IsComplete)
            {
                return;
            }

            if (dt > 0f)
            {
                _timer += dt;
                ElapsedSeconds += dt;
            }

            if (CinematicCommandController.ShouldAdvanceDialogue(CurrentLine.Text, _timer, advanceRequested))
            {
                CurrentIndex++;
                _timer = 0f;
            }
        }
    }
}
