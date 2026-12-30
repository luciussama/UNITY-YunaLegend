using System;
using System.Collections.Generic;

namespace YunaLegend.Theatre.Core
{
    public enum TheatreDanceSection
    {
        IntroGroove = 0,
        VerseOne = 1,
        PreChorusOne = 2,
        ChorusOne = 3,
        VerseTwo = 4,
        Bridge = 5,
        FinalChorus = 6
    }

    public enum TheatreDanceFormationMode
    {
        Unison = 0,
        CanonRipple = 1,
        TrioVariation = 2
    }

    /// <summary>
    /// Fifty distinct eight-count phrases (four two-beat motifs per phrase) drawing from
    /// 28 named human dance motifs across seven musical sections. Prevents short-window
    /// repeats and alternates between stage unison, canon ripples, and per-dancer variations.
    /// </summary>
    public static class TheatreDancePhraseCatalog
    {
        public const int BeatsPerPhrase = 8;
        public const int PhraseCount = 50;
        public const int RepeatCooldownSlots = 6; // At least 12 beats before any motif repeats

        public static readonly TheatreDanceClipId[] DanceVocabulary =
        {
            // 0..7 Original 8 motifs
            TheatreDanceClipId.HipSway,         // 0
            TheatreDanceClipId.HipRoll,         // 1
            TheatreDanceClipId.BeatJump,        // 2
            TheatreDanceClipId.FingerSnap,      // 3
            TheatreDanceClipId.Clap,            // 4
            TheatreDanceClipId.SideTurn,        // 5
            TheatreDanceClipId.BackTurn,        // 6
            TheatreDanceClipId.FloorTouch,      // 7
            // 8..27 R4 Expanded 20 motifs
            TheatreDanceClipId.ArmWave,         // 8
            TheatreDanceClipId.FaceFrame,       // 9
            TheatreDanceClipId.CameraPoint,     // 10
            TheatreDanceClipId.StopHand,        // 11
            TheatreDanceClipId.HairWhip,        // 12
            TheatreDanceClipId.BodyRoll,        // 13
            TheatreDanceClipId.ShoulderShimmy,  // 14
            TheatreDanceClipId.HipCircle,       // 15
            TheatreDanceClipId.StepTouchLeft,   // 16
            TheatreDanceClipId.Grapevine,       // 17
            TheatreDanceClipId.ChasseSlide,     // 18
            TheatreDanceClipId.KickBallChange,  // 19
            TheatreDanceClipId.StageMarch,      // 20
            TheatreDanceClipId.SunshineReach,   // 21
            TheatreDanceClipId.PivotTurn,       // 22
            TheatreDanceClipId.SpinPose,        // 23
            TheatreDanceClipId.KneeDrop,        // 24
            TheatreDanceClipId.PlieReleve,      // 25
            TheatreDanceClipId.StarFreeze,      // 26
            TheatreDanceClipId.SwimmerArms,     // 27
        };

        // Curated motif indices per musical section (into DanceVocabulary 0..27)
        private static readonly int[][] SectionPools =
        {
            // IntroGroove (phrases 0..5): warm inviting groove, arms, step-touch & snaps
            new[] { 0, 1, 3, 4, 8, 9, 13, 14, 15, 16, 21 },
            // VerseOne (phrases 6..13): pop-jazz footwork, attitude points, frames & waves
            new[] { 0, 3, 5, 8, 9, 10, 11, 14, 16, 17, 18, 19, 20, 27 },
            // PreChorusOne (phrases 14..19): building turns, body rolls, hair whips & level lifts
            new[] { 1, 4, 5, 6, 10, 12, 13, 15, 18, 21, 22, 23, 25 },
            // ChorusOne (phrases 20..27): big stage unison — jumps, claps, turns, sunshine, star freeze
            new[] { 2, 4, 6, 7, 10, 12, 17, 19, 20, 21, 23, 25, 26, 27 },
            // VerseTwo (phrases 28..33): stylish breather — arm waves, frames, hip circles, grapevines
            new[] { 0, 1, 3, 8, 9, 11, 13, 14, 15, 16, 17, 18, 22 },
            // Bridge (phrases 34..39): dramatic levels, floor work, knee drops, pivots & ripples
            new[] { 5, 6, 7, 8, 12, 13, 22, 23, 24, 25, 26 },
            // FinalChorus (phrases 40..49): full-repertoire showstopper climax
            new[] { 2, 4, 6, 7, 10, 11, 12, 19, 20, 21, 23, 24, 25, 26, 27, 0, 1, 3, 5, 8, 9, 13, 14, 15, 16, 17, 18, 22 },
        };

