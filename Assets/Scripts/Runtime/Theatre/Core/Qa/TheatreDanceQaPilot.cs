namespace YunaLegend.Theatre.Core
{
    /// <summary>Deterministic real-time taps, including chords, omissions and wrong directions.</summary>
    public sealed class TheatreDanceQaPilot
    {
        private int next;
        private readonly bool mistakes;
        public TheatreDanceQaPilot(bool includeMistakes)
        {
            mistakes = includeMistakes;
        }
        public TheatreDanceDirection Poll(TheatreDanceRun run, double time)
        {
            if (next >= run.Chart.notes.Length || time < run.NoteTime(next))
            {
                return TheatreDanceDirection.None;
            }
            int index = next++;
            if (mistakes && index % 17 == 3)
            {
                return TheatreDanceDirection.None;
            }
            if (mistakes && index % 23 == 5)
            {
                for (int bit = 1; bit <= 8; bit <<= 1)
                {
                    if (((int)run.Chart.notes[index].directions & bit) == 0)
                    {
                        return (TheatreDanceDirection)bit;
                    }
                }
            }
            return run.Chart.notes[index].directions;
        }
    }
}
