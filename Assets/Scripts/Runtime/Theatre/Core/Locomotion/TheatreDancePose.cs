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

    public enum TheatreDancePoseId
    {
        Ready = 0,
        Bounce = 1,
        Side = 2,
        Up = 3,
        Open = 4,
        Down = 5,
        Jump = 6,
        Spin = 7,
        ImprovTongue = 8,
        ImprovCat = 9,
        Bow = 10,
        ErrorSlip = 11,
        ErrorDizzySit = 12,
        ErrorSkirtHead = 13,
        ErrorMarch = 14,
        ErrorDizzySpin = 15,
        ErrorTripLaugh = 16,
        ErrorShoeFly = 17,
        ErrorConfused = 18
    }

    public readonly struct TheatreDancePoseSample
    {
        public TheatreDancePoseId Pose { get; }
        public bool FlipX { get; }
        public bool IsError { get; }
        public bool IsImprov { get; }
        public bool IsBow { get; }

        public TheatreDancePoseSample(TheatreDancePoseId pose, bool flipX, bool isError, bool isImprov, bool isBow)
        {
            Pose = pose;
            FlipX = flipX;
            IsError = isError;
            IsImprov = isImprov;
            IsBow = isBow;
        }
    }

    /// <summary>Pure painted-pose choreographer for the three dancers (no bone rig, no Unity engine dependency).</summary>
    public sealed class TheatreDancePoseState
    {
        public const string SpriteResourceFolder = "TheatreDance/Sprites";
        public const string BackdropResourceName = "palco-vazio";

        public static readonly TheatreDancePoseId[] ErrorPoses =
        {
            TheatreDancePoseId.ErrorSlip,
            TheatreDancePoseId.ErrorDizzySit,
            TheatreDancePoseId.ErrorSkirtHead,
            TheatreDancePoseId.ErrorMarch,
            TheatreDancePoseId.ErrorDizzySpin,
            TheatreDancePoseId.ErrorTripLaugh,
            TheatreDancePoseId.ErrorShoeFly,
            TheatreDancePoseId.ErrorConfused
        };

        private static readonly TheatreDancePoseId[] ImprovPoses =
        {
            TheatreDancePoseId.ImprovTongue,
            TheatreDancePoseId.ImprovCat
        };

        private readonly TheatreDanceChart chart;
        private readonly Func<int, int> randomInt;
        private readonly Dictionary<int, TheatreDanceDirection> noteByBeat = new Dictionary<int, TheatreDanceDirection>();
        private readonly Dictionary<int, int> lateralOrdinalByBeat = new Dictionary<int, int>();
        private readonly Dictionary<int, TheatreDancePoseId> scriptedImprovByBeat = new Dictionary<int, TheatreDancePoseId>();

        private TheatreDancePoseId? lastErrorPose;
        private TheatreDancePoseId? activeErrorPose;
        private double errorStartTime = -1.0;
        private double errorEndTime = -1.0;

        public TheatreDancePoseId? ActiveErrorPose => activeErrorPose;
        public TheatreDancePoseId? LastErrorPose => lastErrorPose;
        public double ErrorEndTime => errorEndTime;

        public TheatreDancePoseState(TheatreDanceChart danceChart, Func<int, int> nextRandomInt = null)
        {
            chart = danceChart ?? throw new ArgumentNullException(nameof(danceChart));
            if (nextRandomInt != null)
            {
                randomInt = nextRandomInt;
            }
            else
            {
                var rng = new Random();
                randomInt = maxExclusive => rng.Next(maxExclusive);
            }

            int lateralCount = 0;
            if (chart.notes != null)
            {
                foreach (TheatreDanceNote note in chart.notes)
                {
                    noteByBeat[note.beat] = note.directions;
                    if (note.directions == TheatreDanceDirection.Left || note.directions == TheatreDanceDirection.Right)
                    {
                        lateralOrdinalByBeat[note.beat] = lateralCount++;
                    }
                }
            }

            if (chart.scriptedBeats != null)
            {
                int improvTick = 0;
                foreach (int startBeat in chart.scriptedBeats)
                {
                    scriptedImprovByBeat[startBeat] = ImprovPoses[improvTick % ImprovPoses.Length];
                    improvTick++;
                    scriptedImprovByBeat[startBeat + 1] = ImprovPoses[improvTick % ImprovPoses.Length];
                    improvTick++;
                }
            }
        }

        public void OnJudged(TheatreDanceJudgement judgement, double musicTime, BeatClock clock)
        {
            if (judgement != TheatreDanceJudgement.WrongDirection && judgement != TheatreDanceJudgement.Omission)
            {
                return;
            }

            TheatreDancePoseId chosen = PickNextErrorPose();
            double beatDuration = ResolveBeatDuration(musicTime, clock);
            errorStartTime = musicTime;
            errorEndTime = musicTime + beatDuration;
            activeErrorPose = chosen;
            lastErrorPose = chosen;
        }

        public TheatreDancePoseSample Sample(TheatreDanceRun run, double musicTime, TheatreDanceDancerId dancer)
        {
            if (run == null)
            {
                throw new ArgumentNullException(nameof(run));
            }

            if (run.Phase == TheatreDancePhase.Bow
                || run.Phase == TheatreDancePhase.Complete
                || musicTime >= run.Chart.beatTimes[400])
            {
                return new TheatreDancePoseSample(TheatreDancePoseId.Bow, flipX: false, isError: false, isImprov: false, isBow: true);
            }

            int beat = run.Clock.BeatIndexAt(musicTime);

            if (dancer == TheatreDanceDancerId.Yuna)
            {
                if (activeErrorPose.HasValue && musicTime >= errorStartTime && musicTime < errorEndTime)
                {
                    return new TheatreDancePoseSample(activeErrorPose.Value, flipX: false, isError: true, isImprov: false, isBow: false);
                }

                if (scriptedImprovByBeat.TryGetValue(beat, out TheatreDancePoseId improvPose))
                {
                    return new TheatreDancePoseSample(improvPose, flipX: false, isError: false, isImprov: true, isBow: false);
                }
            }

            if (run.Phase == TheatreDancePhase.Dancing && noteByBeat.TryGetValue(beat, out TheatreDanceDirection step))
            {
                int lateralOrdinal = lateralOrdinalByBeat.TryGetValue(beat, out int ord) ? ord : beat;
                return SampleStepPose(step, lateralOrdinal, dancer);
            }

            TheatreDancePoseId idlePose = (beat & 1) == 0 ? TheatreDancePoseId.Ready : TheatreDancePoseId.Bounce;
            return new TheatreDancePoseSample(idlePose, flipX: false, isError: false, isImprov: false, isBow: false);
        }

        public static TheatreDancePoseSample SampleStepPose(
            TheatreDanceDirection step,
            int lateralOrdinal,
            TheatreDanceDancerId dancer)
        {
            if (CountDirectionBits(step) >= 2)
            {
                return new TheatreDancePoseSample(TheatreDancePoseId.Jump, flipX: false, isError: false, isImprov: false, isBow: false);
            }

            if (step == TheatreDanceDirection.Up)
            {
                return new TheatreDancePoseSample(TheatreDancePoseId.Up, flipX: false, isError: false, isImprov: false, isBow: false);
            }

            if (step == TheatreDanceDirection.Down)
            {
                return new TheatreDancePoseSample(TheatreDancePoseId.Down, flipX: false, isError: false, isImprov: false, isBow: false);
            }

            if (step == TheatreDanceDirection.Left || step == TheatreDanceDirection.Right)
            {
                TheatreDancePoseId lateralPose = (lateralOrdinal & 1) == 0
                    ? TheatreDancePoseId.Side
                    : TheatreDancePoseId.Open;
                bool flipX = ResolveLateralFlip(dancer, lateralPose, step);
                return new TheatreDancePoseSample(lateralPose, flipX, isError: false, isImprov: false, isBow: false);
            }

            return new TheatreDancePoseSample(TheatreDancePoseId.Ready, flipX: false, isError: false, isImprov: false, isBow: false);
        }

        public static bool ResolveLateralFlip(
            TheatreDanceDancerId dancer,
            TheatreDancePoseId pose,
            TheatreDanceDirection direction)
        {
            if (direction != TheatreDanceDirection.Left && direction != TheatreDanceDirection.Right)
            {
                return false;
            }

            // Natural painted kick/reach direction per sheet:
            // Yuna Side/Open -> Right; Azul Side -> Left, Open -> Right; Amarela Side/Open -> Left.
            bool naturallyRight = dancer == TheatreDanceDancerId.Yuna
                || (dancer == TheatreDanceDancerId.Azul && pose == TheatreDancePoseId.Open);

            return direction == TheatreDanceDirection.Left ? naturallyRight : !naturallyRight;
        }

        public static string SpriteResourceName(TheatreDanceDancerId dancer, TheatreDancePoseId pose)
        {
            if (dancer == TheatreDanceDancerId.Yuna)
            {
                switch (pose)
                {
                    case TheatreDancePoseId.Ready: return "dance_yuna_ready";
                    case TheatreDancePoseId.Bounce: return "dance_yuna_bounce";
                    case TheatreDancePoseId.Side: return "dance_yuna_side";
                    case TheatreDancePoseId.Up: return "dance_yuna_up";
                    case TheatreDancePoseId.Open: return "dance_yuna_open";
                    case TheatreDancePoseId.Down: return "dance_yuna_down";
                    case TheatreDancePoseId.Jump: return "dance_yuna_jump";
                    case TheatreDancePoseId.Spin: return "dance_yuna_spin";
                    case TheatreDancePoseId.ImprovTongue: return "dance_yuna_improv_tongue";
                    case TheatreDancePoseId.ImprovCat: return "dance_yuna_improv_cat";
                    case TheatreDancePoseId.Bow: return "dance_yuna_bow";
                    case TheatreDancePoseId.ErrorSlip: return "dance_yuna_error_slip";
                    case TheatreDancePoseId.ErrorDizzySit: return "dance_yuna_error_dizzy_sit";
                    case TheatreDancePoseId.ErrorSkirtHead: return "dance_yuna_error_skirt_head";
                    case TheatreDancePoseId.ErrorMarch: return "dance_yuna_error_march";
                    case TheatreDancePoseId.ErrorDizzySpin: return "dance_yuna_error_dizzy_spin";
                    case TheatreDancePoseId.ErrorTripLaugh: return "dance_yuna_error_trip_laugh";
                    case TheatreDancePoseId.ErrorShoeFly: return "dance_yuna_error_shoe_fly";
                    case TheatreDancePoseId.ErrorConfused: return "dance_yuna_error_confused";
                    default: throw new ArgumentOutOfRangeException(nameof(pose), pose, "Unsupported Yuna dance pose.");
                }
            }

            string prefix = dancer == TheatreDanceDancerId.Azul ? "dance_azul_" : "dance_amarela_";
            switch (pose)
            {
                case TheatreDancePoseId.Ready: return prefix + "ready";
                case TheatreDancePoseId.Bounce: return prefix + "bounce";
                case TheatreDancePoseId.Side: return prefix + "side";
                case TheatreDancePoseId.Up: return prefix + "up";
                case TheatreDancePoseId.Open: return prefix + "open";
                case TheatreDancePoseId.Down: return prefix + "down";
                case TheatreDancePoseId.Jump: return prefix + "jump";
                case TheatreDancePoseId.Spin: return prefix + "spin";
                case TheatreDancePoseId.Bow: return prefix + "bow";
                default: throw new ArgumentOutOfRangeException(nameof(pose), pose, "Unsupported friend dance pose.");
            }
        }

        public static string SpriteResourcePath(TheatreDanceDancerId dancer, TheatreDancePoseId pose)
        {
            return SpriteResourceFolder + "/" + SpriteResourceName(dancer, pose);
        }

        public static string BackdropResourcePath()
        {
            return SpriteResourceFolder + "/" + BackdropResourceName;
        }

        public static TheatreDancePoseId[] RequiredPosesFor(TheatreDanceDancerId dancer)
        {
            if (dancer == TheatreDanceDancerId.Yuna)
            {
                return new[]
                {
                    TheatreDancePoseId.Ready,
                    TheatreDancePoseId.Bounce,
                    TheatreDancePoseId.Side,
                    TheatreDancePoseId.Up,
                    TheatreDancePoseId.Open,
                    TheatreDancePoseId.Down,
                    TheatreDancePoseId.Jump,
                    TheatreDancePoseId.Spin,
                    TheatreDancePoseId.ImprovTongue,
                    TheatreDancePoseId.ImprovCat,
                    TheatreDancePoseId.Bow,
                    TheatreDancePoseId.ErrorSlip,
                    TheatreDancePoseId.ErrorDizzySit,
                    TheatreDancePoseId.ErrorSkirtHead,
                    TheatreDancePoseId.ErrorMarch,
                    TheatreDancePoseId.ErrorDizzySpin,
                    TheatreDancePoseId.ErrorTripLaugh,
                    TheatreDancePoseId.ErrorShoeFly,
                    TheatreDancePoseId.ErrorConfused
                };
            }

            return new[]
            {
                TheatreDancePoseId.Ready,
                TheatreDancePoseId.Bounce,
                TheatreDancePoseId.Side,
                TheatreDancePoseId.Up,
                TheatreDancePoseId.Open,
                TheatreDancePoseId.Down,
                TheatreDancePoseId.Jump,
                TheatreDancePoseId.Spin,
                TheatreDancePoseId.Bow
            };
        }

        private TheatreDancePoseId PickNextErrorPose()
        {
            if (!lastErrorPose.HasValue)
            {
                int first = Math.Abs(randomInt(ErrorPoses.Length)) % ErrorPoses.Length;
                return ErrorPoses[first];
            }

            int lastIndex = Array.IndexOf(ErrorPoses, lastErrorPose.Value);
            int choice = Math.Abs(randomInt(ErrorPoses.Length - 1)) % (ErrorPoses.Length - 1);
            if (lastIndex >= 0 && choice >= lastIndex)
            {
                choice++;
            }

            return ErrorPoses[choice];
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