        // Per-dancer complementary repertoire for TrioVariation sections (verses):
        // Azul favors graceful waves, frames, turns, and gliding footwork;
        // Amarela favors buoyant shimmies, swimmer arms, kicks, and energetic poses.
        private static readonly TheatreDanceClipId[] AzulRepertoire =
        {
            TheatreDanceClipId.ArmWave,
            TheatreDanceClipId.FaceFrame,
            TheatreDanceClipId.BodyRoll,
            TheatreDanceClipId.ChasseSlide,
            TheatreDanceClipId.PivotTurn,
            TheatreDanceClipId.HipCircle,
            TheatreDanceClipId.PlieReleve,
            TheatreDanceClipId.StepTouchLeft,
        };

        private static readonly TheatreDanceClipId[] AmarelaRepertoire =
        {
            TheatreDanceClipId.ShoulderShimmy,
            TheatreDanceClipId.SwimmerArms,
            TheatreDanceClipId.KickBallChange,
            TheatreDanceClipId.SunshineReach,
            TheatreDanceClipId.CameraPoint,
            TheatreDanceClipId.Grapevine,
            TheatreDanceClipId.StageMarch,
            TheatreDanceClipId.SpinPose,
        };

        public static readonly TheatreDanceClipId[] FullBodyPhrases =
        {
            TheatreDanceClipId.PhraseTimberIntro,           // 0
            TheatreDanceClipId.PhraseTimberLassoTravel,     // 1 (Signature Chorus A)
            TheatreDanceClipId.PhraseTimberChopChorus,      // 2 (Signature Chorus B)
            TheatreDanceClipId.PhraseVerseGrapevineWave,    // 3
            TheatreDanceClipId.PhraseVerseHeelSwagger,      // 4
            TheatreDanceClipId.PhraseVerseChasseFrame,      // 5
            TheatreDanceClipId.PhrasePrechorusPivotBuild,   // 6
            TheatreDanceClipId.PhrasePrechorusRippleMarch,  // 7
            TheatreDanceClipId.PhraseChorusPartyBounce,     // 8
            TheatreDanceClipId.PhraseChorusLassoReturn,     // 9
            TheatreDanceClipId.PhraseVerse2SmoothCircles,   // 10
            TheatreDanceClipId.PhraseBridgeLevelDrop,       // 11
            TheatreDanceClipId.PhraseBridgeKickSpin,        // 12
            TheatreDanceClipId.PhraseFinaleShowstopper,     // 13
        };

        // 50-phrase full-body score (8 beats each):
        // Repeats recognizable Timber signature chorus pair (1 -> 2 -> 9 -> 8) in ChorusOne & FinalChorus.
        private static readonly int[] FullBodyPhraseScore =
        {
            // IntroGroove (0..5)
            0, 3, 5, 4, 6, 7,
            // VerseOne (6..13)
            3, 4, 5, 10, 3, 5, 4, 6,
            // PreChorusOne (14..19)
            6, 7, 12, 6, 7, 13,
            // ChorusOne (20..27): Signature Timber Chorus repeated cleanly!
            1, 2, 9, 8, 1, 2, 9, 13,
            // VerseTwo (28..33)
            10, 4, 3, 5, 10, 6,
            // Bridge (34..39): Level drops & expressive turns
            11, 12, 7, 11, 12, 6,
            // FinalChorus (40..49): Signature Timber Chorus + Showstopper Finale
            1, 2, 9, 8, 1, 2, 9, 8, 11, 13
        };

