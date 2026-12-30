using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using YunaLegend.Theatre.Core;
using YunaLegend.Theatre.Runtime;

namespace YunaLegend.Theatre.PlayTests
{
    /// <summary>Isolated Mono adapter/rig bench; not a playable stage or a replacement for WebGL QA.</summary>
    public sealed class TheatreMonoRuntimeTests : InputTestFixture
    {
        private sealed class Bench : IDisposable
        {
            public readonly GameObject Root;
            public readonly TheatreDanceRun Run;
            public readonly TheatreDanceCast Cast;
            public readonly TheatreDanceHud Hud;
            public readonly TheatreDanceAudio Audio;
            public readonly Camera Camera;
            public readonly RenderTexture Target;

            public Bench(bool twoChords)
            {
                Time.timeScale = 1f;
                var chart = JsonUtility.FromJson<TheatreDanceChart>(Resources.Load<TextAsset>("TheatreDance/chart-inc1").text);
                if (twoChords)
                {
                    chart.notes = new[]
                    {
                        new TheatreDanceNote { beat = 2, directions = TheatreDanceDirection.Left | TheatreDanceDirection.Right },
                        new TheatreDanceNote { beat = 4, directions = TheatreDanceDirection.Down | TheatreDanceDirection.Up }
                    };
                }
                Run = new TheatreDanceRun(chart, false);
                Root = new GameObject("TheatreMonoBench");
                var cameraObject = new GameObject("BenchCamera", typeof(Camera));
                cameraObject.transform.SetParent(Root.transform, false);
                Camera = cameraObject.GetComponent<Camera>();
                Camera.orthographic = true;
                Camera.orthographicSize = 4.8f;
                Camera.aspect = 1280f / 720f;
                Camera.transform.position = new Vector3(0f, TheatreDanceFraming.CameraCenterY, -15f);
                Target = new RenderTexture(1280, 720, 24);
                Camera.targetTexture = Target;
                var castObject = new GameObject("BenchCast", typeof(TheatreDanceCast));
                castObject.transform.SetParent(Root.transform, false);
                Cast = castObject.GetComponent<TheatreDanceCast>();
                Cast.Build(Run, Camera);
                var hudObject = new GameObject("BenchHud", typeof(RectTransform), typeof(TheatreDanceHud));
                hudObject.transform.SetParent(Root.transform, false);
                Hud = hudObject.GetComponent<TheatreDanceHud>();
                Hud.Build(Run);
                Canvas canvas = hudObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = Camera;
                canvas.planeDistance = 5f;
                Hud.Present(0.0, new Rect(0, 0, 1280, 720), 1f);
                Audio = Root.AddComponent<TheatreDanceAudio>();
            }

            public void Capture(string name, double musicTime = 0.0)
            {
                Hud.Present(musicTime, new Rect(0, 0, 1280, 720), 1f);
                string folder = "Evidence/teatro-danca-refino/mono-426";
                Directory.CreateDirectory(folder);
                Canvas.ForceUpdateCanvases();
                Camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = Target;
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(image);
            }

            public void Dispose()
            {
                UnityEngine.Object.Destroy(Root);
                Target.Release();
                UnityEngine.Object.Destroy(Target);
            }
        }

        [UnityTest]
        public IEnumerator ActualMonoUpdateReadsBothWasdChordsAndLightsHud()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var bench = new Bench(true);
            try
            {
                yield return null;
                yield return null;
                bench.Capture("warmup");
                bench.Audio.Begin();
                bench.Root.AddComponent<TheatreDanceController>().Bind(bench.Run, bench.Audio, bench.Cast, bench.Hud);
                for (int note = 0; note < 2; note++)
                {
                    double deadline = Time.realtimeSinceStartupAsDouble + 5.0;
                    while (bench.Audio.MusicTime < bench.Run.NoteTime(note) - 0.015)
                    {
                        Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline));
                        yield return null;
                    }
                    InputSystem.QueueStateEvent(keyboard, note == 0 ? new KeyboardState(Key.A, Key.D) : new KeyboardState(Key.S, Key.W));
                    yield return null;
                    yield return null;
                    Assert.That(bench.Run.Hits, Is.EqualTo(note + 1), "Real Update must consume the queued WASD chord.");
                    Assert.That(bench.Hud.Feedback.UsesTouch, Is.False);
                    TheatreDanceDirection direction = note == 0 ? TheatreDanceDirection.Left : TheatreDanceDirection.Up;
                    Assert.That(bench.Hud.Feedback.Intensity(direction, Time.unscaledTimeAsDouble), Is.GreaterThan(0f));
                    bench.Capture("wasd-chord-" + note, bench.Audio.MusicTime);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                }
                Assert.That(bench.Run.Mistakes, Is.Zero);
            }
            finally
            {
                bench.Dispose();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator NativeMonoAnimatorsExecuteAllEightMotifsAndLowerHipsForFloor()
        {
            var bench = new Bench(false);
            try
            {
                yield return null;
                yield return null;
                float standingHips = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna).GetBoneTransform(HumanBodyBones.Hips).position.y;
                var seen = new HashSet<TheatreDanceClipId>();
                for (int beat = 0; beat < 400 && seen.Count < 8; beat += 2)
                {
                    TheatreDanceClipId clip = TheatreDancePhraseCatalog.StepAt(beat);
                    if (!seen.Add(clip))
                    {
                        continue;
                    }
                    double time = (bench.Run.Clock.TimeOfBeat(beat) + bench.Run.Clock.TimeOfBeat(beat + 2)) * 0.5;
                    bench.Run.Advance(time);
                    double settleUntil = Time.realtimeSinceStartupAsDouble + 0.20;
                    while (Time.realtimeSinceStartupAsDouble < settleUntil)
                    {
                        bench.Cast.Present(bench.Run, time);
                        yield return null;
                    }
                    foreach (TheatreDanceDancerId dancer in new[] { TheatreDanceDancerId.Azul, TheatreDanceDancerId.Yuna, TheatreDanceDancerId.Amarela })
                    {
                        Animator animator = bench.Cast.DancerAnimator(dancer);
                        string expected = TheatreDanceChoreographyState.ClipStateName(clip);
                        Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(expected), Is.True, dancer + " must enter " + expected);
                        Assert.That(animator.GetCurrentAnimatorClipInfo(0)[0].clip.name, Is.EqualTo(expected));
                    }
                    if (clip == TheatreDanceClipId.BackTurn || clip == TheatreDanceClipId.FloorTouch)
                    {
                        bench.Hud.Present(time, new Rect(0, 0, 1280, 720), 1f);
                        bench.Capture(TheatreDanceChoreographyState.ClipStateName(clip), time);
                    }
                    if (clip == TheatreDanceClipId.FloorTouch)
                    {
                        float loweredHips = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna).GetBoneTransform(HumanBodyBones.Hips).position.y;
                        Assert.That(loweredHips, Is.LessThan(standingHips - 0.35f), "Floor pose must deform the Humanoid, not only change its state label.");
                    }
                }
                Assert.That(seen.Count, Is.EqualTo(8));
            }
            finally
            {
                bench.Dispose();
            }
        }
    }
}
