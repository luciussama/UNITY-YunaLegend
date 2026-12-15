using UnityEngine;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Controlador de audio da Fase 5 (Jardim dos Sonhos):
    /// - Abertura silenciosa (Beats 1 a 6): apenas ambiencia sutil de vento frio noturno.
    /// - Beat 7 da abertura em diante: entra suavemente "Misty Blues" em loop, acompanhando
    ///   escalada e voo planado na folha, com fade-out suave durante GlideLanding (3,6s).
    /// - Efeitos sonoros: pulo (jump-girl), agarre/pouso, zumbido de asas de besouros e abelhas
    ///   por proximidade, vento/rajada durante o voo planado, checkpoint e queda.
    /// </summary>
    public sealed class DreamWorldAudioController : MonoBehaviour
    {
        private const float MusicTargetVolume = 0.44f;
        private const float MusicFadeInRate = 0.24f;
        private const float MusicFadeOutRate = 0.28f;
        private const float EffectsVolumeMultiplier = 0.90f;

        [SerializeField] private AudioClip mistyBluesMusic;
        [SerializeField] private AudioClip bugAttackMusic;
        [SerializeField] private AudioClip picnicBluesMusic;
        [SerializeField] private AudioClip jumpGirlClip;
        [SerializeField] private AudioClip beetleWingsClip;
        [SerializeField] private AudioClip beeWingsClip;
        [SerializeField] private AudioClip glideWindClip;
        [SerializeField] private AudioClip landSoftClip;
        [SerializeField] private AudioClip checkpointClip;
        [SerializeField] private AudioClip fallClip;

        private AudioSource musicSource;
        private AudioSource ambienceSource;
        private AudioSource insectLoopSource;
        private AudioSource sfxSource;

        private AudioClip proceduralColdWindClip;
        private AudioClip proceduralWindGustLoopClip;
        private AudioClip proceduralWindBurstClip;
        private AudioClip proceduralGrassGrabClip;
        private AudioClip proceduralWebGrabClip;
        private AudioClip proceduralCockroachStompClip;
        private AudioClip proceduralCockroachStrikeClip;
        private AudioClip proceduralYunaWakeScreamClip;

        private DreamWorldPhase lastPhase = DreamWorldPhase.Opening;
        private int lastClimberIndex = -1;
        private int lastFalls;
        private int lastCheckpointIndex = -1;
        private int lastCockroachFootstepCount;
        private int lastCockroachStrikeCount;
        private int lastWakeScreamCount;
        private bool musicStarted;
        private bool hasInitializedState;

        public bool IsMuted { get; private set; }

        public void Configure(
            AudioClip music,
            AudioClip jumpSfx,
            AudioClip beetleWings,
            AudioClip beeWings,
            AudioClip glideWind,
            AudioClip landSfx,
            AudioClip checkpointSfx,
            AudioClip fallSfx)
        {
            mistyBluesMusic = music;
            jumpGirlClip = jumpSfx;
            beetleWingsClip = beetleWings;
            beeWingsClip = beeWings;
            glideWindClip = glideWind;
            landSoftClip = landSfx;
            checkpointClip = checkpointSfx;
            fallClip = fallSfx;
        }

        private void Awake()
        {
            musicSource = CreateSource(loop: true, volume: 0f);
            ambienceSource = CreateSource(loop: true, volume: 0f);
            insectLoopSource = CreateSource(loop: true, volume: 0f);
            sfxSource = CreateSource(loop: false, volume: 0.70f * EffectsVolumeMultiplier);

            LoadMissingClips();
            BuildProceduralClips();
        }

        public void ResetForStage(DreamWorldSimulation sim)
        {
            hasInitializedState = false;
            musicStarted = false;
            lastClimberIndex = -1;
            lastCheckpointIndex = sim != null ? sim.CheckpointIndex : -1;
            lastFalls = sim != null ? sim.Falls : 0;
            lastPhase = sim != null ? sim.Phase : DreamWorldPhase.Opening;
            lastCockroachFootstepCount = sim != null ? sim.CockroachFootstepCount : 0;
            lastCockroachStrikeCount = sim != null ? sim.CockroachStrikeCount : 0;
            lastWakeScreamCount = sim != null ? sim.WakeScreamCount : 0;

            if (musicSource != null)
            {
                musicSource.Stop();
                musicSource.volume = 0f;
            }

            if (insectLoopSource != null)
            {
                insectLoopSource.Stop();
                insectLoopSource.volume = 0f;
            }

            if (ambienceSource != null && proceduralColdWindClip != null)
            {
                ambienceSource.clip = proceduralColdWindClip;
                ambienceSource.volume = 0.08f * EffectsVolumeMultiplier;
                if (!ambienceSource.isPlaying)
                {
                    ambienceSource.Play();
                }
            }
        }

        public void UpdateAudio(DreamWorldSimulation sim, float dt)
        {
            if (sim == null || IsMuted)
            {
                return;
            }

            if (!hasInitializedState)
            {
                hasInitializedState = true;
                lastPhase = sim.Phase;
                lastClimberIndex = sim.ClimberIndex;
                lastFalls = sim.Falls;
                lastCheckpointIndex = sim.CheckpointIndex;
                lastCockroachFootstepCount = sim.CockroachFootstepCount;
                lastCockroachStrikeCount = sim.CockroachStrikeCount;
            }

            UpdateMusic(sim, dt);
            UpdateAmbienceAndWind(sim, dt);
            UpdateInsectProximityLoop(sim, dt);
            UpdateStateTransitionSfx(sim);
        }

        public void PlayCheckpoint()
        {
            if (IsMuted || sfxSource == null || checkpointClip == null)
            {
                return;
            }

            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(checkpointClip, 0.55f);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (musicSource != null) musicSource.mute = muted;
            if (ambienceSource != null) ambienceSource.mute = muted;
            if (insectLoopSource != null) insectLoopSource.mute = muted;
            if (sfxSource != null) sfxSource.mute = muted;
        }

        private void UpdateMusic(DreamWorldSimulation sim, float dt)
        {
            if (musicSource == null)
            {
                return;
            }

            // 1. Silencio abrupto quando o vento para (GlideLanding) e durante o dialogo escuro (NightmareIntro)
            bool forceSilence = sim.Phase == DreamWorldPhase.GlideLanding
                || sim.Phase == DreamWorldPhase.NightmareIntro;

            if (forceSilence)
            {
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0f, 1.85f * dt);
                if (musicSource.volume <= 0.001f && musicSource.isPlaying)
                {
                    musicSource.Stop();
                }

                return;
            }

            // 2. Despertar no piquenique (NightmareWake e Finished): entra "Blues Shuffle Loop.mp3" do projeto legado!
            bool usePicnicTrack = sim.Phase == DreamWorldPhase.NightmareWake
                || sim.Phase == DreamWorldPhase.Finished;

            // 3. A partir da revelacao gradual da barata (NightmareReveal) e durante toda a fuga/captura final, entra "Bug attack"
            bool useNightmareTrack = !usePicnicTrack && (sim.Phase == DreamWorldPhase.NightmareReveal
                || sim.Phase == DreamWorldPhase.CockroachAttack
                || sim.Phase == DreamWorldPhase.NightmareFinalCapture
                || sim.IsInCockroachZone
                || (sim.Phase == DreamWorldPhase.GameOver && sim.X >= DreamWorldConfig.MudEscapeStartX - 200f));

            AudioClip desiredClip = usePicnicTrack
                ? (picnicBluesMusic ?? mistyBluesMusic)
                : (useNightmareTrack ? bugAttackMusic : mistyBluesMusic);
            if (desiredClip == null)
            {
                return;
            }

            bool shouldStart = usePicnicTrack || useNightmareTrack || sim.Phase != DreamWorldPhase.Opening || sim.Opening.MusicStarted;
            if (!shouldStart)
            {
                return;
            }

            if (musicSource.clip != desiredClip)
            {
                musicSource.Stop();
                musicSource.clip = desiredClip;
                musicSource.volume = 0f;
                musicSource.Play();
                musicStarted = true;
            }
            else if (!musicSource.isPlaying)
            {
                musicSource.Play();
                musicStarted = true;
            }

            float targetVol = sim.Phase == DreamWorldPhase.GameOver
                ? MusicTargetVolume * 0.25f
                : (useNightmareTrack ? 0.48f : MusicTargetVolume);
            float fadeRate = useNightmareTrack ? 0.42f : MusicFadeInRate;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, targetVol, fadeRate * dt);
        }

        private void UpdateAmbienceAndWind(DreamWorldSimulation sim, float dt)
        {
            if (ambienceSource == null)
            {
                return;
            }

            bool gliding = sim.Phase == DreamWorldPhase.GlideGust || sim.Phase == DreamWorldPhase.Gliding;
            AudioClip desiredClip = (gliding && proceduralWindGustLoopClip != null) ? proceduralWindGustLoopClip : proceduralColdWindClip;
            if (desiredClip == null)
            {
                return;
            }

            if (ambienceSource.clip != desiredClip)
            {
                ambienceSource.clip = desiredClip;
                ambienceSource.Play();
            }
            else if (!ambienceSource.isPlaying)
            {
                ambienceSource.Play();
            }

            float targetVol = sim.Phase == DreamWorldPhase.Opening
                ? 0.09f
                : (gliding ? 0.34f : (sim.Phase == DreamWorldPhase.GlideLanding || sim.Phase == DreamWorldPhase.NightmareIntro ? 0.025f : 0.045f));
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume,
                targetVol * EffectsVolumeMultiplier, 0.35f * EffectsVolumeMultiplier * dt);
        }

        private void UpdateInsectProximityLoop(DreamWorldSimulation sim, float dt)
        {
            if (insectLoopSource == null)
            {
                return;
            }

            float nearestBeetle = float.MaxValue;
            for (int i = 0; i < sim.Layout.Beetles.Count; i++)
            {
                DreamWorldPoint p = sim.BeetlePosition(i);
                float d = Mathf.Abs(p.X - sim.X);
                if (d < nearestBeetle)
                {
                    nearestBeetle = d;
                }
            }

            float nearestBee = float.MaxValue;
            for (int i = 0; i < sim.Layout.Bees.Count; i++)
            {
                float d = Mathf.Abs(sim.Layout.Bees[i].X - sim.X);
                if (d < nearestBee)
                {
                    nearestBee = d;
                }
            }

            AudioClip desiredClip = null;
            float targetVol = 0f;
            const float hearRange = 720f;

            if (nearestBeetle < nearestBee && nearestBeetle < hearRange && beetleWingsClip != null)
            {
                desiredClip = beetleWingsClip;
                float t = 1f - Mathf.Clamp01(nearestBeetle / hearRange);
                targetVol = 0.08f + (t * t * 0.24f);
            }
            else if (nearestBee < hearRange && beeWingsClip != null)
            {
                desiredClip = beeWingsClip;
                float t = 1f - Mathf.Clamp01(nearestBee / hearRange);
                targetVol = 0.07f + (t * t * 0.20f);
            }

            if (desiredClip != null)
            {
                if (insectLoopSource.clip != desiredClip)
                {
                    insectLoopSource.clip = desiredClip;
                    insectLoopSource.Play();
                }
                else if (!insectLoopSource.isPlaying)
                {
                    insectLoopSource.Play();
                }
            }

            insectLoopSource.volume = Mathf.MoveTowards(insectLoopSource.volume,
                targetVol * EffectsVolumeMultiplier, 0.65f * EffectsVolumeMultiplier * dt);
            if (insectLoopSource.volume <= 0.002f && targetVol <= 0f && insectLoopSource.isPlaying)
            {
                insectLoopSource.Stop();
            }
        }

        private void UpdateStateTransitionSfx(DreamWorldSimulation sim)
        {
            if (sfxSource == null)
            {
                return;
            }

            if (sim.Phase != lastPhase)
            {
                if (sim.Phase == DreamWorldPhase.Airborne && sim.VelocityY < -120f)
                {
                    PlaySfx(jumpGirlClip, 0.52f, Random.Range(0.96f, 1.05f));
                }
                else if (sim.Phase == DreamWorldPhase.Climbing)
                {
                    bool isWeb = sim.CurrentClimber != null && sim.CurrentClimber.Kind == DreamWorldClimberKind.Web;
                    PlaySfx(isWeb ? proceduralWebGrabClip : proceduralGrassGrabClip, 0.45f, Random.Range(0.94f, 1.08f));
                }
                else if (sim.Phase == DreamWorldPhase.Grounded && lastPhase == DreamWorldPhase.Airborne)
                {
                    PlaySfx(landSoftClip ?? proceduralGrassGrabClip, 0.36f, Random.Range(0.95f, 1.05f));
                }
                else if (sim.Phase == DreamWorldPhase.GlideGust)
                {
                    PlaySfx(proceduralWindBurstClip ?? proceduralWindGustLoopClip, 0.72f, 1.0f);
                }

                lastPhase = sim.Phase;
            }
            else if (sim.Phase == DreamWorldPhase.Climbing && sim.ClimberIndex != lastClimberIndex)
            {
                bool isWeb = sim.CurrentClimber != null && sim.CurrentClimber.Kind == DreamWorldClimberKind.Web;
                PlaySfx(isWeb ? proceduralWebGrabClip : proceduralGrassGrabClip, 0.42f, Random.Range(0.94f, 1.08f));
            }

            if (sim.CockroachFootstepCount != lastCockroachFootstepCount)
            {
                lastCockroachFootstepCount = sim.CockroachFootstepCount;
                if (sim.IsInCockroachZone
                    || sim.Phase == DreamWorldPhase.CockroachAttack
                    || sim.Phase == DreamWorldPhase.NightmareReveal
                    || sim.Phase == DreamWorldPhase.NightmareFinalCapture)
                {
                    float advance = sim.Phase == DreamWorldPhase.CockroachAttack
                        ? sim.CockroachAttackAdvance
                        : (sim.Phase == DreamWorldPhase.NightmareFinalCapture ? sim.NightmareFinalCaptureProgress : 0f);
                    float stompVol = (sim.Phase == DreamWorldPhase.CockroachAttack || sim.Phase == DreamWorldPhase.NightmareFinalCapture)
                        ? Mathf.Lerp(0.68f, 0.94f, advance)
                        : 0.42f;
                    float stompPitch = (sim.Phase == DreamWorldPhase.CockroachAttack || sim.Phase == DreamWorldPhase.NightmareFinalCapture)
                        ? Mathf.Lerp(0.98f, 0.88f, advance)
                        : Random.Range(0.94f, 1.04f);
                    PlaySfx(proceduralCockroachStompClip, stompVol, stompPitch);
                }
            }

            if (sim.CockroachStrikeCount != lastCockroachStrikeCount)
            {
                lastCockroachStrikeCount = sim.CockroachStrikeCount;
                PlaySfx(proceduralCockroachStrikeClip, 1.0f, 1.0f);
            }

            if (sim.WakeScreamCount != lastWakeScreamCount)
            {
                lastWakeScreamCount = sim.WakeScreamCount;
                PlaySfx(proceduralYunaWakeScreamClip, 0.95f, 1.0f);
            }

            if (sim.Falls > lastFalls)
            {
                lastFalls = sim.Falls;
            }

            if (sim.CheckpointIndex > lastCheckpointIndex)
            {
                PlayCheckpoint();
                lastCheckpointIndex = sim.CheckpointIndex;
            }

            lastClimberIndex = sim.ClimberIndex;
        }

        private void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null || IsMuted)
            {
                return;
            }

            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        private void LoadMissingClips()
        {
            if (mistyBluesMusic == null) mistyBluesMusic = Resources.Load<AudioClip>("Misty Blues");
            if (bugAttackMusic == null) bugAttackMusic = Resources.Load<AudioClip>("Bug attack");
            if (picnicBluesMusic == null) picnicBluesMusic = Resources.Load<AudioClip>("Blues Shuffle Loop");
            if (jumpGirlClip == null) jumpGirlClip = Resources.Load<AudioClip>("jump-girl");
            if (beetleWingsClip == null) beetleWingsClip = Resources.Load<AudioClip>("wings-beetle");
            if (beeWingsClip == null) beeWingsClip = Resources.Load<AudioClip>("wings-bee-v2");
            // Nao usar wings-dive (asa de inseto) como vento: o vento aereo usa sintese dedicada de rajada.
            glideWindClip = null;
        }

        private void BuildProceduralClips()
        {
            proceduralColdWindClip = CreateColdWindClip();
            proceduralWindGustLoopClip = CreateWindGustLoopClip();
            proceduralWindBurstClip = CreateWindBurstClip();
            proceduralGrassGrabClip = CreateGrassRustleClip();
            proceduralWebGrabClip = CreateSilkTwangClip();
            proceduralCockroachStompClip = CreateCockroachStompClip();
            proceduralCockroachStrikeClip = CreateCockroachStrikeClip();
            proceduralYunaWakeScreamClip = CreateYunaWakeScreamClip();
        }

        /// <summary>
        /// Vento aereo continuo em loop usando Paul Kellet Pink Noise + filtro bandpass ressonante
        /// modulado por LFO lento (som natural de vento cortando o ar, zero zumbido de asa de inseto).
        /// </summary>
        private static AudioClip CreateWindGustLoopClip()
        {
            const int sampleRate = 22050;
            const float duration = 3.2f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(7123);

            float b0 = 0f, b1 = 0f, b2 = 0f, b3 = 0f, b4 = 0f, b5 = 0f, b6 = 0f;
            float low = 0f, band = 0f;
            float low2 = 0f, band2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float loopPhase = (t / duration) * 2f * Mathf.PI;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Paul Kellet pink noise approximation (-3 dB/oct)
                b0 = 0.99886f * b0 + white * 0.0555179f;
                b1 = 0.99332f * b1 + white * 0.0750759f;
                b2 = 0.96900f * b2 + white * 0.1538520f;
                b3 = 0.86650f * b3 + white * 0.3104856f;
                b4 = 0.55000f * b4 + white * 0.5329522f;
                b5 = -0.7616f * b5 - white * 0.0168980f;
                float pink = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362f) * 0.11f;
                b6 = white * 0.115926f;

                // Sweeping resonant SVF bandpass 1 (body wind 280..540 Hz)
                float fc1 = 380f + 135f * Mathf.Sin(loopPhase) + 55f * Mathf.Sin(loopPhase * 2f + 0.9f);
                float f1 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * fc1 / sampleRate), 0.01f, 0.85f);
                const float q1 = 0.24f;
                float high1 = pink - low - q1 * band;
                band += f1 * high1;
                low += f1 * band;

                // Sweeping resonant SVF bandpass 2 (soft airy whistle 780..1240 Hz)
                float fc2 = 960f + 240f * Mathf.Sin(loopPhase + 1.4f);
                float f2 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * fc2 / sampleRate), 0.01f, 0.85f);
                const float q2 = 0.18f;
                float high2 = pink - low2 - q2 * band2;
                band2 += f2 * high2;
                low2 += f2 * band2;

                float gustEnv = 0.72f + 0.28f * Mathf.Sin(loopPhase - 0.5f);
                float sample = (band * 0.72f + band2 * 0.22f + low * 0.20f) * gustEnv;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.45f) * 0.65f, -1f, 1f);
            }

            // Crossfade loop seam cleanly
            int seam = Mathf.Min(1024, samples / 8);
            for (int i = 0; i < seam; i++)
            {
                float a = i / (float)seam;
                data[i] = Mathf.Lerp(data[samples - seam + i], data[i], a);
            }

            AudioClip clip = AudioClip.Create("DreamWorld_WindGustLoop", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Rajada de vento instantanea (whoosh) ao levantar voo na folha: varredura rapida de bandpass 220 -> 960 -> 300 Hz.
        /// </summary>
        private static AudioClip CreateWindBurstClip()
        {
            const int sampleRate = 22050;
            const float duration = 1.15f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(8841);

            float b0 = 0f, b1 = 0f, b2 = 0f, b3 = 0f, b4 = 0f, b5 = 0f, b6 = 0f;
            float low = 0f, band = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float u = t / duration;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                b0 = 0.99886f * b0 + white * 0.0555179f;
                b1 = 0.99332f * b1 + white * 0.0750759f;
                b2 = 0.96900f * b2 + white * 0.1538520f;
                b3 = 0.86650f * b3 + white * 0.3104856f;
                b4 = 0.55000f * b4 + white * 0.5329522f;
                b5 = -0.7616f * b5 - white * 0.0168980f;
                float pink = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362f) * 0.12f;
                b6 = white * 0.115926f;

                float peak = Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
                float fc = 220f + 740f * peak;
                float f = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * fc / sampleRate), 0.01f, 0.85f);
                const float q = 0.22f;
                float high = pink - low - q * band;
                band += f * high;
                low += f * band;

                float env = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.85f);
                float sample = (band * 0.85f + low * 0.25f) * env;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.8f) * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DreamWorld_WindBurst", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Grito sintetizado com paridade exata a DreamAudio.scream() do projeto legado:
        /// sawtooth 670 -> 920 Hz (0.10s) -> decaimento exponencial ate 430 Hz (0.70s),
        /// filtrado por 2 formantes vocais bandpass (1050 Hz e 2450 Hz, Q = 2.4).
        /// </summary>
        private static AudioClip CreateYunaWakeScreamClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.76f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            float phase = 0f;
            // SVF bandpass states for formants 1050 Hz and 2450 Hz
            float low1 = 0f, band1 = 0f;
            float low2 = 0f, band2 = 0f;
            float f1 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * 1050f / sampleRate), 0.01f, 0.9f);
            float f2 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * 2450f / sampleRate), 0.01f, 0.9f);
            const float damp = 1f / 2.4f;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float freq;
                if (t < 0.10f)
                {
                    freq = Mathf.Lerp(670f, 920f, t / 0.10f);
                }
                else
                {
                    float u = Mathf.Clamp01((t - 0.10f) / 0.60f);
                    freq = 920f * Mathf.Pow(430f / 920f, u);
                }

                phase = Mathf.Repeat(phase + freq / sampleRate, 1f);
                float saw = (phase * 2f) - 1f;

                float h1 = saw - low1 - damp * band1;
                band1 += f1 * h1;
                low1 += f1 * band1;

                float h2 = saw - low2 - damp * band2;
                band2 += f2 * h2;
                low2 += f2 * band2;

                float env;
                if (t < 0.035f)
                {
                    env = t / 0.035f;
                }
                else if (t < 0.30f)
                {
                    env = Mathf.Lerp(1.0f, 0.65f, (t - 0.035f) / 0.265f);
                }
                else
                {
                    float u = Mathf.Clamp01((t - 0.30f) / 0.44f);
                    env = 0.65f * Mathf.Exp(-5.5f * u);
                }

                data[i] = Mathf.Clamp((band1 + band2 * 0.72f) * env * 0.78f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DreamWorld_YunaWakeScream", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioSource CreateSource(bool loop, float volume)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = loop;
            src.volume = volume;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        private static AudioClip CreateColdWindClip()
        {
            const int sampleRate = 22050;
            int length = sampleRate * 4;
            float[] data = new float[length];
            float lp = 0f;
            var rng = new System.Random(104729);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.035f;
                float swell = 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 0.5f);
                float hum = Mathf.Sin(t * 2f * Mathf.PI * 112f) * 0.04f;
                data[i] = Mathf.Clamp((lp * 0.55f + hum) * swell, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DW_ColdWind", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGrassRustleClip()
        {
            const int sampleRate = 22050;
            int length = (int)(sampleRate * 0.14f);
            float[] data = new float[length];
            float lp = 0f;
            var rng = new System.Random(31337);
            for (int i = 0; i < length; i++)
            {
                float u = i / (float)length;
                float env = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.45f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.28f;
                data[i] = (white - lp) * env * 0.48f;
            }

            AudioClip clip = AudioClip.Create("DW_GrassGrab", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSilkTwangClip()
        {
            const int sampleRate = 22050;
            int length = (int)(sampleRate * 0.18f);
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * 22f);
                float wave = Mathf.Sin(t * 2f * Mathf.PI * 520f) * 0.6f + Mathf.Sin(t * 2f * Mathf.PI * 780f) * 0.25f;
                data[i] = wave * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("DW_WebGrab", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCockroachStompClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.34f;
            int length = (int)(sampleRate * duration);
            float[] data = new float[length];
            float phase = 0f;
            float lpNoise = 0f;
            var rng = new System.Random(51907);

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float u = t / duration;
                float freq = Mathf.Lerp(60f, 24f, Mathf.Pow(u, 0.55f));
                phase += (2f * Mathf.PI * freq) / sampleRate;

                float attack = Mathf.Clamp01(t / 0.008f);
                float subEnv = attack * Mathf.Exp(-t * 9.5f);
                float sub = Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 1.98f) * 0.28f;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (white - lpNoise) * 0.14f;
                float mudBurst = lpNoise * Mathf.Exp(-t * 24f) * 0.55f;

                float sample = (sub * subEnv) + mudBurst;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.35f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DW_CockroachStomp", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCockroachStrikeClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.68f;
            int length = (int)(sampleRate * duration);
            float[] data = new float[length];
            float phase = 0f;
            float rumblePhase = 0f;
            float lpNoise = 0f;
            var rng = new System.Random(88421);

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)sampleRate;
                float u = t / duration;
                float freq = Mathf.Lerp(74f, 18f, Mathf.Pow(u, 0.42f));
                phase += (2f * Mathf.PI * freq) / sampleRate;
                rumblePhase += (2f * Mathf.PI * 31f) / sampleRate;

                float attack = Mathf.Clamp01(t / 0.004f);
                float subEnv = attack * Mathf.Exp(-t * 4.4f);
                float subSlam = (Mathf.Sin(phase) * 0.92f) + (Mathf.Sin(phase * 2.03f) * 0.34f);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise += (white - lpNoise) * 0.12f;
                float crack = white * Mathf.Exp(-t * 68f) * 0.72f;
                float rumbleTail = ((lpNoise * 0.55f) + (Mathf.Sin(rumblePhase) * 0.38f)) * Mathf.Exp(-t * 3.1f) * 0.48f;

                float sample = (subSlam * subEnv) + crack + rumbleTail;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sample * 1.55f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("DW_CockroachStrike", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (proceduralColdWindClip != null) Destroy(proceduralColdWindClip);
            if (proceduralGrassGrabClip != null) Destroy(proceduralGrassGrabClip);
            if (proceduralWebGrabClip != null) Destroy(proceduralWebGrabClip);
            if (proceduralCockroachStompClip != null) Destroy(proceduralCockroachStompClip);
            if (proceduralCockroachStrikeClip != null) Destroy(proceduralCockroachStrikeClip);
        }
    }
}
