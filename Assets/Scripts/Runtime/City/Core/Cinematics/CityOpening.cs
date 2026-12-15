using YunaLegend.Cinematics.Core;
using System;
using System.Collections.Generic;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.City.Core
{
    /// <summary>
    /// Opening interior cinematic inside 5-year-old Yuna's cozy home at night:
    /// 1) Dialogue beats inside her house with Nanda (animated idle/breathing/blinking).
    /// 2) Animated walk-out across the entryway toward the ajar front door before fading into the 3D nocturnal street.
    /// </summary>
    public sealed class CityOpening
    {
        private float _lineElapsed;
        private const float WalkOutDurationSeconds = 1.65f;
        private const float ChapterCardDurationSeconds = 2.60f;
        private readonly IReadOnlyList<CityDialogueLine> _lines;

        public int CurrentIndex { get; private set; }
        public bool HasVisibleDialogue => CurrentIndex < _lines.Count;
        public bool IsWalkingOut { get; private set; }
        public float WalkOutProgress { get; private set; }
        public bool IsShowingChapterCard { get; private set; }
        public float ChapterCardProgress { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float WalkCycle { get; private set; }
        public int LineCount => _lines.Count;
        public string ChapterTitle => "Capítulo 2";

        public float ChapterCardAlpha
        {
            get
            {
                if (!IsShowingChapterCard)
                {
                    return 0f;
                }

                float t = ChapterCardProgress * ChapterCardDurationSeconds;
                float fadeIn = SmoothStep(0.0f, 0.35f, t);
                float fadeOut = 1f - SmoothStep(2.00f, ChapterCardDurationSeconds, t);
                return Clamp01(fadeIn * fadeOut);
            }
        }

        public bool IsComplete =>
            CurrentIndex >= _lines.Count &&
            WalkOutProgress >= 1f &&
            (!IsShowingChapterCard || ChapterCardProgress >= 1f);

        public float YunaX => IsWalkingOut
            ? 0.34f + (0.86f - 0.34f) * Math.Min(1f, WalkOutProgress / 0.82f)
            : 0.34f;

        public CityDialogueLine CurrentLine =>
            HasVisibleDialogue ? _lines[CurrentIndex] : default;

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

        public void Step(float dt, bool advanceDialogue)
        {
            if (dt > 0f)
            {
                ElapsedSeconds += dt;
            }

            if (HasVisibleDialogue)
            {
                _lineElapsed += System.Math.Max(0f, dt);
                if (CinematicCommandController.ShouldAdvanceDialogue(CurrentLine.Text, _lineElapsed, advanceDialogue))
                {
                    Advance();
                }
                return;
            }

            if (IsWalkingOut && WalkOutProgress < 1f && dt > 0f)
            {
                WalkOutProgress = Math.Min(1f, WalkOutProgress + dt / WalkOutDurationSeconds);
                WalkCycle += dt * 7.8f;
                if (WalkOutProgress >= 1f)
                {
                    IsWalkingOut = false;
                    IsShowingChapterCard = true;
                    ChapterCardProgress = 0f;
                }
            }
            else if (IsShowingChapterCard && ChapterCardProgress < 1f && dt > 0f)
            {
                ChapterCardProgress = Math.Min(1f, ChapterCardProgress + dt / ChapterCardDurationSeconds);
            }
        }

        public bool Advance()
        {
            if (IsComplete)
            {
                return false;
            }

            if (CurrentIndex < _lines.Count)
            {
                CurrentIndex++;
                _lineElapsed = 0f;
                if (CurrentIndex >= _lines.Count)
                {
                    IsWalkingOut = true;
                    WalkOutProgress = 0f;
                }
                return true;
            }

            if (IsWalkingOut)
            {
                WalkOutProgress = 1f;
                IsWalkingOut = false;
                IsShowingChapterCard = true;
                ChapterCardProgress = 0f;
                return true;
            }

            if (IsShowingChapterCard)
            {
                ChapterCardProgress = 1f;
                return true;
            }

            return false;
        }

        public void Reset()
        {
            CurrentIndex = 0;
            _lineElapsed = 0f;
            IsWalkingOut = false;
            WalkOutProgress = 0f;
            IsShowingChapterCard = false;
            ChapterCardProgress = 0f;
            ElapsedSeconds = 0f;
            WalkCycle = 0f;
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0)
            {
                return x >= edge1 ? 1f : 0f;
            }

            float u = Clamp01((x - edge0) / (edge1 - edge0));
            return u * u * (3f - 2f * u);
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
