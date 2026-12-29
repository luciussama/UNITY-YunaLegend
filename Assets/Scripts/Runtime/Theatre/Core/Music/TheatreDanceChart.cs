using System;
namespace YunaLegend.Theatre.Core
{
    /// <summary>Versioned measured timestamps; nominal BPM never schedules a dance note.</summary>
    [Serializable]
    public sealed class TheatreDanceChart
    {
        public int version;
        public string sourceSha256;
        public string generatorRule;
        public double duration;
        public double[] beatTimes;
        public int[] scriptedBeats;
        public TheatreDanceNote[] notes;

        public BeatClock CreateClock()
        {
            Validate();
            return new BeatClock(new BeatGrid(0.5013, 4, 0, beatTimes, duration));
        }

        public void Validate()
        {
            if (beatTimes == null || beatTimes.Length != 412 || duration <= beatTimes[411]
                || notes == null || scriptedBeats == null || scriptedBeats.Length < 2 || scriptedBeats.Length > 3)
            {
                throw new ArgumentException("Dance chart requires 412 measured beats and 2–3 improvisations.");
            }
            for (int i = 0; i < beatTimes.Length; i++)
            {
                if (double.IsNaN(beatTimes[i]) || double.IsInfinity(beatTimes[i]) || beatTimes[i] < 0
                    || (i > 0 && beatTimes[i] <= beatTimes[i - 1]))
                {
                    throw new ArgumentException("Dance beats must increase strictly.");
                }
            }
            int previous = 1;
            foreach (TheatreDanceNote note in notes)
            {
                int mask = (int)note.directions;
                int bits = 0;
                for (int n = mask; n > 0; n >>= 1)
                {
                    bits += n & 1;
                }
                if (note.beat <= previous || note.beat >= 400 || mask < 1 || mask > 15 || bits > 2)
                {
                    throw new ArgumentException("Notes must be single/double taps on beats 2..399.");
                }
                previous = note.beat;
            }
            previous = 1;
            foreach (int beat in scriptedBeats)
            {
                if (beat <= previous || beat >= 398)
                {
                    throw new ArgumentException("Invalid improvisation beat.");
                }
                previous = beat;
            }
        }
    }
}