        public static TheatreDanceClipId PhraseClipAt(int beat, TheatreDanceDancerId dancer)
        {
            int clampedBeat = Math.Max(0, Math.Min(399, beat));
            int phrase = clampedBeat / BeatsPerPhrase;
            int leadIdx = FullBodyPhraseScore[phrase];

            if (dancer == TheatreDanceDancerId.Yuna)
            {
                return FullBodyPhrases[leadIdx];
            }

            TheatreDanceFormationMode mode = FormationAt(clampedBeat);
            if (mode == TheatreDanceFormationMode.Unison)
            {
                return FullBodyPhrases[leadIdx];
            }

            if (mode == TheatreDanceFormationMode.CanonRipple)
            {
                // Canon: Azul previews next phrase, Yuna leads current, Amarela echoes previous
                int offset = dancer == TheatreDanceDancerId.Azul ? 1 : -1;
                int altPhrase = Math.Max(0, Math.Min(PhraseCount - 1, phrase + offset));
                return FullBodyPhrases[FullBodyPhraseScore[altPhrase]];
            }

            // TrioVariation in verses: complementary full-body phrases for friends
            int[] azulVerse = { 5, 10, 3, 6 };
            int[] amarelaVerse = { 4, 3, 5, 12 };
            int[] pool = dancer == TheatreDanceDancerId.Azul ? azulVerse : amarelaVerse;
            int pick = pool[phrase % pool.Length];
            if (pick == leadIdx)
            {
                pick = pool[(phrase + 1) % pool.Length];
            }
            return FullBodyPhrases[pick];
        }

        private static readonly TheatreDanceClipId[] Score = BuildScore();

        public static TheatreDanceClipId StepAt(int beat)
        {
            int index = Math.Max(0, Math.Min(399, beat)) / 2;
            return Score[index];
        }

        public static TheatreDanceClipId StepAt(int beat, TheatreDanceDancerId dancer)
        {
            int clampedBeat = Math.Max(0, Math.Min(399, beat));
            int slot = clampedBeat / 2;
            TheatreDanceClipId lead = Score[slot];

            if (dancer == TheatreDanceDancerId.Yuna)
            {
                return lead;
            }

            TheatreDanceFormationMode mode = FormationAt(clampedBeat);
            if (mode == TheatreDanceFormationMode.Unison)
            {
                return lead;
            }

            if (mode == TheatreDanceFormationMode.CanonRipple)
            {
                // Stage ripple across the trio: Azul leads by +1 slot, Yuna holds center, Amarela echoes -1 slot
                if (dancer == TheatreDanceDancerId.Azul && slot + 1 < Score.Length)
                {
                    return Score[slot + 1];
                }
                if (dancer == TheatreDanceDancerId.Amarela && slot > 0)
                {
                    return Score[slot - 1];
                }
                return lead;
            }

            // TrioVariation: backing friends perform complementary moves from their own repertoire
            // while keeping the final slot of each 8-count phrase in crisp unison!
            if ((slot & 3) == 3)
            {
                return lead;
            }

            TheatreDanceClipId[] pool = dancer == TheatreDanceDancerId.Azul ? AzulRepertoire : AmarelaRepertoire;
            TheatreDanceClipId pick = pool[(slot + (int)dancer * 3) % pool.Length];
            if (pick == lead)
            {
                pick = pool[(slot + (int)dancer * 3 + 1) % pool.Length];
            }
            return pick;
        }

        public static TheatreDanceFormationMode FormationAt(int beat)
        {
            TheatreDanceSection section = SectionAt(beat);
            switch (section)
            {
                case TheatreDanceSection.PreChorusOne:
                case TheatreDanceSection.Bridge:
                    return TheatreDanceFormationMode.CanonRipple;
                case TheatreDanceSection.VerseOne:
                case TheatreDanceSection.VerseTwo:
                    return TheatreDanceFormationMode.TrioVariation;
                default:
                    return TheatreDanceFormationMode.Unison;
            }
        }

        public static TheatreDanceSection SectionAt(int beat)
        {
            int phrase = Math.Max(0, Math.Min(399, beat)) / BeatsPerPhrase;
            if (phrase < 6)
            {
                return TheatreDanceSection.IntroGroove;
            }
            if (phrase < 14)
            {
                return TheatreDanceSection.VerseOne;
            }
            if (phrase < 20)
            {
                return TheatreDanceSection.PreChorusOne;
            }
            if (phrase < 28)
            {
                return TheatreDanceSection.ChorusOne;
            }
            if (phrase < 34)
            {
                return TheatreDanceSection.VerseTwo;
            }
            if (phrase < 40)
            {
                return TheatreDanceSection.Bridge;
            }
            return TheatreDanceSection.FinalChorus;
        }

