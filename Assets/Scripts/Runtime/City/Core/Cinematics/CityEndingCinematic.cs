using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Core
{
    public sealed class CityEndingCinematic
    {
        private readonly IReadOnlyList<CityDialogueLine> _lines;
        private float _beatTimer;

        public CityEndingBeat Beat { get; private set; }
        public int CurrentLineIndex { get; private set; }
        public bool IsComplete => Beat == CityEndingBeat.Complete;
        public bool EarmuffsLowered => Beat >= CityEndingBeat.LoweringEarmuffs;
        public float ReliefBlend { get; private set; }

        public CityDialogueLine CurrentLine =>
            CurrentLineIndex < _lines.Count ? _lines[CurrentLineIndex] : default;

        public bool HasVisibleDialogue =>
            Beat == CityEndingBeat.LoweringEarmuffs || Beat == CityEndingBeat.NandaReunion;

        public CityEndingCinematic()
        {
            _lines = new[]
            {
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Aqui na praça não dói mais o ouvido... eu consegui chegar!"),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Você transformou o barulho em caminho, Yuna. Agora podemos respirar em paz sob as lanternas."),
                new CityDialogueLine(
                    DialogueVoice.Narrator,
                    "Sob a luz calma da Prefeitura, a noite finalmente ficou do tamanho de um abraço.",
                    "SILÊNCIO ENCONTRADO")
            };
        }

        public void Begin()
        {
            Beat = CityEndingBeat.ApproachingPlaza;
            CurrentLineIndex = 0;
            _beatTimer = 0f;
            ReliefBlend = 0f;
        }

        public void Step(float dt, bool advanceRequested)
        {
            if (IsComplete)
            {
                return;
            }

            if (dt > 0f)
            {
                _beatTimer += dt;
                ReliefBlend = Clamp01(ReliefBlend + dt * 0.65f);
            }

            switch (Beat)
            {
                case CityEndingBeat.ApproachingPlaza:
                    if (_beatTimer >= 0.85f || advanceRequested)
                    {
                        Beat = CityEndingBeat.LoweringEarmuffs;
                        CurrentLineIndex = 0;
                        _beatTimer = 0f;
                    }
                    break;

                case CityEndingBeat.LoweringEarmuffs:
                    if (advanceRequested || _beatTimer >= 5.5f)
                    {
                        Beat = CityEndingBeat.NandaReunion;
                        CurrentLineIndex = 1;
                        _beatTimer = 0f;
                    }
                    break;

                case CityEndingBeat.NandaReunion:
                    if (advanceRequested || _beatTimer >= 5.5f)
                    {
                        if (CurrentLineIndex + 1 < _lines.Count)
                        {
                            CurrentLineIndex++;
                            _beatTimer = 0f;
                        }
                        else
                        {
                            Beat = CityEndingBeat.Complete;
                            _beatTimer = 0f;
                        }
                    }
                    break;
            }
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
