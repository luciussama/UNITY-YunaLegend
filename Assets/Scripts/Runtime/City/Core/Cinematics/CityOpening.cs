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
                    "A noite inteira parecia vestida de festa.\nMas, para cinco anos de idade, a cidade ainda falava alto demais.",
                    "A NOITE DO TEATRO"),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Olha o meu vestido, Nanda! Hoje é a peça de fim de ano da escolinha!"),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Você está linda, Yuna! Mas precisamos ir depressa — seus amigos da escola já estão todos no teatro esperando por você!"),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Eu não quero me atrasar… vou levar o meu fome de ouvido caso a rua fique muito barulhenta."),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Ótima ideia. Quando o barulho e a multidão fecharem a rua, coloque o seu fome de ouvido — só o caminho certo vai abrir passagem.")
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
