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
        private AudioSource effects;
        private AudioSource music;
        private AudioSource slide;
        private AudioSource garden;
        private bool invitationPlayed;

        public void Build()
        {
            effects = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            slide = gameObject.AddComponent<AudioSource>();
            garden = gameObject.AddComponent<AudioSource>();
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
            cues.Add("jump", Make("Impulso", 0.18f, t => Sweep(t, 340, 850, 0.18)));
            cues.Add("land", Make("Pouso na espuma", 0.13f, t => Sweep(t, 145, -480, 0.13)));
            cues.Add("hit", Make("Bola quicando", 0.24f, t => Sweep(t, 550, -1200, 0.24)));
            cues.Add("bounce", Make("Cama elástica", 0.35f, t => Sweep(t, 225, 1375, 0.35)));
            cues.Add("boost", Make("Ganho de velocidade", 0.38f, t => Sweep(t, 400, 1600, 0.38)));
            cues.Add("lose", Make("Cambalhota", 0.5f, t => Sweep(t, 510, -730, 0.5)));
            cues.Add("trip", Make("Tropeço na borracha", 0.21f, t => Sweep(t, 225, -390, 0.21)));
            cues.Add("splash", Make("Mergulho na piscina final", 0.46f, t => Sweep(t, 530, -880, 0.46) * Math.Sin(t * 880)));
            cues.Add("launch", Make("Subida musical do trampolim", 1.05f, t =>
                Sweep(t, 210, 790, 1.05) * 0.68 +
                Math.Sin(2 * Math.PI * (375 * t + 190 * t * t)) * Math.Sin(Math.PI * t / 1.05) * 0.17));
            cues.Add("hop", Make("Passo elástico", 0.13f, t => Sweep(t, 255, 500, 0.13)));
            cues.Add("nap", Make("A brincadeira se aquieta", 1.7f, t =>
                (Math.Sin(t * 2 * Math.PI * 523.25) + Math.Sin(t * 2 * Math.PI * 659.25) * 0.50)
                * Math.Min(1, t * 35) * Math.Exp(-2.5 * t) * 0.19));
            cues.Add("creak", Make("Ponte rangendo", 0.30f, t => Sweep(t, 186, -120, 0.30) * Math.Sin(t * 128)));
            cues.Add("collapse", Make("Estrutura cedendo", 0.58f, t => Sweep(t, 102, -145, 0.58) * Math.Sin(t * 229)));
            cues.Add("finish", Make("Chegada", 0.65f, t => Sweep(t, 480, 440, 0.65)));
            music.clip = Resources.Load<AudioClip>("BrinquedaoAudio/brinquedao-blues-shuffle-metal-80s");
            music.loop = true;
            music.volume = 0f;
            slide.clip = Make("Ar no escorregador", 1f, t => Math.Sin(t * Math.PI * 126) * Math.Sin(t * Math.PI * 178) * 0.1);
            slide.loop = true;
            slide.volume = 0f;
            slide.Play();
        }

        public void Play(string cue)
        {
            if (cues.TryGetValue(cue, out AudioClip clip)) effects.PlayOneShot(clip, 0.52f);
        }

        public void PresentOpening(PlaygroundOpening opening)
        {
            garden.volume = opening.Index < 5 ? 0.74f : 0.74f * Mathf.Clamp01(1f - opening.Elapsed / 2f);
            if (opening.Index == 3 && !invitationPlayed)
            {
                invitationPlayed = true;
                Play("invitation");
            }
            if (opening.Index >= 5) EnsureMusic();
            music.volume = opening.Index < 5 ? 0f : opening.Index == 5
                ? Mathf.Lerp(0f, 0.15f, opening.Elapsed / opening.Current.Duration)
                : Mathf.Lerp(0.15f, 0.36f, opening.Elapsed / opening.Current.Duration);
        }

        private void EnsureMusic()
        {
            if (music.clip != null && !music.isPlaying) music.Play();
        }

        public void Present(PlaygroundRun run)
        {
            if (garden.isPlaying) garden.Stop();
            EnsureMusic();
            bool sliding = run.Section == PlaygroundSection.Spiral || run.Section == PlaygroundSection.Slides ||
                run.Section == PlaygroundSection.MegaLoop || run.Section == PlaygroundSection.LoopTube ||
                run.Section == PlaygroundSection.FastTube;
            slide.pitch = 0.65f + Mathf.Abs(run.Speed) / 32f;
            bool wind = PlaygroundFinale.HasWind(run.X);
            float focus = PlaygroundFinale.Closeup(run.X);
            slide.volume = wind ? 0.63f + focus * 0.21f : sliding ? 0.35f : 0f;
            float rest = run.Section == PlaygroundSection.Epilogue || run.Section == PlaygroundSection.Finished
                ? Mathf.InverseLerp(PlaygroundEpilogue.RunoutStart, PlaygroundEpilogue.Rest, run.X) : 0f;
            music.volume = (0.36f - focus * 0.09f) * (1f - rest * 0.94f);
            if (wind) slide.pitch = 1.06f + focus * 0.61f;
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
