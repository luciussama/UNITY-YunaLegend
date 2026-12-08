using System;
using System.Collections.Generic;
using UnityEngine;
using YunaLegend.Brinquedao.Core;

namespace YunaLegend.Brinquedao.Runtime
{
    internal sealed class PlaygroundAudio : MonoBehaviour
    {
        private const int Rate = 22050;
        private readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>();
        private AudioClip[] stepClips;
        private AudioSource effects;
        private AudioSource footsteps;
        private AudioSource music;
        private AudioSource picnicMusic;
        private AudioSource slide;
        private AudioSource garden;
        private bool invitationPlayed;
        private int lastArrivalStep = -1;
        private int lastRunStep = -1;
        private int stepCursor;

        public void Build()
        {
            effects = gameObject.AddComponent<AudioSource>();
            footsteps = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            picnicMusic = gameObject.AddComponent<AudioSource>();
            slide = gameObject.AddComponent<AudioSource>();
            garden = gameObject.AddComponent<AudioSource>();
            picnicMusic.clip = Resources.Load<AudioClip>("PicnicAudio/picnic-music");
            picnicMusic.loop = true;
            picnicMusic.volume = 0f;
            stepClips = new[]
            {
                Resources.Load<AudioClip>("BrinquedaoAudio/step-01"),
                Resources.Load<AudioClip>("BrinquedaoAudio/step-02"),
                Resources.Load<AudioClip>("BrinquedaoAudio/step-03"),
                Resources.Load<AudioClip>("BrinquedaoAudio/step-04")
            };
            garden.clip = Make("Brisa e pássaros do piquenique", 7f, t =>
            {
                double bird = t % 2.3;
                return Math.Sin(t * Math.PI * 46) * Math.Sin(t * Math.PI * 79) * 0.014 +
                    Sweep(bird, 1950, -1150, 0.19) * Math.Min(1, t * 10) * 0.16;
            });
            garden.loop = true;
            garden.volume = 0f;
            garden.Play();
            cues.Add("invitation", Make("Cintilação azul", 0.8f,
                t => Sweep(t, 720, 1120, 0.8) * 0.38 + Sweep(t, 1020, 430, 0.7) * 0.19));
            cues.Add("jump", LoadOr("PicnicAudio/jump-girl", () => Make("Impulso", 0.18f, t => Sweep(t, 340, 850, 0.18))));
            cues.Add("land", LoadOr("BrinquedaoAudio/land-plush", () => Make("Pouso na espuma", 0.13f, t => Sweep(t, 145, -480, 0.13))));
            cues.Add("hit", LoadOr("BrinquedaoAudio/hit-rubber-ball", () => Make("Bola quicando", 0.24f, t => Sweep(t, 550, -1200, 0.24))));
            cues.Add("bounce", LoadOr("BrinquedaoAudio/trampoline-rubber-spring", () => Make("Cama elástica", 0.35f, t => Sweep(t, 225, 1375, 0.35))));
            cues.Add("boost", Make("Ganho de velocidade", 0.38f, t => Sweep(t, 400, 1600, 0.38)));
            cues.Add("lose", LoadOr("BrinquedaoAudio/fall-thud", () => Make("Cambalhota", 0.5f, t => Sweep(t, 510, -730, 0.5))));
            cues.Add("trip", LoadOr("BrinquedaoAudio/trip-foam-stumble", () => Make("Tropeço na borracha", 0.21f, t => Sweep(t, 225, -390, 0.21))));
            cues.Add("splash", LoadOr("BrinquedaoAudio/ballpit-splash", () => Make("Mergulho na piscina final", 0.46f, t => Sweep(t, 530, -880, 0.46) * Math.Sin(t * 880))));
            cues.Add("launch", LoadOr("BrinquedaoAudio/trampoline-rubber-spring", () => Make("Subida musical do trampolim", 1.05f, t =>
                Sweep(t, 210, 790, 1.05) * 0.68 +
                Math.Sin(2 * Math.PI * (375 * t + 190 * t * t)) * Math.Sin(Math.PI * t / 1.05) * 0.17)));
            cues.Add("hop", LoadOr("BrinquedaoAudio/trampoline-rubber-spring", () => Make("Passo elástico", 0.13f, t => Sweep(t, 255, 500, 0.13))));
            cues.Add("nap", Make("A brincadeira se aquieta", 1.7f, t =>
                (Math.Sin(t * 2 * Math.PI * 523.25) + Math.Sin(t * 2 * Math.PI * 659.25) * 0.50)
                * Math.Min(1, t * 35) * Math.Exp(-2.5 * t) * 0.19));
            cues.Add("creak", Make("Ponte rangendo", 0.30f, t => Sweep(t, 186, -120, 0.30) * Math.Sin(t * 128)));
            cues.Add("collapse", Make("Estrutura cedendo", 0.58f, t => Sweep(t, 102, -145, 0.58) * Math.Sin(t * 229)));
            cues.Add("finish", Make("Chegada", 0.65f, t => Sweep(t, 480, 440, 0.65)));
            for (int note = 0; note < 4; note++)
            {
                double frequency = new[] { 523.25, 587.33, 659.25, 783.99 }[note];
                cues.Add("echo-" + note, Make("Tecla de madeira " + note, 0.65f,
                    t => (Math.Sin(2 * Math.PI * frequency * t) + 0.27 * Math.Sin(2 * Math.PI * frequency * 2 * t))
                        * Math.Min(1, t * 180) * Math.Exp(-7 * t) * 0.45));
            }
            music.clip = Resources.Load<AudioClip>("BrinquedaoAudio/brinquedao-blues-shuffle-metal-80s");
            music.loop = true;
            music.volume = 0f;
            slide.clip = LoadOr("BrinquedaoAudio/slide-plastic-loop", () => Make("Ar no escorregador", 1f, t => Math.Sin(t * Math.PI * 126) * Math.Sin(t * Math.PI * 178) * 0.1));
            slide.loop = true;
            slide.volume = 0f;
            slide.Play();
        }

