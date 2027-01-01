using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>Fall-and-rewind gags, deliberately separate from the choreography manifest.</summary>
    [Serializable]
    public sealed class TheatreDanceClumsyCatalog
    {
        public int version = 1;
        public TheatreDanceClumsyEntry[] clips = Array.Empty<TheatreDanceClumsyEntry>();

        public bool HasClips => clips != null && clips.Length == 3;

        public static bool IsClumsyState(string stateName)
        {
            return stateName != null && stateName.StartsWith("clumsy-", StringComparison.Ordinal);
        }

        /// <summary>Choose a whole beat window while preserving the natural mocap speed.</summary>
        public static int WindowBeats(BeatClock clock, double start, float length)
        {
            int firstBeat = clock.BeatIndexAt(start);
            int best = 1;
            double bestDistance = double.MaxValue;
            for (int beats = 1; beats <= 32; beats++)
            {
                double duration = clock.TimeOfBeat(firstBeat + beats) - start;
                double rate = length / duration;
                if (rate < 0.9 - 1e-6 || rate > 1.1 + 1e-6)
                {
                    continue;
                }
                double distance = Math.Abs(1.0 - rate);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = beats;
                }
            }
            if (bestDistance == double.MaxValue)
            {
                throw new InvalidOperationException("No beat window preserves clumsy playback within 0.9–1.1.");
            }
            return best;
        }
    }
}
