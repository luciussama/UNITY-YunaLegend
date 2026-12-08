using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Core
{
    public sealed class CityOpening
    {
        private readonly IReadOnlyList<CityDialogueLine> _lines;

        public int CurrentIndex { get; private set; }
        public bool IsComplete => CurrentIndex >= _lines.Count;
        public int LineCount => _lines.Count;

        public CityDialogueLine CurrentLine =>
            !IsComplete ? _lines[CurrentIndex] : default;

        public CityOpening()
        {
            _lines = new[]
            {
                new CityDialogueLine(
                    DialogueVoice.Narrator,
                    "A cidade à noite falava alto demais para cinco anos de idade. Cada esquina parecia girar com passos, buzinas e vozes.",
                    "A CIDADE DE NOITE"),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Tá muito alto... vou colocar meu fome de ouvido pra achar o caminho quietinho."),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Quando o silêncio azul acender, siga a luz entre as casas até a praça da Prefeitura. Eu te espero lá.")
            };
        }

        public bool Advance()
        {
            if (IsComplete)
            {
                return false;
            }

            CurrentIndex++;
            return true;
        }

        public void Reset()
        {
            CurrentIndex = 0;
        }
    }
}