        private static AudioClip LoadOr(string resourcePath, Func<AudioClip> fallback)
        {
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            return clip != null ? clip : fallback();
        }

        public void Play(string cue)
        {
            if (cues.TryGetValue(cue, out AudioClip clip))
            {
                float vol = cue == "jump" ? 0.62f : cue == "hop" ? 0.28f : 0.58f;
                effects.PlayOneShot(clip, vol);
            }
        }

        private void PlayFootstep(float volume, float pitch)
        {
            if (stepClips == null || stepClips.Length == 0) return;
            AudioClip clip = stepClips[stepCursor % stepClips.Length];
            stepCursor++;
            if (clip == null) return;
            footsteps.pitch = pitch;
            footsteps.PlayOneShot(clip, volume);
        }

        public void PresentOpening(PlaygroundOpening opening, float arrivalTravelDistance = 0f)
        {
            garden.volume = opening.Index < 5 ? 0.42f : 0.42f * Mathf.Clamp01(1f - opening.Elapsed / 1.5f);
            if (opening.Index < 5)
            {
                if (picnicMusic.clip != null && !picnicMusic.isPlaying) picnicMusic.Play();
                picnicMusic.volume = 0.34f;
                music.volume = 0f;
                lastArrivalStep = -1;
            }
            else
            {
                float fadeOut = opening.Index == 5 ? Mathf.Clamp01(1f - opening.Elapsed / 1.5f) : 0f;
                picnicMusic.volume = 0.34f * fadeOut;
                if (fadeOut <= 0.001f && picnicMusic.isPlaying) picnicMusic.Stop();
                EnsureMusic();
                music.volume = opening.Index == 5
                    ? Mathf.Lerp(0f, 0.22f, opening.Elapsed / opening.Current.Duration)
                    : Mathf.Lerp(0.22f, 0.36f, opening.Elapsed / opening.Current.Duration);
                if (opening.ArrivalElapsed < 3.48f && arrivalTravelDistance > 0.01f)
                {
                    int stepIndex = Mathf.FloorToInt(arrivalTravelDistance / (PlaygroundArrivalMotion.NaturalCycleDistance * 0.5f));
                    if (stepIndex > lastArrivalStep)
                    {
                        lastArrivalStep = stepIndex;
                        PlayFootstep(0.32f, 0.96f + (stepIndex % 3) * 0.04f);
                    }
                }
            }
            if (opening.Index == 3 && !invitationPlayed)
            {
                invitationPlayed = true;
                Play("invitation");
            }
        }

