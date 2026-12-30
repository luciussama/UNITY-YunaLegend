using System;
using System.Collections.Generic;

namespace YunaLegend.Theatre.Core
{
    public enum TheatreDanceDancerId
    {
        Azul = 0,
        Yuna = 1,
        Amarela = 2
    }

    public enum TheatreDanceClipId
    {
        IdleSway = 0,
        PassoCima = 1,
        PassoBaixo = 2,
        PassoEsquerda = 3,
        PassoDireita = 4,
        Improviso = 5,
        Reverencia = 6
    }

    public readonly struct TheatreDanceAnimSample
    {
        public TheatreDanceClipId Clip { get; }
        public string StateName { get; }
        public int TriggerKey { get; }
        public bool IsError { get; }
        public bool IsImprov { get; }
        public bool IsBow { get; }

        public TheatreDanceAnimSample(
            TheatreDanceClipId clip,
            int triggerKey,
            bool isError,
            bool isImprov,
            bool isBow)
        {
            Clip = clip;
            StateName = TheatreDanceChoreographyState.ClipStateName(clip);
            TriggerKey = triggerKey;
            IsError = isError;
            IsImprov = isImprov;
            IsBow = isBow;
        }
    }

    /// <summary>
    /// Pure 3D Animator choreographer for the three dancers (no Unity engine dependency).
    /// Friends always execute the chart choreography; Yuna executes the step on Hit and
    /// switches to improviso on WrongDirection/Omission or scripted improv beats; all three
    /// synchronize into reverencia at Bow/Complete.
    /// </summary>
    public sealed class TheatreDanceChoreographyState
    {
        public const string ModelsResourceFolder = "TheatreDance/Models";
        public const string SpriteResourceFolder = "TheatreDance/Sprites";
        public const string BackdropResourceName = "palco-vazio";

        public static readonly TheatreDanceClipId[] AllClips =
        {
            TheatreDanceClipId.IdleSway,
            TheatreDanceClipId.PassoCima,
            TheatreDanceClipId.PassoBaixo,
            TheatreDanceClipId.PassoEsquerda,
            TheatreDanceClipId.PassoDireita,
            TheatreDanceClipId.Improviso,
            TheatreDanceClipId.Reverencia
        };

        private const int BowTriggerKey = 100000;
        private const int ErrorTriggerBase = 200000;
        private const int HitTriggerBase = 300000;
        private const int ScriptedImprovTriggerBase = 400000;

        private readonly TheatreDanceChart chart;
        private readonly Dictionary<int, TheatreDanceDirection> noteByBeat = new Dictionary<int, TheatreDanceDirection>();
        private readonly Dictionary<int, int> chordOrdinalByBeat = new Dictionary<int, int>();
        private readonly HashSet<int> scriptedImprovBeats = new HashSet<int>();

        private double errorStartTime = -1.0;
        private double errorEndTime = -1.0;
        private int errorSequence;

        private TheatreDanceClipId? activeHitClip;
        private double hitStartTime = -1.0;
        private double hitEndTime = -1.0;
        private int hitSequence;

        public double ErrorEndTime => errorEndTime;
        public bool HasActiveError(double musicTime) => errorEndTime > errorStartTime && musicTime >= errorStartTime && musicTime < errorEndTime;

        public TheatreDanceChoreographyState(TheatreDanceChart danceChart)
        {
            chart = danceChart ?? throw new ArgumentNullException(nameof(danceChart));

            int chordCount = 0;
            if (chart.notes != null)
            {
                foreach (TheatreDanceNote note in chart.notes)
                {
                    noteByBeat[note.beat] = note.directions;
                    if (CountDirectionBits(note.directions) >= 2)
                    {
                        chordOrdinalByBeat[note.beat] = chordCount++;
                    }
                }
            }

            if (chart.scriptedBeats != null)
            {
                foreach (int startBeat in chart.scriptedBeats)
                {
                    scriptedImprovBeats.Add(startBeat);
                    scriptedImprovBeats.Add(startBeat + 1);
                }
            }
        }

        public void OnJudged(int noteIndex, TheatreDanceJudgement judgement, double musicTime, BeatClock clock)
        {
            double beatDuration = ResolveBeatDuration(musicTime, clock);

            if (judgement == TheatreDanceJudgement.WrongDirection || judgement == TheatreDanceJudgement.Omission)
            {
                errorSequence++;
                errorStartTime = musicTime;
                // Hold improviso for ~2 beats (~1.0s) so the full clumsy 360 spin plays clearly.
                errorEndTime = musicTime + beatDuration * 2.0;
                activeHitClip = null;
                return;
            }

            if (judgement == TheatreDanceJudgement.Hit && chart.notes != null && noteIndex >= 0 && noteIndex < chart.notes.Length)
            {
                TheatreDanceNote note = chart.notes[noteIndex];
                int chordOrd = chordOrdinalByBeat.TryGetValue(note.beat, out int ord) ? ord : note.beat;
                activeHitClip = MapDirectionToClip(note.directions, chordOrd);
                hitSequence++;
                hitStartTime = musicTime;
                double noteTime = chart.beatTimes != null && note.beat >= 0 && note.beat < chart.beatTimes.Length
                    ? chart.beatTimes[note.beat]
                    : musicTime;
                double beatEnd = Math.Max(musicTime, noteTime) + beatDuration * 0.92;
                hitEndTime = Math.Max(musicTime + beatDuration * 0.85, beatEnd);
                // A clean hit overrides any lingering error once the player catches back up.
                if (musicTime >= errorEndTime)
                {
                    errorEndTime = -1.0;
                }
            }
        }

