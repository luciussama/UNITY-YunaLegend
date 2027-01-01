using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.Qa.Runtime;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Thin input/audio adapter for the pure dance run. Views receive only model samples.</summary>
    public sealed class TheatreDanceController : MonoBehaviour
    {
        public const string CompletedPrefKey = "YunaLegend.Theatre.Completed";
        private TheatreDanceAudio audioClock;
        private TheatreDanceCast cast;
        private TheatreDanceHud hud;
        private TheatreDanceRun run;
        private TheatreDanceQaPilot pilot;
        private TheatreDanceQaInputBridge qaInput;
        private TheatreDancePhase previousPhase;
        private int previousBeat = -1;
        private bool persisted;

        public void Bind(TheatreDanceRun model, TheatreDanceAudio audio, TheatreDanceCast dancers, TheatreDanceHud presentation)
        {
            run = model;
            audioClock = audio;
            cast = dancers;
            hud = presentation;
            hud.Pressed += Press;
            run.Judged += OnJudged;
            if (WebQaRuntime.Current.AutoPlay)
            {
                string url = Application.absoluteURL + (System.Environment.GetEnvironmentVariable("YUNA_QA_URL") ?? "");
                pilot = new TheatreDanceQaPilot(url.Contains("qa_dance_errors=1"));
                bool touch = YunaLegend.Presentation.TouchControlVisibility.HasTouch;
                if (url.Contains("qa_dance_input=keyboard"))
                {
                    touch = false;
                }
                qaInput = new TheatreDanceQaInputBridge(hud, touch);
                WebQaRuntime.LogEvent("theatre_dance_input_route", "route=" + (touch ? "pointer_touch" : "keyboard_state_events"));
            }

            WebQaRuntime.LogEvent("theatre_dance_started", "notes=" + run.Chart.notes.Length
                + ";beats=412;window_ms=" + run.HitWindow * 1000
                + ";initial_warmth=" + run.Warmth
                + ";placeholders=false;cast_mode=3d_humanoid");
        }

        private void OnDestroy()
        {
            qaInput?.Dispose();
            if (hud != null)
            {
                hud.Pressed -= Press;
            }

            if (run != null)
            {
                run.Judged -= OnJudged;
            }
        }

        private void Press(TheatreDanceDirection direction)
        {
            if (Time.timeScale > 0)
            {
                WebQaRuntime.LogEvent("theatre_dance_input", "source=" + (hud.Feedback.UsesTouch ? "touch" : "mouse")
                    + ";directions=" + direction + ";led=true");
                run.Press(direction, audioClock.MusicTime);
            }
        }

        private void OnJudged(int note, TheatreDanceJudgement result)
        {
            double now = audioClock != null ? audioClock.MusicTime : 0.0;
            if (cast != null && run != null)
            {
                cast.OnJudged(note, result, now, run);
                cast.Present(run, now);
                if (result == TheatreDanceJudgement.WrongDirection || result == TheatreDanceJudgement.Omission)
                {
                    WebQaRuntime.LogEvent("theatre_dance_error_pose", "note=" + note
                        + ";result=" + result
                        + ";pose=" + cast.CurrentSample(TheatreDanceDancerId.Yuna).StateName
                        + ";azul_pose=" + cast.CurrentSample(TheatreDanceDancerId.Azul).StateName
                        + ";amarela_pose=" + cast.CurrentSample(TheatreDanceDancerId.Amarela).StateName
                        + ";beat=" + run.Clock.BeatIndexAt(now)
                        + ";time=" + now);
                }
                else if (result == TheatreDanceJudgement.Hit)
                {
                    WebQaRuntime.LogEvent("theatre_dance_hit_pose", "note=" + note
                        + ";pose=" + cast.CurrentSample(TheatreDanceDancerId.Yuna).StateName
                        + ";azul_pose=" + cast.CurrentSample(TheatreDanceDancerId.Azul).StateName
                        + ";amarela_pose=" + cast.CurrentSample(TheatreDanceDancerId.Amarela).StateName
                        + ";beat=" + run.Clock.BeatIndexAt(now)
                        + ";time=" + now);
                }
            }

            WebQaRuntime.LogEvent("theatre_dance_judgement", "note=" + note + ";result=" + result + ";warmth=" + run.Warmth);
        }

        public static TheatreDanceDirection ReadKeyboard(Keyboard keys)
        {
            if (keys == null)
            {
                return TheatreDanceDirection.None;
            }

            TheatreDanceDirection pressed = TheatreDanceDirection.None;
            if (keys.aKey.wasPressedThisFrame)
            {
                pressed |= TheatreDanceDirection.Left;
            }
            if (keys.dKey.wasPressedThisFrame)
            {
                pressed |= TheatreDanceDirection.Right;
            }
            if (keys.wKey.wasPressedThisFrame)
            {
                pressed |= TheatreDanceDirection.Up;
            }
            if (keys.sKey.wasPressedThisFrame)
            {
                pressed |= TheatreDanceDirection.Down;
            }
            return pressed;
        }

        public void ProcessKeyboard(Keyboard keyboard, double musicTime, double uiTime)
        {
            if (run == null || Time.timeScale <= 0)
            {
                return;
            }
            TheatreDanceDirection pressed = ReadKeyboard(keyboard);
            if (pressed == TheatreDanceDirection.None)
            {
                return;
            }
            hud.ReceiveInput(pressed, false, uiTime);
            WebQaRuntime.LogEvent("theatre_dance_input", "source=keyboard;directions=" + pressed + ";led=true");
            run.Press(pressed, musicTime);
        }

        private void Update()
        {
            if (run == null || Time.timeScale == 0)
            {
                return;
            }

            double time = audioClock.MusicTime;
            run.Advance(time);
            if (pilot != null)
            {
                qaInput.Queue(pilot.Poll(run, time));
            }
            ProcessKeyboard(qaInput?.Keyboard ?? Keyboard.current, time, Time.unscaledTimeAsDouble);

            cast.Present(run, time);
            hud.Present(time);

            int beat = run.Clock.BeatIndexAt(time);
            if (beat != previousBeat)
            {
                previousBeat = beat;
                WebQaRuntime.LogEvent("theatre_dance_beat", "beat=" + beat
                    + ";time=" + time
                    + ";improv=" + run.ImprovisingAt(time)
                    + ";step=" + run.ChoreographyAt(time)
                    + ";yuna_pose=" + cast.CurrentSample(TheatreDanceDancerId.Yuna).StateName
                    + ";azul_pose=" + cast.CurrentSample(TheatreDanceDancerId.Azul).StateName
                    + ";amarela_pose=" + cast.CurrentSample(TheatreDanceDancerId.Amarela).StateName);
            }

            if (run.Phase != previousPhase)
            {
                previousPhase = run.Phase;
                WebQaRuntime.LogEvent("theatre_dance_phase", run.Phase.ToString());
            }

            if (!persisted && run.Phase == TheatreDancePhase.Complete)
            {
                persisted = true;
                PlayerPrefs.SetInt(CompletedPrefKey, 1);
                PlayerPrefs.Save();
                WebQaRuntime.LogEvent("theatre_dance_complete", "hits=" + run.Hits
                    + ";mistakes=" + run.Mistakes
                    + ";warmth=" + run.Warmth
                    + ";saved=1;bow_pose=true;hands_held_pose=true");
            }
        }
    }
}
