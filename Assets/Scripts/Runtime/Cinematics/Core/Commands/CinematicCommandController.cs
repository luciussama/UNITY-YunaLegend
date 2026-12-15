using System;
using YunaLegend.Dialogue.Core;

namespace YunaLegend.Cinematics.Core
{
    /// <summary>Common cinematic playback authority, separating authored playhead and continuous visual time.</summary>
    public sealed class CinematicCommandController
    {
        private string activeCue;
        private float readingElapsed;
        public float VisualElapsed { get; private set; }
        public float ReadingElapsed => readingElapsed;

        public static bool ShouldAdvanceDialogue(string text, float elapsedSeconds, bool advanceRequested, bool canAdvance = true)
        {
            return DialogueCommandController.ShouldAdvance(text, elapsedSeconds, advanceRequested, canAdvance);
        }

        public static bool CanSkip(bool active, bool requested, bool mandatoryBlocked = false)
        {
            return CinematicCommandContract.CanSkip(active, requested, mandatoryBlocked);
        }

        public void Reset()
        {
            activeCue = null;
            readingElapsed = 0f;
            VisualElapsed = 0f;
        }

        public float AdvanceTimeline(float authoredTime, float deltaSeconds, string cueKey, string text,
            float cueEnd, bool advanceRequested, bool canAdvance = true)
        {
            float delta = Math.Max(0f, deltaSeconds);
            VisualElapsed += delta;
            if (string.IsNullOrWhiteSpace(text) || cueEnd <= authoredTime)
            {
                activeCue = null;
                readingElapsed = 0f;
                return authoredTime + delta;
            }
            if (!string.Equals(activeCue, cueKey, StringComparison.Ordinal))
            {
                activeCue = cueKey;
                readingElapsed = 0f;
            }
            readingElapsed += delta;
            if (ShouldAdvanceDialogue(text, readingElapsed, advanceRequested, canAdvance))
            {
                return cueEnd + CinematicCommandContract.BoundaryEpsilon;
            }
            return Math.Min(authoredTime + delta, cueEnd - CinematicCommandContract.BoundaryEpsilon);
        }
    }
}