        private void EnsureMusic()
        {
            if (music.clip != null && !music.isPlaying) music.Play();
        }

        public void Present(PlaygroundRun run, float strideDistance = 0f)
        {
            if (garden.isPlaying) garden.Stop();
            if (picnicMusic != null && picnicMusic.isPlaying) picnicMusic.Stop();
            EnsureMusic();
            float speed = Mathf.Abs(run.Speed);
            bool sliding = run.Section == PlaygroundSection.Spiral || run.Section == PlaygroundSection.Slides ||
                run.Section == PlaygroundSection.MegaLoop || run.Section == PlaygroundSection.LoopTube ||
                run.Section == PlaygroundSection.FastTube ||
                (run.Section == PlaygroundSection.Finale && PlaygroundFinale.Motion(run.X) == FinaleMotion.Tube);
            bool wind = PlaygroundFinale.HasWind(run.X);
            float focus = PlaygroundFinale.Closeup(run.X);
            if (wind)
            {
                slide.pitch = 1.06f + focus * 0.55f;
                slide.volume = 0.055f + focus * 0.035f;
            }
            else if (sliding && speed > 0.5f)
            {
                float norm = Mathf.Clamp01(speed / 44f);
                slide.pitch = Mathf.Lerp(0.72f, 1.46f, norm);
                slide.volume = Mathf.Lerp(0.010f, 0.044f, Mathf.Clamp01(speed / 16f));
            }
            else
            {
                slide.volume = 0f;
            }

            if (run.Grounded && !sliding && speed > 1.5f && run.NapTime <= 0f && !run.Lost)
            {
                int stepIndex = Mathf.FloorToInt(strideDistance / 2.65f);
                if (stepIndex != lastRunStep)
                {
                    if (lastRunStep >= 0)
                    {
                        float norm = Mathf.Clamp01(speed / 34f);
                        float pitch = Mathf.Lerp(0.88f, 1.22f, norm) + ((stepIndex & 1) == 0 ? -0.03f : 0.03f);
                        float vol = Mathf.Lerp(0.20f, 0.44f, norm);
                        PlayFootstep(vol, pitch);
                    }
                    lastRunStep = stepIndex;
                }
            }
            else if (!run.Grounded || speed <= 1.5f)
            {
                lastRunStep = Mathf.FloorToInt(strideDistance / 2.65f);
            }

            float rest = run.Section == PlaygroundSection.Epilogue || run.Section == PlaygroundSection.Finished
                ? Mathf.InverseLerp(PlaygroundEpilogue.RunoutStart, PlaygroundEpilogue.Rest, run.X) : 0f;
            music.volume = (0.36f - focus * 0.09f) * (1f - rest * 0.94f);
        }

        private static AudioClip Make(string name, float seconds, Func<double, double> sample)
        {
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = (float)sample(i / (double)Rate);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static double Sweep(double t, double frequency, double bend, double length) =>
            Math.Sin(2 * Math.PI * (frequency * t + bend * t * t / 2)) *
            Math.Min(1, t * 200) * Math.Pow(Math.Max(0, 1 - t / length), 2) * 0.52;

        private void OnDestroy()
        {
            foreach (AudioClip clip in cues.Values) Destroy(clip);
            if (slide != null) Destroy(slide.clip);
            if (garden != null) Destroy(garden.clip);
        }
    }
}
