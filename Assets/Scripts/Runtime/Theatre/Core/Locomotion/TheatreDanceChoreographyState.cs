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
        private readonly TheatreDanceMixamoManifest mixamoManifest;
        private readonly TheatreDanceClumsyCatalog clumsyCatalog;
        private int[] reactionBag;
        private int reactionBagIndex;
        private int previousPoolReaction = -1;
        private int activeClumsy = -1;
        private int previousReaction = -1;
        private TheatreDanceClipId reaction;
        private double errorStartTime = -1.0;
        private double errorEndTime = -1.0;
        private int errorSequence;

        public TheatreDanceAnimationSource AnimationSource { get; set; }
        public TheatreDanceMixamoManifest MixamoManifest => mixamoManifest;
        public double ErrorEndTime => errorEndTime;
        public bool HasActiveError(double musicTime) => errorEndTime > errorStartTime && musicTime >= errorStartTime && musicTime < errorEndTime;

        public TheatreDanceChoreographyState(
            TheatreDanceChart danceChart,
            int? randomSeed = null,
            TheatreDanceMixamoManifest manifest = null,
            TheatreDanceAnimationSource? sourceOverride = null,
            TheatreDanceClumsyCatalog clumsy = null)
        {
            chart = danceChart ?? throw new ArgumentNullException(nameof(danceChart));
            random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();
            mixamoManifest = manifest;
            clumsyCatalog = clumsy;
            AnimationSource = sourceOverride ?? (manifest != null ? manifest.ResolveDefaultSource() : TheatreDanceAnimationSource.Procedural);
        }

        public void OnJudged(int noteIndex, TheatreDanceJudgement judgement, double musicTime, BeatClock clock)
        {
            if (judgement != TheatreDanceJudgement.WrongDirection && judgement != TheatreDanceJudgement.Omission)
            {
                return;
            }

            if (clumsyCatalog != null && clumsyCatalog.HasClips && clock != null)
            {
                QueueCatalogReaction(musicTime, clock);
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
                if (activeClumsy >= 0)
                {
                    TheatreDanceClumsyEntry entry = clumsyCatalog.clips[activeClumsy];
                    return new TheatreDanceAnimSample(TheatreDanceClipId.Improviso,
                        ErrorTriggerBase + errorSequence, true, true, false,
                        (musicTime - errorStartTime) / duration, duration,
                        entry.clipLengthSeconds, entry.stateName);
                }
                return new TheatreDanceAnimSample(reaction, ErrorTriggerBase + errorSequence,
                    true, true, false, (musicTime - errorStartTime) / duration, duration, 0.5f);
            }

            int currentBeat = run.Clock.BeatIndexAt(musicTime);
            foreach (int scriptedBeat in chart.scriptedBeats)
            {
                if (dancer == TheatreDanceDancerId.Yuna && currentBeat >= scriptedBeat && currentBeat < scriptedBeat + 2)
                {
                    double startTime = run.Clock.TimeOfBeat(scriptedBeat);
                    double duration = run.Clock.TimeOfBeat(scriptedBeat + 2) - startTime;
                    return new TheatreDanceAnimSample(TheatreDanceClipId.Improviso, ScriptedImprovTriggerBase + scriptedBeat,
                        false, true, false, (musicTime - startTime) / duration, duration, 1.0f);
                }
            }

            int beat = Math.Max(0, run.Clock.BeatIndexAt(musicTime));
            int phraseStart = beat / TheatreDancePhraseCatalog.BeatsPerPhrase * TheatreDancePhraseCatalog.BeatsPerPhrase;
            double start = run.Clock.TimeOfBeat(phraseStart);
            double span = run.Clock.TimeOfBeat(phraseStart + TheatreDancePhraseCatalog.BeatsPerPhrase) - start;
            double progress = Math.Max(0.0, (musicTime - start) / span);

            if (AnimationSource == TheatreDanceAnimationSource.Mixamo && mixamoManifest != null && mixamoManifest.HasClips)
            {
                TheatreDanceMixamoClipEntry entry = mixamoManifest.ResolveClip(beat, dancer, out int subPhraseStart);
                if (entry != null && !string.IsNullOrWhiteSpace(entry.stateName))
                {
                    double subStart = run.Clock.TimeOfBeat(subPhraseStart);
                    float clipLen = entry.clipLengthSeconds > 0.05f ? entry.clipLengthSeconds : 4.0f;
                    double cycleDuration = clipLen / Math.Max(0.9f, Math.Min(1.1f, entry.playbackRate));
                    return new TheatreDanceAnimSample(
                        TheatreDancePhraseCatalog.PhraseClipAt(beat, dancer),
                        subPhraseStart + 1,
                        false,
                        false,
                        false,
                        Math.Max(0.0, musicTime - subStart) / cycleDuration + entry.phaseOffset,
                        cycleDuration,
                        clipLen,
                        entry.stateName);
                }
            }

            return new TheatreDanceAnimSample(
                TheatreDancePhraseCatalog.PhraseClipAt(beat, dancer),
                phraseStart + 1,
                false,
                false,
                false,
                progress,
                span,
                4.0f);
        }

        private void QueueCatalogReaction(double musicTime, BeatClock clock)
        {
            // Scoring continues in R5. A new miss cannot truncate an already queued gag.
            if (errorEndTime > musicTime)
            {
                return;
            }
            // Read measured song beats instead of changing the approved gameplay clock.
            int beat = clock.BeatIndexAt(musicTime);
            double thisBeat = clock.TimeOfBeat(beat);
            double start = Math.Abs(musicTime - thisBeat) <= 1e-6
                ? thisBeat : clock.TimeOfBeat(beat + 1);
            double bowTime = chart.beatTimes != null && chart.beatTimes.Length > 400
                ? chart.beatTimes[400] : double.MaxValue;
            if (start >= bowTime)
            {
                return;
            }
            int selected = NextCatalogReaction();
            int clumsyIndex = selected >= 9 ? selected - 9 : -1;
            int startBeat = clock.BeatIndexAt(start);
            double end = clumsyIndex < 0
                ? clock.TimeOfBeat(startBeat + 1)
                : start + clumsyCatalog.clips[clumsyIndex].clipLengthSeconds;
            if (end > bowTime)
            {
                // Never start a fall that the final bow would cut off on the floor.
                // R5 judgement/scoring is independent and has already been recorded.
                return;
            }
            activeClumsy = clumsyIndex;
            reaction = activeClumsy < 0
                ? (TheatreDanceClipId)((int)TheatreDanceClipId.ErrorSpin + selected)
                : TheatreDanceClipId.Improviso;
            errorSequence++;
            errorStartTime = start;
            errorEndTime = end;
        }

        private int NextCatalogReaction()
        {
            if (reactionBag == null || reactionBagIndex >= reactionBag.Length)
            {
                reactionBag = new int[12];
                for (int i = 0; i < reactionBag.Length; i++)
                {
                    reactionBag[i] = i;
                }
                for (int i = reactionBag.Length - 1; i > 0; i--)
                {
                    int other = random.Next(i + 1);
                    int value = reactionBag[i];
                    reactionBag[i] = reactionBag[other];
                    reactionBag[other] = value;
                }
                if (reactionBag[0] == previousPoolReaction)
                {
                    int value = reactionBag[0];
                    reactionBag[0] = reactionBag[1];
                    reactionBag[1] = value;
                }
                reactionBagIndex = 0;
            }
            previousPoolReaction = reactionBag[reactionBagIndex++];
            return previousPoolReaction;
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
                case TheatreDanceClipId.ArmWave: return "arm-wave";
                case TheatreDanceClipId.FaceFrame: return "face-frame";
                case TheatreDanceClipId.CameraPoint: return "camera-point";
                case TheatreDanceClipId.StopHand: return "stop-hand";
                case TheatreDanceClipId.HairWhip: return "hair-whip";
                case TheatreDanceClipId.BodyRoll: return "body-roll";
                case TheatreDanceClipId.ShoulderShimmy: return "shoulder-shimmy";
                case TheatreDanceClipId.HipCircle: return "hip-circle";
                case TheatreDanceClipId.StepTouchLeft: return "step-touch-left";
                case TheatreDanceClipId.Grapevine: return "grapevine";
                case TheatreDanceClipId.ChasseSlide: return "chasse-slide";
                case TheatreDanceClipId.KickBallChange: return "kick-ball-change";
                case TheatreDanceClipId.StageMarch: return "stage-march";
                case TheatreDanceClipId.SunshineReach: return "sunshine-reach";
                case TheatreDanceClipId.PivotTurn: return "pivot-turn";
                case TheatreDanceClipId.SpinPose: return "spin-pose";
                case TheatreDanceClipId.KneeDrop: return "knee-drop";
                case TheatreDanceClipId.PlieReleve: return "plie-releve";
                case TheatreDanceClipId.StarFreeze: return "star-freeze";
                case TheatreDanceClipId.SwimmerArms: return "swimmer-arms";
                case TheatreDanceClipId.PhraseTimberIntro: return "phrase-timber-intro";
                case TheatreDanceClipId.PhraseTimberLassoTravel: return "phrase-timber-lasso-travel";
                case TheatreDanceClipId.PhraseTimberChopChorus: return "phrase-timber-chop-chorus";
                case TheatreDanceClipId.PhraseVerseGrapevineWave: return "phrase-verse-grapevine-wave";
                case TheatreDanceClipId.PhraseVerseHeelSwagger: return "phrase-verse-heel-swagger";
                case TheatreDanceClipId.PhraseVerseChasseFrame: return "phrase-verse-chasse-frame";
                case TheatreDanceClipId.PhrasePrechorusPivotBuild: return "phrase-prechorus-pivot-build";
                case TheatreDanceClipId.PhrasePrechorusRippleMarch: return "phrase-prechorus-ripple-march";
                case TheatreDanceClipId.PhraseChorusPartyBounce: return "phrase-chorus-party-bounce";
                case TheatreDanceClipId.PhraseChorusLassoReturn: return "phrase-chorus-lasso-return";
                case TheatreDanceClipId.PhraseVerse2SmoothCircles: return "phrase-verse2-smooth-circles";
                case TheatreDanceClipId.PhraseBridgeLevelDrop: return "phrase-bridge-level-drop";
                case TheatreDanceClipId.PhraseBridgeKickSpin: return "phrase-bridge-kick-spin";
                case TheatreDanceClipId.PhraseFinaleShowstopper: return "phrase-finale-showstopper";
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
