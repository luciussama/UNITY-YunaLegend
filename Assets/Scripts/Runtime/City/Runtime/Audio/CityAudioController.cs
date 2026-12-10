using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Audio controller for Phase 08 (City_Gameplay).
    /// Plays the official stage soundtrack (CityAudio/city-night-theme), layers a subtle nocturnal crowd murmur bed,
    /// and applies a smooth AudioLowPassFilter muffle whenever Yuna activates her "Fome de ouvido".
    /// </summary>
    public sealed class CityAudioController
    {
        private readonly AudioSource _musicSource;
        private readonly AudioLowPassFilter _musicLowPass;
        private readonly AudioSource _crowdSource;
        private readonly AudioLowPassFilter _crowdLowPass;
        private readonly AudioSource _sfxSource;
        private readonly AudioSource _footstepSource;
        private readonly AudioLowPassFilter _footstepLowPass;
        private readonly AudioClip _earmuffOnClip;
        private readonly AudioClip _earmuffOffClip;
        private readonly AudioClip _sanctuaryChimeClip;
        private readonly AudioClip _stepCobbleClip;
        private readonly AudioClip _stepBrickClip;
        private readonly AudioClip _stepPlazaClip;

        private bool _wasEarmuffActive;
        private bool _playedEndingChime;

        public CityAudioController(Transform parent)
        {
            var root = new GameObject("CityAudio").transform;
            root.SetParent(parent, false);

            // 1. Official stage soundtrack
            var musicGo = new GameObject("MusicSource");
            musicGo.transform.SetParent(root, false);
            _musicSource = musicGo.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.52f;
            _musicLowPass = musicGo.AddComponent<AudioLowPassFilter>();
            _musicLowPass.cutoffFrequency = 22000f;

            AudioClip theme = Resources.Load<AudioClip>("CityAudio/city-night-theme");
            if (theme != null)
            {
                _musicSource.clip = theme;
                _musicSource.Play();
            }

            // 2. Nocturnal crowd murmur bed (procedural pink-ish city noise)
            var crowdGo = new GameObject("CrowdNoiseSource");
            crowdGo.transform.SetParent(root, false);
            _crowdSource = crowdGo.AddComponent<AudioSource>();
            _crowdSource.loop = true;
            _crowdSource.playOnAwake = false;
            _crowdSource.spatialBlend = 0f;
            _crowdSource.volume = 0.14f;
            _crowdSource.clip = CreateCrowdMurmurClip();
            _crowdSource.Play();
            _crowdLowPass = crowdGo.AddComponent<AudioLowPassFilter>();
            _crowdLowPass.cutoffFrequency = 2200f;

            // 3. One-shot SFX (earmuff activation, recharge release, sanctuary arrival)
            var sfxGo = new GameObject("SfxSource");
            sfxGo.transform.SetParent(root, false);
            _sfxSource = sfxGo.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.45f;

            _earmuffOnClip = CreateChordClip(new[] { 392f, 523.25f, 659.25f }, 0.48f, softAttack: true);
            _earmuffOffClip = CreateChordClip(new[] { 440f, 349.23f }, 0.28f, softAttack: false);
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
            float muffle = Mathf.Clamp01(run.AudioMuffleFactor);

            // Smooth underwater-silence low-pass sweep when "Fome de ouvido" is active
            _musicLowPass.cutoffFrequency = Mathf.Lerp(22000f, 680f, muffle);
            _musicSource.volume = Mathf.Lerp(0.52f, 0.34f, muffle);

            // Crowd noise rises near loud pedestrians and drops nearly silent under earmuffs or at the plaza
            float targetCrowdVol = run.Phase == CityPhase.Ending || run.Phase == CityPhase.Complete
                ? 0.02f
                : Mathf.Lerp(0.08f + run.AmbientNoiseIntensity * 0.28f, 0.02f, muffle);
            _crowdSource.volume = targetCrowdVol;
            _crowdLowPass.cutoffFrequency = Mathf.Lerp(2600f, 320f, muffle);
            _footstepLowPass.cutoffFrequency = Mathf.Lerp(18000f, 1400f, muffle);
            _footstepSource.volume = Mathf.Lerp(0.42f, 0.24f, muffle);

            if (run.IsEarmuffActive && !_wasEarmuffActive)
            {
                _sfxSource.PlayOneShot(_earmuffOnClip, 0.65f);
            }
            else if (!run.IsEarmuffActive && _wasEarmuffActive && run.Phase == CityPhase.Exploring)
            {
                _sfxSource.PlayOneShot(_earmuffOffClip, 0.40f);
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

        private static AudioClip CreateCrowdMurmurClip()
        {
            const int sampleRate = 22050;
            const int samples = sampleRate * 3;
            float[] data = new float[samples];
            float b0 = 0f, b1 = 0f, b2 = 0f;
            var rng = new System.Random(20261208);

            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Simple warm low-pass pink noise approximation for distant city crowd murmur
                b0 = 0.992f * b0 + white * 0.045f;
                b1 = 0.960f * b1 + white * 0.055f;
                b2 = 0.850f * b2 + white * 0.035f;
                float t = i / (float)sampleRate;
                float swell = 0.85f + 0.15f * Mathf.Sin(t * Mathf.PI * 2f / 3f);
                data[i] = Mathf.Clamp((b0 + b1 + b2) * 0.55f * swell, -0.8f, 0.8f);
            }

            var clip = AudioClip.Create("CityCrowdMurmur", samples, 1, sampleRate, false);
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
