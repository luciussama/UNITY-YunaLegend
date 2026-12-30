using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Pure 3D Animator choreographer for the three dancers (no Unity engine dependency).
    /// The trio follows one continuous eight-count score. Only Yuna interrupts a motif
    /// for an error, resuming its current phase on the next beat. Scripted interludes
    /// and the final bow remain part of the approved show.
    /// </summary>
    public sealed class TheatreDanceChoreographyState
    {
        public const string ModelsResourceFolder = "TheatreDance/Models";
        public const string SpriteResourceFolder = "TheatreDance/Sprites";
        public const string BackdropResourceName = "palco-vazio";

        public static readonly TheatreDanceClipId[] AllClips =
            (TheatreDanceClipId[])Enum.GetValues(typeof(TheatreDanceClipId));

        private const int BowTriggerKey = 100000;
        private const int ErrorTriggerBase = 200000;
        private const int ScriptedImprovTriggerBase = 400000;

        private readonly TheatreDanceChart chart;
        private readonly Random random;
        private int previousReaction = -1;
        private TheatreDanceClipId reaction;
        private double errorStartTime = -1.0;
        private double errorEndTime = -1.0;
        private int errorSequence;

        public double ErrorEndTime => errorEndTime;
        public bool HasActiveError(double musicTime) => errorEndTime > errorStartTime && musicTime >= errorStartTime && musicTime < errorEndTime;

        public TheatreDanceChoreographyState(TheatreDanceChart danceChart, int? randomSeed = null)
        {
            chart = danceChart ?? throw new ArgumentNullException(nameof(danceChart));
            random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();
        }

        public void OnJudged(int noteIndex, TheatreDanceJudgement judgement, double musicTime, BeatClock clock)
        {
            if (judgement != TheatreDanceJudgement.WrongDirection && judgement != TheatreDanceJudgement.Omission)
            {
                return;
            }

            int selected = random.Next(previousReaction < 0 ? 9 : 8);
            if (previousReaction >= 0 && selected >= previousReaction)
            {
                selected++;
            }

            previousReaction = selected;
            reaction = (TheatreDanceClipId)((int)TheatreDanceClipId.ErrorSpin + selected);
            errorSequence++;
            errorStartTime = musicTime;
            errorEndTime = clock != null ? clock.NextBeatTime(musicTime) : musicTime + 0.5;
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

            if (dancer == TheatreDanceDancerId.Yuna && HasActiveError(musicTime))
            {
                double duration = errorEndTime - errorStartTime;
                return new TheatreDanceAnimSample(reaction, ErrorTriggerBase + errorSequence,
                    true, true, false, (musicTime - errorStartTime) / duration, duration);
            }

            int currentBeat = run.Clock.BeatIndexAt(musicTime);
            foreach (int scriptedBeat in chart.scriptedBeats)
            {
                if (dancer == TheatreDanceDancerId.Yuna && currentBeat >= scriptedBeat && currentBeat < scriptedBeat + 2)
                {
                    double startTime = run.Clock.TimeOfBeat(scriptedBeat);
                    double duration = run.Clock.TimeOfBeat(scriptedBeat + 2) - startTime;
                    return new TheatreDanceAnimSample(TheatreDanceClipId.Improviso, ScriptedImprovTriggerBase + scriptedBeat,
                        false, true, false, (musicTime - startTime) / duration, duration);
                }
            }

            int beat = Math.Max(0, run.Clock.BeatIndexAt(musicTime));
            int stepStart = beat / 2 * 2;
            double start = run.Clock.TimeOfBeat(stepStart);
            double span = run.Clock.TimeOfBeat(stepStart + 2) - start;
            return new TheatreDanceAnimSample(TheatreDancePhraseCatalog.StepAt(beat), stepStart + 1,
                false, false, false, Math.Max(0.0, (musicTime - start) / span), span);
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
                case TheatreDanceClipId.HipSway: return "hip-sway";
                case TheatreDanceClipId.HipRoll: return "hip-roll";
                case TheatreDanceClipId.BeatJump: return "beat-jump";
                case TheatreDanceClipId.FingerSnap: return "finger-snap";
                case TheatreDanceClipId.Clap: return "clap";
                case TheatreDanceClipId.SideTurn: return "side-turn";
                case TheatreDanceClipId.BackTurn: return "back-turn";
                case TheatreDanceClipId.FloorTouch: return "floor-touch";
                case TheatreDanceClipId.ErrorSpin: return "error-spin";
                case TheatreDanceClipId.ErrorSit: return "error-sit";
                case TheatreDanceClipId.ErrorBack: return "error-back";
                case TheatreDanceClipId.ErrorMarch: return "error-march";
                case TheatreDanceClipId.ErrorIdea: return "error-idea";
                case TheatreDanceClipId.ErrorDive: return "error-dive";
                case TheatreDanceClipId.ErrorShoe: return "error-shoe";
                case TheatreDanceClipId.ErrorConfused: return "error-confused";
                case TheatreDanceClipId.ErrorCat: return "error-cat";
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
