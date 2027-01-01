using System;

namespace YunaLegend.Theatre.Core
{
    [Serializable]
    public sealed class TheatreDanceMixamoClipEntry
    {
        public string stateName;
        public string sourceFile;
        public string mixamoName;
        public string section;
        public int beatCount = 8;
        public float clipLengthSeconds = 4.0f;
        public float trimStartSeconds;
        public float trimEndSeconds;
        public float playbackRate = 1f;
        public int loopBeatCount;
        public float phaseOffset;
        public float rootHeightOffset;
        public float[] groundOffsetsYuna = Array.Empty<float>();
        public float[] groundOffsetsAzul = Array.Empty<float>();
        public float[] groundOffsetsAmarela = Array.Empty<float>();
        public float[] flightHeights = Array.Empty<float>();
        public bool useRootMotion;
        public bool mirror;
        public string dancerRole = "All"; // "All", "Lead", "Left", "Right"

        public float GroundOffset(TheatreDanceDancerId dancer, double normalizedTime)
        {
            float[] curve = dancer == TheatreDanceDancerId.Azul ? groundOffsetsAzul
                : dancer == TheatreDanceDancerId.Amarela ? groundOffsetsAmarela : groundOffsetsYuna;
            return SampleCurve(curve, normalizedTime, rootHeightOffset);
        }

        public static float SampleCurve(float[] curve, double normalizedTime, float fallback = 0f)
        {
            if (curve == null || curve.Length < 2)
            {
                return fallback;
            }
            double phase = Math.Max(0.0, normalizedTime);
            phase -= Math.Floor(phase);
            double index = phase * (curve.Length - 1);
            int left = Math.Min(curve.Length - 2, (int)index);
            return curve[left] + (curve[left + 1] - curve[left]) * (float)(index - left);
        }
    }

    /// <summary>
    /// Pure data manifest mapping curated Mixamo Humanoid clips to the seven musical sections
    /// and trio roles (unison on choruses, variation/offset on verses).
    /// </summary>
    [Serializable]
    public sealed class TheatreDanceMixamoManifest
    {
        public const string ResourcePath = "TheatreDance/mixamo-manifest";

        public int version = 1;
        public string defaultSource = "Mixamo";
        public string inboxPath = "/Users/sergio/Downloads/MixamoDanca/";
        public string status = "awaiting_user_clips";
        public TheatreDanceMixamoClipEntry[] clips = Array.Empty<TheatreDanceMixamoClipEntry>();

        public bool HasClips => clips != null && clips.Length > 0;

        public TheatreDanceAnimationSource ResolveDefaultSource()
        {
            if (HasClips && string.Equals(defaultSource, "Mixamo", StringComparison.OrdinalIgnoreCase))
            {
                return TheatreDanceAnimationSource.Mixamo;
            }
            return TheatreDanceAnimationSource.Procedural;
        }

        /// <summary>
        /// Resolves the Mixamo clip entry for a given beat and dancer, enforcing unison on
        /// choruses/intro and allowing per-dancer variation on verses/bridge when multiple clips exist.
        /// Short clips (loopBeatCount &lt; 8) alternate 4+4 with the section's other candidate within
        /// an eight-beat phrase instead of repeating the same short motif twice.
        /// </summary>
        public TheatreDanceMixamoClipEntry ResolveClip(int beat, TheatreDanceDancerId dancer)
        {
            return ResolveClip(beat, dancer, out _);
        }

        public TheatreDanceMixamoClipEntry ResolveClip(int beat, TheatreDanceDancerId dancer, out int subPhraseStartBeat)
        {
            int clampedBeat = Math.Max(0, Math.Min(399, beat));
            int phrase = clampedBeat / TheatreDancePhraseCatalog.BeatsPerPhrase;
            int phraseStart = phrase * TheatreDancePhraseCatalog.BeatsPerPhrase;
            subPhraseStartBeat = phraseStart;

            if (!HasClips)
            {
                return null;
            }

            TheatreDanceSection section = TheatreDancePhraseCatalog.SectionAt(clampedBeat);
            TheatreDanceFormationMode formation = TheatreDancePhraseCatalog.FormationAt(clampedBeat);
            string sectionName = section.ToString();

            // Gather candidates matching this section (or Chorus fallback for FinalChorus)
            var candidates = new System.Collections.Generic.List<TheatreDanceMixamoClipEntry>();
            for (int i = 0; i < clips.Length; i++)
            {
                TheatreDanceMixamoClipEntry entry = clips[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.stateName))
                {
                    continue;
                }
                if (string.Equals(entry.section, sectionName, StringComparison.OrdinalIgnoreCase))
                {
                    candidates.Add(entry);
                }
            }

            if (candidates.Count == 0 && section == TheatreDanceSection.FinalChorus)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null && string.Equals(clips[i].section, "ChorusOne", StringComparison.OrdinalIgnoreCase))
                    {
                        candidates.Add(clips[i]);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null && !string.IsNullOrWhiteSpace(clips[i].stateName))
                    {
                        candidates.Add(clips[i]);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            int primaryIndex;
            // Unison on choruses & intro: all three dancers execute the exact same signature clip
            if (formation == TheatreDanceFormationMode.Unison || dancer == TheatreDanceDancerId.Yuna || candidates.Count == 1)
            {
                primaryIndex = phrase % candidates.Count;
            }
            else
            {
                // Canon / Variation on verses & bridge when multiple clips are available
                int offset = dancer == TheatreDanceDancerId.Azul ? 1 : 2;
                primaryIndex = (phrase + offset) % candidates.Count;
            }

            TheatreDanceMixamoClipEntry primary = candidates[primaryIndex];
            int halfPhrase = TheatreDancePhraseCatalog.BeatsPerPhrase / 2;
            bool isShortClip = primary.loopBeatCount > 0 && primary.loopBeatCount < TheatreDancePhraseCatalog.BeatsPerPhrase;
            if (isShortClip && candidates.Count >= 2 && (clampedBeat - phraseStart) >= halfPhrase)
            {
                subPhraseStartBeat = phraseStart + halfPhrase;
                return candidates[(primaryIndex + 1) % candidates.Count];
            }

            return primary;
        }
    }
}
