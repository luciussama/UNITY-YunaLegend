using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Audio controller for Phase 08 (City_Gameplay).
    /// Translates the autistic "Fome de ouvido" sensory metaphor into a WebGL-safe two-world soundscape:
    /// - Unmuffled world: soundtrack + dense city crowd/chatter + subtle rising overload tension.
    /// - Earmuff sanctuary: software-baked PCM low-pass soundtrack crossfade (works on WebGL where
    ///   AudioLowPassFilter is ignored), tactile cushion-seal thump, and warm calm inner hum.
    /// </summary>
    public sealed class CityAudioController
    {
        private readonly AudioSource _musicSource;
        private readonly AudioSource _musicMuffledSource;
        private readonly AudioLowPassFilter _musicLowPass;
        private readonly AudioSource _crowdSource;
        private readonly AudioLowPassFilter _crowdLowPass;
        private readonly AudioSource _stressSource;
        private readonly AudioSource _sanctuaryHumSource;
        private readonly AudioSource _sfxSource;
        private readonly AudioSource _footstepSource;
        private readonly AudioLowPassFilter _footstepLowPass;
        private readonly AudioClip _earmuffOnClip;
        private readonly AudioClip _earmuffOffClip;
        private readonly AudioClip _sanctuaryChimeClip;
        private readonly AudioClip _stepCobbleClip;
        private readonly AudioClip _stepBrickClip;
        private readonly AudioClip _stepPlazaClip;
        private readonly bool _hasMuffledMusicClip;

        private bool _wasEarmuffActive;
        private bool _playedEndingChime;

        public CityAudioController(Transform parent)
        {
            var root = new GameObject("CityAudio").transform;
            root.SetParent(parent, false);

            // 1. Official stage soundtrack + WebGL-safe software low-pass twin
            var musicGo = new GameObject("MusicSource");
            musicGo.transform.SetParent(root, false);
            _musicSource = musicGo.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.52f;
            _musicLowPass = musicGo.AddComponent<AudioLowPassFilter>();
            _musicLowPass.cutoffFrequency = 22000f;

            var muffledGo = new GameObject("MusicMuffledSource");
            muffledGo.transform.SetParent(root, false);
            _musicMuffledSource = muffledGo.AddComponent<AudioSource>();
            _musicMuffledSource.loop = true;
            _musicMuffledSource.playOnAwake = false;
            _musicMuffledSource.spatialBlend = 0f;
            _musicMuffledSource.volume = 0f;

            AudioClip theme = Resources.Load<AudioClip>("CityAudio/city-night-theme");
            if (theme != null)
            {
                _musicSource.clip = theme;
                _musicSource.Play();

                AudioClip muffledTheme = TryCreateMuffledCopy(theme);
                if (muffledTheme != null)
                {
                    _hasMuffledMusicClip = true;
                    _musicMuffledSource.clip = muffledTheme;
                    _musicMuffledSource.Play();
                }
            }

            // 2. Nocturnal crowd murmur bed (layered urban chatter & bustling street noise)
            var crowdGo = new GameObject("CrowdNoiseSource");
            crowdGo.transform.SetParent(root, false);
            _crowdSource = crowdGo.AddComponent<AudioSource>();
            _crowdSource.loop = true;
            _crowdSource.playOnAwake = false;
            _crowdSource.spatialBlend = 0f;
            _crowdSource.volume = 0.16f;
            _crowdSource.clip = CreateCrowdMurmurClip();
            _crowdSource.Play();
            _crowdLowPass = crowdGo.AddComponent<AudioLowPassFilter>();
            _crowdLowPass.cutoffFrequency = 2600f;

            // 2b. Subtle sensory overload layer (rising pulse + gentle high tension, silenced immediately by earmuffs)
            var stressGo = new GameObject("SensoryStressSource");
            stressGo.transform.SetParent(root, false);
            _stressSource = stressGo.AddComponent<AudioSource>();
            _stressSource.loop = true;
            _stressSource.playOnAwake = false;
            _stressSource.spatialBlend = 0f;
            _stressSource.volume = 0f;
            _stressSource.clip = CreateSensoryStressClip();
            _stressSource.Play();

            // 2c. Warm calm inner sanctuary hum while wearing the "Fome de ouvido"
            var humGo = new GameObject("SanctuaryHumSource");
            humGo.transform.SetParent(root, false);
            _sanctuaryHumSource = humGo.AddComponent<AudioSource>();
            _sanctuaryHumSource.loop = true;
            _sanctuaryHumSource.playOnAwake = false;
            _sanctuaryHumSource.spatialBlend = 0f;
            _sanctuaryHumSource.volume = 0f;
            _sanctuaryHumSource.clip = CreateSanctuaryHumClip();
            _sanctuaryHumSource.Play();

            // 3. One-shot SFX (tactile earmuff seal, cushion release, theater sanctuary arrival)
            var sfxGo = new GameObject("SfxSource");
            sfxGo.transform.SetParent(root, false);
            _sfxSource = sfxGo.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.55f;

            _earmuffOnClip = CreateEarmuffSealClip();
            _earmuffOffClip = CreateEarmuffReleaseClip();
            _sanctuaryChimeClip = CreateChordClip(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.95f, softAttack: true);

            // 4. Dedicated surface-aware footstep source (Mary Jane shoes on cobble / brick / ornamental stone)
            var stepGo = new GameObject("FootstepSource");
            stepGo.transform.SetParent(root, false);
            _footstepSource = stepGo.AddComponent<AudioSource>();
            _footstepSource.playOnAwake = false;
            _footstepSource.spatialBlend = 0f;
            _footstepSource.volume = 0.42f;
            _footstepLowPass = stepGo.AddComponent<AudioLowPassFilter>();
            _footstepLowPass.cutoffFrequency = 18000f;

            _stepCobbleClip = CreateFootstepClip("StepCobble", baseFreq: 210f, brightness: 0.42f, duration: 0.085f, seed: 101);
            _stepBrickClip = CreateFootstepClip("StepBrick", baseFreq: 310f, brightness: 0.58f, duration: 0.072f, seed: 202);
            _stepPlazaClip = CreateFootstepClip("StepPlaza", baseFreq: 420f, brightness: 0.68f, duration: 0.095f, seed: 303);
        }

        public void PlayFootstep(CityGroundSurface surface, bool isLeftFoot)
        {
            AudioClip clip;
            float baseVol;
            switch (surface)
            {
                case CityGroundSurface.BrickSidewalk:
                    clip = _stepBrickClip;
                    baseVol = 0.52f;
                    break;
                case CityGroundSurface.OrnamentalPlaza:
                    clip = _stepPlazaClip;
                    baseVol = 0.48f;
                    break;
                case CityGroundSurface.CobblestoneStreet:
                default:
                    clip = _stepCobbleClip;
                    baseVol = 0.58f;
                    break;
            }

            _footstepSource.pitch = (isLeftFoot ? 0.96f : 1.04f) + Random.Range(-0.03f, 0.03f);
            _footstepSource.PlayOneShot(clip, baseVol);
        }

        public void Sync(CityRun run)
        {
            CitySensoryFrame sensory = CitySensoryEvaluator.Evaluate(run);
            float muffle = sensory.MuffleBlend;

            // Crossfade between clean soundtrack and software-baked muffled twin (works identically in WebGL).
            _musicLowPass.cutoffFrequency = Mathf.Lerp(22000f, 620f, muffle);
            if (_hasMuffledMusicClip)
            {
                _musicSource.volume = Mathf.Lerp(0.52f, 0.03f, muffle);
                _musicMuffledSource.volume = Mathf.Lerp(0f, 0.44f, muffle);
                if (_musicSource.isPlaying && _musicMuffledSource.isPlaying)
                {
                    int drift = Mathf.Abs(_musicSource.timeSamples - _musicMuffledSource.timeSamples);
                    if (drift > 2048)
                    {
                        _musicMuffledSource.timeSamples = _musicSource.timeSamples;
                    }
                }
            }
            else
            {
                _musicSource.volume = Mathf.Lerp(0.52f, 0.14f, muffle);
            }

            // Crowd noise rises near loud pedestrians and drops nearly silent under earmuffs or at the theater sanctuary.
            float targetCrowdVol = sensory.SanctuaryCalm > 0.5f
                ? 0.01f
                : Mathf.Lerp(0.11f + run.AmbientNoiseIntensity * 0.36f, 0.012f, muffle);
            _crowdSource.volume = targetCrowdVol;
            _crowdLowPass.cutoffFrequency = Mathf.Lerp(2800f, 280f, muffle);

            // Sensory overload tension bed (dissolves immediately under earmuffs or at the theater).
            _stressSource.volume = sensory.OverloadStress * 0.22f;

            // Warm calm inner sanctuary hum audible inside the "Fome de ouvido".
            _sanctuaryHumSource.volume = sensory.ReliefGlow * 0.24f;

            _footstepLowPass.cutoffFrequency = Mathf.Lerp(18000f, 1200f, muffle);
            _footstepSource.volume = Mathf.Lerp(0.42f, 0.18f, muffle);

            if (run.IsEarmuffActive && !_wasEarmuffActive)
            {
                _sfxSource.PlayOneShot(_earmuffOnClip, 0.85f);
            }
            else if (!run.IsEarmuffActive && _wasEarmuffActive && run.Phase == CityPhase.Exploring)
            {
                _sfxSource.PlayOneShot(_earmuffOffClip, 0.48f);
            }

            _wasEarmuffActive = run.IsEarmuffActive;

            if ((run.Phase == CityPhase.Ending || run.Phase == CityPhase.Complete) && !_playedEndingChime)
            {
                _playedEndingChime = true;
                _sfxSource.PlayOneShot(_sanctuaryChimeClip, 0.72f);
            }
            else if (run.Phase == CityPhase.Opening)
            {
                _playedEndingChime = false;
            }
        }

        private static AudioClip TryCreateMuffledCopy(AudioClip source)
        {
            if (source == null || source.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                return null;
            }

            try
            {
                int channels = source.channels;
                int sampleCount = source.samples;
                int freq = source.frequency;
                if (channels <= 0 || sampleCount <= 0 || freq <= 0)
                {
                    return null;
                }

                float[] data = new float[sampleCount * channels];
                if (!source.GetData(data, 0))
                {
                    return null;
                }

                // 2-pole cascaded RC low-pass (~520 Hz) gives genuine earmuff acoustic attenuation in WebGL.
                float rc = 1f / (2f * Mathf.PI * 520f);
                float dt = 1f / freq;
                float alpha = dt / (rc + dt);

                for (int ch = 0; ch < channels; ch++)
                {
                    float s1 = 0f;
                    float s2 = 0f;
                    for (int i = ch; i < data.Length; i += channels)
                    {
                        s1 += alpha * (data[i] - s1);
                        s2 += alpha * (s1 - s2);
                        data[i] = Mathf.Clamp(s2 * 1.18f, -0.95f, 0.95f);
                    }
                }

                var muffled = AudioClip.Create(source.name + "_Muffled", sampleCount, channels, freq, false);
                muffled.SetData(data, 0);
                return muffled;
            }
            catch
            {
                return null;
            }
        }

        private static AudioClip CreateCrowdMurmurClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate * 4;
            float[] data = new float[samples];
            float b0 = 0f, b1 = 0f, b2 = 0f;
            var rng = new System.Random(20261208);

            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Layered pink city bed + overlapping syllabic chatter swells + subtle mid-band presence
                b0 = 0.992f * b0 + white * 0.045f;
                b1 = 0.945f * b1 + white * 0.065f;
                b2 = 0.780f * b2 + white * 0.045f;
                float t = i / (float)sampleRate;
                float chatterA = 0.65f + 0.35f * Mathf.Sin(t * 9.4f + Mathf.Sin(t * 2.1f) * 2.2f);
                float chatterB = 0.60f + 0.40f * Mathf.Sin(t * 13.7f + 1.4f);
                float swell = 0.84f + 0.16f * Mathf.Sin(t * Mathf.PI * 2f / 4f);
                float voiceLayer = (b1 * chatterA + b2 * chatterB) * 0.55f;
                data[i] = Mathf.Clamp((b0 * 0.45f + voiceLayer) * 0.72f * swell, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create("CityCrowdMurmur", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSensoryStressClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate * 2;
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                // Gentle rapid heartbeat thump (~1.8 Hz) + very soft high-frequency sensory tension shimmer
                float beatPhase = (t * 1.8f) % 1f;
                float beat1 = Mathf.Exp(-beatPhase * 18f) * Mathf.Sin(2f * Mathf.PI * 68f * t);
                float beat2Phase = (beatPhase - 0.22f);
                float beat2 = beat2Phase > 0f ? Mathf.Exp(-beat2Phase * 22f) * Mathf.Sin(2f * Mathf.PI * 62f * t) * 0.65f : 0f;
                float shimmer = Mathf.Sin(2f * Mathf.PI * 2950f * t) * 0.075f * (0.7f + 0.3f * Mathf.Sin(t * 6.283f));
                data[i] = Mathf.Clamp((beat1 + beat2) * 0.48f + shimmer, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create("CitySensoryStress", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSanctuaryHumClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate * 4;
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                // Warm cocoon-like inner hum modulated by a slow 4-second calming breath
                float breath = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * t / 4f);
                float tone = Mathf.Sin(2f * Mathf.PI * 130.81f * t) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * 196.00f * t) * 0.28f
                           + Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.16f;
                data[i] = Mathf.Clamp(tone * breath * 0.42f, -0.6f, 0.6f);
            }

            var clip = AudioClip.Create("CitySanctuaryHum", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateEarmuffSealClip()
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * 0.52f);
            float[] data = new float[samples];
            var rng = new System.Random(7701);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                // Soft low cushion-seal thump (115 Hz -> 58 Hz) + gentle warm relief chord + whispered exhale
                float pitch = Mathf.Lerp(115f, 58f, Mathf.Clamp01(norm * 3.5f));
                float thump = Mathf.Sin(2f * Mathf.PI * pitch * t) * Mathf.Exp(-norm * 9.5f) * 0.58f;
                float chordEnv = Mathf.Clamp01(norm * 7f) * Mathf.Pow(1f - norm, 1.5f);
                float chord = (Mathf.Sin(2f * Mathf.PI * 261.63f * t)
                             + Mathf.Sin(2f * Mathf.PI * 329.63f * t)
                             + Mathf.Sin(2f * Mathf.PI * 392.00f * t)) * 0.14f * chordEnv;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.90f + n * 0.10f;
                float exhale = lp * Mathf.Clamp01(norm * 5f) * Mathf.Pow(1f - norm, 2.2f) * 0.35f;
                data[i] = Mathf.Clamp(thump + chord + exhale, -0.9f, 0.9f);
            }

            var clip = AudioClip.Create("CityEarmuffSeal", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateEarmuffReleaseClip()
        {
            const int sampleRate = 22050;
            int samples = Mathf.RoundToInt(sampleRate * 0.30f);
            float[] data = new float[samples];
            var rng = new System.Random(7702);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                // Gentle air-unseal whoosh as outside city sound returns
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.78f + n * 0.22f;
                float whoosh = lp * Mathf.Sin(norm * Mathf.PI) * 0.36f;
                float cue = (Mathf.Sin(2f * Mathf.PI * 392f * t) + Mathf.Sin(2f * Mathf.PI * 329.63f * t))
                          * 0.12f * Mathf.Pow(1f - norm, 2.0f);
                data[i] = Mathf.Clamp(whoosh + cue, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create("CityEarmuffRelease", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(float[] frequencies, float durationSeconds, bool softAttack)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSeconds));
            float[] data = new float[samples];
            float invCount = 1f / Mathf.Max(1, frequencies.Length);

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                float attack = softAttack ? Mathf.Clamp01(norm * 10f) : Mathf.Clamp01(norm * 40f);
                float decay = Mathf.Pow(1f - norm, 1.8f);
                float sum = 0f;
                for (int f = 0; f < frequencies.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * frequencies[f] * t);
                }

                data[i] = sum * invCount * attack * decay * 0.45f;
            }

            var clip = AudioClip.Create("CitySfxChord", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFootstepClip(string name, float baseFreq, float brightness, float duration, int seed)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(seed);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float norm = i / (float)samples;
                float env = Mathf.Pow(1f - norm, 3.2f) * Mathf.Clamp01(norm * 55f);

                // Crisp shoe-heel thud + subtle stone grit transient
                float thud = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.92f) * t) * 0.25f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * (1f - brightness) + noise * brightness;
                float grit = lp * Mathf.Pow(1f - norm, 5.0f) * 0.65f;

                data[i] = Mathf.Clamp((thud + grit) * env * 0.85f, -0.95f, 0.95f);
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
