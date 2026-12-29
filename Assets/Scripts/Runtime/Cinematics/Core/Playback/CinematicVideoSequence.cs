using System;

namespace YunaLegend.Cinematics.Core
{
    /// <summary>Each completion advances exactly one clip; delayed callbacks cannot consume the next beat.</summary>
    public sealed class CinematicVideoSequence
    {
        public int ClipCount { get; }
        public int ClipIndex { get; private set; }
        public bool IsFinished => ClipIndex >= ClipCount;

        public CinematicVideoSequence(int clipCount)
        {
            if (clipCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(clipCount));
            }
            ClipCount = clipCount;
        }

        public bool TryCompleteClip(int completedIndex)
        {
            if (IsFinished || completedIndex != ClipIndex)
            {
                return false;
            }
            ClipIndex++;
            return true;
        }
    }
}
