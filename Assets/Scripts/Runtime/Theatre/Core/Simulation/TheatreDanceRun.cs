using System;
using System.Collections.Generic;
namespace YunaLegend.Theatre.Core
{
    /// <summary>No failure state. Every judgement changes warmth; funny steps stay beat aligned.</summary>
    public sealed class TheatreDanceRun
    {
        private readonly TheatreDanceDirection[] received;
        private readonly bool[] resolved;
        private readonly List<int> improvisations = new List<int>();
        private double time;
        public TheatreDanceChart Chart { get; }
        public BeatClock Clock { get; }
        public double HitWindow { get; }
        public float Warmth { get; private set; }
        public int Hits { get; private set; }
        public int Mistakes { get; private set; }
        public TheatreDancePhase Phase { get; private set; }
        public event Action<int, TheatreDanceJudgement> Judged;

        public TheatreDanceRun(TheatreDanceChart chart, bool hasTouch, float initialWarmth = TheatreDanceEntryPolicy.NormalInitialWarmth)
        {
            Warmth = Math.Max(0f, Math.Min(1f, initialWarmth));
            Chart = chart;
            Clock = chart.CreateClock();
            HitWindow = TheatreDanceFraming.ReceptorOverlapWindowSeconds();
            received = new TheatreDanceDirection[chart.notes.Length];
            resolved = new bool[chart.notes.Length];
            improvisations.AddRange(chart.scriptedBeats);
        }

        public bool Resolved(int index) => resolved[index];
        public TheatreDanceDirection Remaining(int index) => Chart.notes[index].directions & ~received[index];
        public double NoteTime(int index) => Chart.beatTimes[Chart.notes[index].beat];

        public void Advance(double musicTime)
        {
            if (double.IsNaN(musicTime) || double.IsInfinity(musicTime) || musicTime < time)
            {
                return;
            }
            time = musicTime;
            Phase = time >= Chart.duration ? TheatreDancePhase.Complete
                : time >= Chart.beatTimes[400] ? TheatreDancePhase.Bow
                : time >= Chart.beatTimes[2] ? TheatreDancePhase.Dancing : TheatreDancePhase.Entrance;
            for (int i = 0; i < resolved.Length; i++)
            {
                if (!resolved[i] && time > NoteTime(i) + HitWindow + 1e-9)
                {
                    Resolve(i, TheatreDanceJudgement.Omission, NoteTime(i) + HitWindow);
                }
            }
        }

        public TheatreDanceJudgement Press(TheatreDanceDirection direction, double musicTime)
        {
            Advance(musicTime);
            if (Phase == TheatreDancePhase.Bow || Phase == TheatreDancePhase.Complete || direction == TheatreDanceDirection.None)
            {
                return TheatreDanceJudgement.Ignored;
            }
            int nearest = -1;
            double distance = HitWindow + 1e-9;
            for (int i = 0; i < resolved.Length; i++)
            {
                double delta = Math.Abs(NoteTime(i) - musicTime);
                if (!resolved[i] && delta <= distance)
                {
                    nearest = i;
                    distance = delta;
                }
            }
            if (nearest < 0)
            {
                return TheatreDanceJudgement.Ignored;
            }
            if ((Chart.notes[nearest].directions & direction) != direction)
            {
                Resolve(nearest, TheatreDanceJudgement.WrongDirection, musicTime);
                return TheatreDanceJudgement.WrongDirection;
            }
            received[nearest] |= direction;
            if (Remaining(nearest) == TheatreDanceDirection.None)
            {
                Resolve(nearest, TheatreDanceJudgement.Hit, musicTime);
            }
            return TheatreDanceJudgement.Hit;
        }

        public bool ImprovisingAt(double musicTime)
        {
            int beat = Clock.BeatIndexAt(musicTime);
            foreach (int start in improvisations)
            {
                if (beat >= start && beat < start + 2)
                {
                    return true;
                }
            }
            return false;
        }

        public TheatreDanceDirection ChoreographyAt(double musicTime)
        {
            int beat = Clock.BeatIndexAt(musicTime);
            TheatreDanceDirection step = TheatreDanceDirection.Down;
            foreach (TheatreDanceNote note in Chart.notes)
            {
                if (note.beat > beat)
                {
                    break;
                }
                step = note.directions;
            }
            return step;
        }

        private void Resolve(int index, TheatreDanceJudgement judgement, double judgedTime)
        {
            resolved[index] = true;
            if (judgement == TheatreDanceJudgement.Hit)
            {
                Hits++;
                Warmth = Math.Min(1f, Warmth + 0.025f);
            }
            else
            {
                Mistakes++;
                Warmth = Math.Max(0f, Warmth - 0.04f);
                int beat = Clock.BeatIndexAt(judgedTime);
                if (Clock.PhaseInBeatAt(judgedTime) > 1e-7)
                {
                    beat++;
                }
                if (beat < 400)
                {
                    improvisations.Add(beat);
                }
            }
            Judged?.Invoke(index, judgement);
        }
    }
}
