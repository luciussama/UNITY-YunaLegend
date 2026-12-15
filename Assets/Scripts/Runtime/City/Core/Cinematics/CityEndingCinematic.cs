using YunaLegend.Cinematics.Core;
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
                    DialogueVoice.Narrator,
                    "Diante das luzes calmas do teatro,\no barulho da cidade enfim se dobrou em silêncio."),
                new CityDialogueLine(
                    DialogueVoice.Yuna,
                    "Chegamos! Aqui eu nem preciso mais do meu fome de ouvido… não dói mais."),
                new CityDialogueLine(
                    DialogueVoice.Nanda,
                    "Você atravessou a noite inteira e não desistiu, Yuna. Agora vai lá brilhar com seus amigos!"),
                new CityDialogueLine(
                    DialogueVoice.Narrator,
                    "Entre o silêncio conquistado e a cortina prestes a abrir,\na noite finalmente ficou do tamanho de um sonho.",
                    "PRONTO PARA O PALCO")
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
                    if (_beatTimer >= 0.85f)
                    {
                        Beat = CityEndingBeat.LoweringEarmuffs;
                        CurrentLineIndex = 0;
                        _beatTimer = 0f;
                    }
                    break;

                case CityEndingBeat.LoweringEarmuffs:
                    if (CinematicCommandController.ShouldAdvanceDialogue(CurrentLine.Text, _beatTimer, advanceRequested))
                    {
                        Beat = CityEndingBeat.NandaReunion;
                        CurrentLineIndex = 1;
                        _beatTimer = 0f;
                    }
                    break;

                case CityEndingBeat.NandaReunion:
                    if (CinematicCommandController.ShouldAdvanceDialogue(CurrentLine.Text, _beatTimer, advanceRequested))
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
