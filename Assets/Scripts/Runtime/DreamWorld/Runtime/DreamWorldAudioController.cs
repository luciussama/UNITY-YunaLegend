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

        [SerializeField] private AudioClip mistyBluesMusic;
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
        private AudioClip proceduralGrassGrabClip;
        private AudioClip proceduralWebGrabClip;

        private DreamWorldPhase lastPhase = DreamWorldPhase.Opening;
        private int lastClimberIndex = -1;
        private int lastFalls;
        private int lastCheckpointIndex = -1;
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
            sfxSource = CreateSource(loop: false, volume: 0.70f);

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
                ambienceSource.volume = 0.08f;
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
            if (musicSource == null || mistyBluesMusic == null)
            {
                return;
            }

            bool shouldStart = sim.Phase != DreamWorldPhase.Opening || sim.Opening.MusicStarted;
            bool shouldFadeOut = sim.Phase == DreamWorldPhase.GlideLanding || sim.Phase == DreamWorldPhase.Finished;

            if (shouldStart && !musicStarted)
            {
                musicStarted = true;
                musicSource.clip = mistyBluesMusic;
                musicSource.volume = 0f;
                musicSource.Play();
            }

            if (!musicStarted)
            {
                return;
            }

            if (shouldFadeOut)
            {
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, 0f, MusicFadeOutRate * dt);
                if (musicSource.volume <= 0.001f && musicSource.isPlaying)
                {
                    musicSource.Stop();
                }
            }
            else if (sim.Phase == DreamWorldPhase.GameOver)
            {
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, MusicTargetVolume * 0.25f, 0.45f * dt);
            }
            else
            {
                if (!musicSource.isPlaying)
                {
                    musicSource.Play();
                }

                musicSource.volume = Mathf.MoveTowards(musicSource.volume, MusicTargetVolume, MusicFadeInRate * dt);
            }
        }

        private void UpdateAmbienceAndWind(DreamWorldSimulation sim, float dt)
        {
            if (ambienceSource == null)
            {
                return;
            }

            bool gliding = sim.Phase == DreamWorldPhase.GlideGust || sim.Phase == DreamWorldPhase.Gliding;
            AudioClip desiredClip = (gliding && glideWindClip != null) ? glideWindClip : proceduralColdWindClip;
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
                : (gliding ? 0.34f : 0.045f);
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, targetVol, 0.35f * dt);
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

            insectLoopSource.volume = Mathf.MoveTowards(insectLoopSource.volume, targetVol, 0.65f * dt);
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
                else if (sim.Phase == DreamWorldPhase.GlideGust && glideWindClip != null)
                {
                    PlaySfx(glideWindClip, 0.45f, 1.05f);
                }
                else if (sim.Phase == DreamWorldPhase.GameOver || sim.Phase == DreamWorldPhase.GlideFalling)
                {
                    PlaySfx(fallClip, 0.55f, 1f);
                }

                lastPhase = sim.Phase;
            }
            else if (sim.Phase == DreamWorldPhase.Climbing && sim.ClimberIndex != lastClimberIndex)
            {
                bool isWeb = sim.CurrentClimber != null && sim.CurrentClimber.Kind == DreamWorldClimberKind.Web;
                PlaySfx(isWeb ? proceduralWebGrabClip : proceduralGrassGrabClip, 0.42f, Random.Range(0.94f, 1.08f));
            }

            if (sim.Falls > lastFalls)
            {
                PlaySfx(fallClip, 0.50f, 1f);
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
            if (jumpGirlClip == null) jumpGirlClip = Resources.Load<AudioClip>("jump-girl");
            if (beetleWingsClip == null) beetleWingsClip = Resources.Load<AudioClip>("wings-beetle");
            if (beeWingsClip == null) beeWingsClip = Resources.Load<AudioClip>("wings-bee-v2");
            if (glideWindClip == null) glideWindClip = Resources.Load<AudioClip>("wings-dive");
        }

        private void BuildProceduralClips()
        {
            proceduralColdWindClip = CreateColdWindClip();
            proceduralGrassGrabClip = CreateGrassRustleClip();
            proceduralWebGrabClip = CreateSilkTwangClip();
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

        private void OnDestroy()
        {
            if (proceduralColdWindClip != null) Destroy(proceduralColdWindClip);
            if (proceduralGrassGrabClip != null) Destroy(proceduralGrassGrabClip);
            if (proceduralWebGrabClip != null) Destroy(proceduralWebGrabClip);
        }
    }
}