        public static float SectionEnergy(TheatreDanceSection section)
        {
            switch (section)
            {
                case TheatreDanceSection.IntroGroove: return 0.78f;
                case TheatreDanceSection.VerseOne: return 0.88f;
                case TheatreDanceSection.PreChorusOne: return 0.96f;
                case TheatreDanceSection.ChorusOne: return 1.12f;
                case TheatreDanceSection.VerseTwo: return 0.85f;
                case TheatreDanceSection.Bridge: return 1.02f;
                case TheatreDanceSection.FinalChorus: return 1.18f;
                default: return 1.0f;
            }
        }

        private static TheatreDanceClipId[] BuildScore()
        {
            int totalSlots = PhraseCount * 4;
            var score = new TheatreDanceClipId[totalSlots];
            var indices = new int[totalSlots];
            for (int i = 0; i < totalSlots; i++)
            {
                indices[i] = -1;
            }

            var random = new Random(1208);
            var phrases = new HashSet<long>();
            var usedMotifs = new HashSet<int>();

            for (int phrase = 0; phrase < PhraseCount; phrase++)
            {
                TheatreDanceSection section = SectionAt(phrase * BeatsPerPhrase);
                int[] pool = SectionPools[(int)section];
                int[] steps = new int[4];
                long signature = 0;
                int attempts = 0;

                do
                {
                    attempts++;
                    signature = 0;
                    bool valid = true;
                    int baseSlot = phrase * 4;

                    for (int slot = 0; slot < 4; slot++)
                    {
                        int globalSlot = baseSlot + slot;
                        int prevStep = slot == 0 ? (baseSlot > 0 ? indices[baseSlot - 1] : -1) : steps[slot - 1];
                        int chosen = -1;

                        // In FinalChorus, prioritize any vocabulary motif not yet featured so all 28 shine
                        if (phrase >= 42 && attempts < 20)
                        {
                            for (int m = 0; m < DanceVocabulary.Length; m++)
                            {
                                if (!usedMotifs.Contains(m)
                                    && IsAllowed(m, globalSlot, steps, slot, indices, prevStep, RepeatCooldownSlots))
                                {
                                    chosen = m;
                                    break;
                                }
                            }
                        }

                        if (chosen < 0)
                        {
                            int cooldown = attempts < 50 ? RepeatCooldownSlots : (attempts < 80 ? 3 : 1);
                            for (int pick = 0; pick < 64; pick++)
                            {
                                int candidate = attempts < 60
                                    ? pool[random.Next(pool.Length)]
                                    : random.Next(DanceVocabulary.Length);
                                if (!IsAllowed(candidate, globalSlot, steps, slot, indices, prevStep, cooldown))
                                {
                                    continue;
                                }
                                if (attempts < 45 && IsAbruptTransition(prevStep, candidate))
                                {
                                    continue;
                                }
                                chosen = candidate;
                                break;
                            }
                        }

                        if (chosen < 0)
                        {
                            valid = false;
                            break;
                        }

                        steps[slot] = chosen;
                        signature = signature * 31L + (chosen + 1);
                    }

                    if (!valid)
                    {
                        signature = 0;
                    }
                }
                while (signature == 0 || !phrases.Add(signature));

                for (int slot = 0; slot < 4; slot++)
                {
                    int idx = steps[slot];
                    indices[phrase * 4 + slot] = idx;
                    score[phrase * 4 + slot] = DanceVocabulary[idx];
                    usedMotifs.Add(idx);
                }
            }

            return score;
        }

        private static bool IsAllowed(int candidate, int globalSlot, int[] phraseSteps, int slotInPhrase, int[] history, int prevStep, int cooldown)
        {
            if (candidate == prevStep)
            {
                return false;
            }
            if (Array.IndexOf(phraseSteps, candidate, 0, slotInPhrase) >= 0)
            {
                return false;
            }
            int lookbackStart = Math.Max(0, globalSlot - cooldown);
            for (int i = lookbackStart; i < globalSlot; i++)
            {
                int past = i < globalSlot - slotInPhrase ? history[i] : phraseSteps[i - (globalSlot - slotInPhrase)];
                if (past == candidate)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsAbruptTransition(int fromStep, int toStep)
        {
            if (fromStep < 0)
            {
                return false;
            }
            // Avoid physically jarring back-to-back low floor <-> jump transitions
            bool fromLow = fromStep == 7 || fromStep == 24;   // FloorTouch or KneeDrop
            bool toLow = toStep == 7 || toStep == 24;
            bool fromJump = fromStep == 2;                     // BeatJump
            bool toJump = toStep == 2;
            return (fromLow && toJump) || (fromJump && toLow);
        }
    }
}