        public TheatreDanceAnimSample Sample(TheatreDanceRun run, double musicTime, TheatreDanceDancerId dancer)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (run.Phase == TheatreDancePhase.Bow
                || run.Phase == TheatreDancePhase.Complete
                || (chart.beatTimes != null && chart.beatTimes.Length > 400 && musicTime >= chart.beatTimes[400]))
            {
                return new TheatreDanceAnimSample(
                    TheatreDanceClipId.Reverencia,
                    BowTriggerKey,
                    isError: false,
                    isImprov: false,
                    isBow: true);
            }

            int beat = run.Clock.BeatIndexAt(musicTime);

            if (dancer == TheatreDanceDancerId.Yuna)
            {
                if (HasActiveError(musicTime))
                {
                    return new TheatreDanceAnimSample(
                        TheatreDanceClipId.Improviso,
                        ErrorTriggerBase + errorSequence,
                        isError: true,
                        isImprov: true,
                        isBow: false);
                }

                if (scriptedImprovBeats.Contains(beat))
                {
                    int group = scriptedImprovBeats.Contains(beat - 1) ? beat - 1 : beat;
                    return new TheatreDanceAnimSample(
                        TheatreDanceClipId.Improviso,
                        ScriptedImprovTriggerBase + group,
                        isError: false,
                        isImprov: true,
                        isBow: false);
                }

                if (activeHitClip.HasValue && musicTime >= hitStartTime && musicTime < hitEndTime)
                {
                    return new TheatreDanceAnimSample(
                        activeHitClip.Value,
                        HitTriggerBase + hitSequence,
                        isError: false,
                        isImprov: false,
                        isBow: false);
                }

                return new TheatreDanceAnimSample(
                    TheatreDanceClipId.IdleSway,
                    triggerKey: 0,
                    isError: false,
                    isImprov: false,
                    isBow: false);
            }

            // Azul and Amarela ALWAYS execute the exact chart choreography in unison.
            if (run.Phase == TheatreDancePhase.Dancing && noteByBeat.TryGetValue(beat, out TheatreDanceDirection step))
            {
                int chordOrd = chordOrdinalByBeat.TryGetValue(beat, out int ord) ? ord : beat;
                return new TheatreDanceAnimSample(
                    MapDirectionToClip(step, chordOrd),
                    triggerKey: beat + 1,
                    isError: false,
                    isImprov: false,
                    isBow: false);
            }

            return new TheatreDanceAnimSample(
                TheatreDanceClipId.IdleSway,
                triggerKey: 0,
                isError: false,
                isImprov: false,
                isBow: false);
        }

        public static TheatreDanceClipId MapDirectionToClip(TheatreDanceDirection step, int chordOrdinal)
        {
            if (step == TheatreDanceDirection.Up)
            {
                return TheatreDanceClipId.PassoCima;
            }

            if (step == TheatreDanceDirection.Down)
            {
                return TheatreDanceClipId.PassoBaixo;
            }

            if (step == TheatreDanceDirection.Left)
            {
                return TheatreDanceClipId.PassoEsquerda;
            }

            if (step == TheatreDanceDirection.Right)
            {
                return TheatreDanceClipId.PassoDireita;
            }

            if (CountDirectionBits(step) >= 2)
            {
                if ((step & TheatreDanceDirection.Up) != 0)
                {
                    return TheatreDanceClipId.PassoCima;
                }

                return (chordOrdinal & 1) == 0
                    ? TheatreDanceClipId.PassoEsquerda
                    : TheatreDanceClipId.PassoDireita;
            }

            return TheatreDanceClipId.IdleSway;
        }

        public static string ClipStateName(TheatreDanceClipId clip)
        {
            switch (clip)
            {
                case TheatreDanceClipId.IdleSway: return "idle-sway";
                case TheatreDanceClipId.PassoCima: return "passo-cima";
                case TheatreDanceClipId.PassoBaixo: return "passo-baixo";
                case TheatreDanceClipId.PassoEsquerda: return "passo-esquerda";
                case TheatreDanceClipId.PassoDireita: return "passo-direita";
                case TheatreDanceClipId.Improviso: return "improviso";
                case TheatreDanceClipId.Reverencia: return "reverencia";
                default: throw new ArgumentOutOfRangeException(nameof(clip), clip, "Unsupported dance clip.");
            }
        }

        public static string DancerPrefabResourcePath(TheatreDanceDancerId dancer)
        {
            switch (dancer)
            {
                case TheatreDanceDancerId.Azul: return ModelsResourceFolder + "/DancerAzul";
                case TheatreDanceDancerId.Yuna: return ModelsResourceFolder + "/DancerYuna";
                case TheatreDanceDancerId.Amarela: return ModelsResourceFolder + "/DancerAmarela";
                default: throw new ArgumentOutOfRangeException(nameof(dancer), dancer, "Unsupported dancer id.");
            }
        }

        public static string BackdropResourcePath()
        {
            return SpriteResourceFolder + "/" + BackdropResourceName;
        }

        private double ResolveBeatDuration(double musicTime, BeatClock clock)
        {
            int beat = clock != null ? clock.BeatIndexAt(musicTime) : 0;
            if (chart.beatTimes != null && beat >= 0 && beat + 1 < chart.beatTimes.Length)
            {
                double span = chart.beatTimes[beat + 1] - chart.beatTimes[beat];
                if (span >= 0.30 && span <= 0.85)
                {
                    return span;
                }
            }

            return 0.50;
        }

        private static int CountDirectionBits(TheatreDanceDirection direction)
        {
            int mask = (int)direction;
            int count = 0;
            while (mask > 0)
            {
                count += mask & 1;
                mask >>= 1;
            }

            return count;
        }
    }
}
