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
                string folder = Environment.GetEnvironmentVariable("YUNA_DANCE_EVIDENCE") ?? "Evidence/teatro-danca-refino/mono-426";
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
        public IEnumerator DiagnoseFootAlignment434()
        {
            string folder = Environment.GetEnvironmentVariable("YUNA_FEET_434");
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("Opt-in foot axis/sole evidence.");
            }
            Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable("YUNA_DANCE_EVIDENCE", folder);
            var bench = new Bench(false);
            yield return null;
            bench.Hud.gameObject.SetActive(false);
            using (var csv = new StreamWriter(Path.Combine(folder, "feet.csv")))
            {
                csv.WriteLine("beat,phase,dancer,foot,yawBody,pitchFloor,rollFloor,soleGap,axisX,axisY,axisZ,shoeYaw,shoePitch,shoeRoll");
                foreach (int beat in new[] { 8, 56, 168 })
                {
                    foreach (float phase in new[] { 0.1f, 0.35f, 0.65f })
                    {
                        double time = bench.Run.Clock.TimeOfBeat(beat) + phase;
                        bench.Cast.Present(bench.Run, time);
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            var a = bench.Cast.DancerAnimator(dancer);
                            var sample = bench.Cast.CurrentSample(dancer);
                            a.SetInteger("Step", -1);
                            a.Play(sample.StateName, 0, (float)sample.Progress);
                            a.Update(0f);
                        }
                        bench.Cast.ApplyGrounding();
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            var a = bench.Cast.DancerAnimator(dancer);
                            Vector3 right = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position
                                - a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
                            Vector3 body = Vector3.Cross(right, Vector3.up).normalized;
                            if (Vector3.Dot(body, a.transform.forward) < 0f)
                            {
                                body = -body;
                            }
                            using (var support = new TheatreDanceFootSupport(bench.Cast.DancerRenderer(dancer)))
                            {
                                Vector2 size = bench.Cast.BackdropSprite.bounds.size;
                                float floor = TheatreDanceFraming.StageFloorY(bench.Camera.aspect, size.x, size.y);
                                float gap = support.LowestSoleY() - floor;
                                foreach (bool left in new[] { true, false })
                                {
                                    var foot = a.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                                    var toe = a.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                                    Vector3 axis = (toe.position - foot.position).normalized;
                                    Vector3 flat = Vector3.ProjectOnPlane(axis, Vector3.up).normalized;
                                    float yaw = Vector3.SignedAngle(body, flat, Vector3.up);
                                    float pitch = Mathf.Asin(Mathf.Clamp(axis.y, -1f, 1f)) * Mathf.Rad2Deg;
                                    // Foot local X is the side axis in these Mixamo rigs.
                                    float roll = Mathf.Asin(Mathf.Clamp(Vector3.Dot(foot.right, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
                                    string modelName = dancer == TheatreDanceDancerId.Yuna ? "yuna" : dancer == TheatreDanceDancerId.Azul ? "azul" : "amarela";
                                    var bindModel = Resources.Load<GameObject>("TheatreDance/Models/" + modelName + "-rigada");
                                    Transform bindFoot = null;
                                    foreach (var t in bindModel.GetComponentsInChildren<Transform>(true))
                                    {
                                        if (t.name == foot.name)
                                        {
                                            bindFoot = t;
                                            break;
                                        }
                                    }
                                    Quaternion frame = foot.rotation * Quaternion.Inverse(bindFoot.rotation);
                                    Vector3 shoeForward = frame * Vector3.forward;
                                    Vector3 shoeSide = frame * Vector3.right;
                                    float shoeYaw = Vector3.SignedAngle(body, Vector3.ProjectOnPlane(shoeForward, Vector3.up), Vector3.up);
                                    float shoePitch = Mathf.Asin(Mathf.Clamp(shoeForward.y, -1f, 1f)) * Mathf.Rad2Deg;
                                    float shoeRoll = Mathf.Asin(Mathf.Clamp(shoeSide.y, -1f, 1f)) * Mathf.Rad2Deg;
                                    csv.WriteLine(FormattableString.Invariant($"{beat},{phase},{dancer},{(left ? "L" : "R")},{yaw:F3},{pitch:F3},{roll:F3},{gap:F6},{axis.x:F5},{axis.y:F5},{axis.z:F5},{shoeYaw:F3},{shoePitch:F3},{shoeRoll:F3}"));
                                }
                            }
                        }
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            bench.Cast.DancerRoot(dancer).SetActive(dancer == TheatreDanceDancerId.Yuna);
                        }
                        var yuna = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
                        Vector3 center = (yuna.GetBoneTransform(HumanBodyBones.LeftFoot).position
                            + yuna.GetBoneTransform(HumanBodyBones.RightFoot).position) * 0.5f;
                        center.y -= 0.06f;
                        bench.Camera.orthographicSize = 0.65f;
                        bench.Camera.transform.position = center + new Vector3(0f, 0.28f, -4f);
                        bench.Camera.transform.LookAt(center);
                        bench.Capture($"beat-{beat}-phase-{phase:F2}-front", time);
                        bench.Camera.transform.position = center + new Vector3(-4f, 0.28f, 0f);
                        bench.Camera.transform.LookAt(center);
                        bench.Capture($"beat-{beat}-phase-{phase:F2}-side", time);
                        bench.Camera.transform.rotation = Quaternion.identity;
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            bench.Cast.DancerRoot(dancer).SetActive(true);
                        }
                    }
                }
            }
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator CaptureClumsyIntegration434()
        {
            string folder = Environment.GetEnvironmentVariable("YUNA_CLUMSY_434");
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("Opt-in integrated clumsy motion evidence.");
            }
            Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable("YUNA_DANCE_EVIDENCE", folder);
            var bench = new Bench(false);
            yield return null;
            bench.Hud.gameObject.SetActive(false);
            var seen = new HashSet<string>();
            double time = bench.Run.Clock.TimeOfBeat(8) + 0.01;
            var mesh = new Mesh();
            using (var csv = new StreamWriter(Path.Combine(folder, "motion.csv")))
            {
                csv.WriteLine("state,frame,time,rootY,hipsX,hipsY,hipsZ,minY,speed,transition");
                for (int attempt = 0; attempt < 36 && seen.Count < 3; attempt++)
                {
                    bench.Cast.OnJudged(attempt, TheatreDanceJudgement.Omission, time, bench.Run);
                    double start = bench.Run.Clock.NextBeatTime(time);
                    double end = bench.Cast.Choreography.ErrorEndTime;
                    var sample = bench.Cast.Choreography.Sample(bench.Run, start + 0.01, TheatreDanceDancerId.Yuna);
                    if (!TheatreDanceClumsyCatalog.IsClumsyState(sample.StateName) || !seen.Add(sample.StateName))
                    {
                        time = end + 0.01;
                        continue;
                    }
                    int frame = 0;
                    bool impact = false;
                    for (double t = start - 0.2; t < end + 0.75; t += 1.0 / 60.0, frame++)
                    {
                        bench.Cast.Present(bench.Run, t);
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            bench.Cast.DancerAnimator(dancer).Update(1f / 60f);
                        }
                        bench.Cast.ApplyGrounding();
                        var a = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
                        var renderer = bench.Cast.DancerRenderer(TheatreDanceDancerId.Yuna);
                        renderer.BakeMesh(mesh, true);
                        float min = float.MaxValue;
                        foreach (Vector3 vertex in mesh.vertices)
                        {
                            min = Mathf.Min(min, renderer.transform.TransformPoint(vertex).y);
                        }
                        Vector3 hips = a.GetBoneTransform(HumanBodyBones.Hips).position;
                        csv.WriteLine(FormattableString.Invariant($"{sample.StateName},{frame},{t:F5},{a.transform.position.y:F5},{hips.x:F5},{hips.y:F5},{hips.z:F5},{min:F5},{a.speed:F5},{a.IsInTransition(0)}"));
                        if (!impact && t >= (start + end) * 0.5)
                        {
                            bench.Capture(sample.StateName + "-impact", t);
                            impact = true;
                        }
                        if (frame % 6 == 0)
                        {
                            bench.Capture(sample.StateName + "-frame-" + frame.ToString("D4"), t);
                        }
                    }
                    var returnedAnimator = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
                    Assert.That(returnedAnimator.GetCurrentAnimatorStateInfo(0).IsName(sample.StateName), Is.False,
                        "Recovery must leave the fall state after the full exit blend.");
                    Assert.That(TheatreDanceClumsyCatalog.IsClumsyState(
                        bench.Cast.CurrentSample(TheatreDanceDancerId.Yuna).StateName), Is.False);
                    bench.Capture(sample.StateName + "-returned", end + 0.75);
                    time = end + 0.85;
                }
                Assert.That(seen.Count, Is.EqualTo(3));
            }
            UnityEngine.Object.Destroy(mesh);
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator MeasureFullMixamoClips()
        {
            string folder = Environment.GetEnvironmentVariable("YUNA_MIXAMO_ANALYSIS");
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("Opt-in mocap analysis.");
            }
            Directory.CreateDirectory(folder);
            var bench = new Bench(false);
            yield return null;
            Animator a = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
            a.transform.position = Vector3.zero;
            a.transform.rotation = Quaternion.identity;
            a.transform.localScale = Vector3.one;
            a.speed = 0;
            a.SetInteger("Step", -1);
            var mesh = new Mesh();
            var renderer = bench.Cast.DancerRenderer(TheatreDanceDancerId.Yuna);
            HumanBodyBones[] bones = { HumanBodyBones.Hips, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.RightLowerLeg, HumanBodyBones.Head, HumanBodyBones.LeftToes, HumanBodyBones.RightToes };
            foreach (AnimationClip clip in a.runtimeAnimatorController.animationClips)
            {
                if (!clip.name.StartsWith("mixamo-"))
                {
                    continue;
                }
                using (var csv = new StreamWriter(Path.Combine(folder, clip.name + ".csv")))
                {
                    csv.WriteLine("time,soleY," + string.Join(",", Array.ConvertAll(bones, b => b + "X," + b + "Y," + b + "Z")));
                    for (int frame = 0; frame <= Mathf.RoundToInt(clip.length * 30); frame++)
                    {
                        float t = Mathf.Min(clip.length - 0.0001f, frame / 30f);
                        a.Play(clip.name, 0, t / clip.length);
                        a.Update(0);
                        a.transform.position = Vector3.zero;
                        renderer.BakeMesh(mesh, true);
                        float minY = float.MaxValue;
                        foreach (Vector3 vertex in mesh.vertices)
                        {
                            minY = Mathf.Min(minY, renderer.transform.TransformPoint(vertex).y);
                        }
                        var line = new List<string> { t.ToString("F5", System.Globalization.CultureInfo.InvariantCulture), minY.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) };
                        foreach (HumanBodyBones bone in bones)
                        {
                            Vector3 v = a.GetBoneTransform(bone).position;
                            line.Add(v.x.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
                            line.Add(v.y.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
                            line.Add(v.z.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
                        }
                        csv.WriteLine(string.Join(",", line));
                    }
                }
            }
            UnityEngine.Object.Destroy(mesh);
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator DiagnoseSupportCoordinates()
        {
            if (Environment.GetEnvironmentVariable("YUNA_SUPPORT_DIAGNOSTIC") != "1")
            {
                Assert.Ignore("Opt-in support instrumentation diagnosis.");
            }
            var bench = new Bench(false);
            yield return null;
            var a = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
            var renderer = bench.Cast.DancerRenderer(TheatreDanceDancerId.Yuna);
            var mesh = new Mesh();
            int[] mask = TheatreDanceFootSupport.VertexIndices(renderer);
            foreach (float scale in new[] { 1f, 4.25f })
            {
                foreach (float rootY in new[] { 0f, -2f })
                {
                    a.transform.localScale = Vector3.one * scale;
                    a.transform.position = new Vector3(0f, rootY, 0f);
                    a.Play("mixamo-02-dancing", 0, 0.75f);
                    a.Update(0f);
                    foreach (bool useScale in new[] { false, true })
                    {
                        renderer.BakeMesh(mesh, useScale);
                        Vector3[] vertices = mesh.vertices;
                        float min = float.MaxValue;
                        float localMin = float.MaxValue;
                        Vector3 point = Vector3.zero;
                        foreach (int index in mask)
                        {
                            Vector3 world = renderer.transform.TransformPoint(vertices[index]);
                            localMin = Mathf.Min(localMin, vertices[index].y);
                            if (world.y < min)
                            {
                                min = world.y;
                                point = world;
                            }
                        }
                        Debug.Log(FormattableString.Invariant($"SUPPORT_COORD scale={scale} rootY={rootY} useScale={useScale} localMin={localMin} world={point} foot={a.GetBoneTransform(HumanBodyBones.LeftFoot).position} rendererScale={renderer.transform.lossyScale} rendererPos={renderer.transform.position} bounds={renderer.bounds}"));
                    }
                }
            }
            UnityEngine.Object.Destroy(mesh);
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator BakeMixamoGroundingCurves()
        {
            if (Environment.GetEnvironmentVariable("YUNA_BAKE_GROUNDING") != "1")
            {
                Assert.Ignore("Opt-in offline foot support bake.");
            }
            const string path = "Assets/Art/Theatre/Resources/TheatreDance/mixamo-manifest.json";
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(File.ReadAllText(path));
            var bench = new Bench(false);
            yield return null;
            var mesh = new Mesh();
            float stageScale = TheatreDanceFraming.DancerModelScale(bench.Camera.aspect);
            Quaternion stageRot = Quaternion.Euler(0f, 180f, 0f);
            foreach (var entry in manifest.clips)
            {
                int count = Mathf.CeilToInt(entry.clipLengthSeconds * 240f) + 1;

                // Pass 1: measure pure Yuna sole elevation without IK to extract 1:1 natural flight.
                bench.Cast.SetFootIkEnabled(false);
                Animator yunaAnim = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
                SkinnedMeshRenderer yunaRenderer = bench.Cast.DancerRenderer(TheatreDanceDancerId.Yuna);
                int[] yunaMask = TheatreDanceFootSupport.VertexIndices(yunaRenderer);
                yunaAnim.transform.rotation = stageRot;
                yunaAnim.transform.localScale = Vector3.one * stageScale;
                yunaAnim.speed = 0f;
                yunaAnim.SetInteger("Step", -1);
                float[] rawYunaSoles = new float[count];
                float contactFloor = float.MaxValue;
                for (int frame = 0; frame < count; frame++)
                {
                    float phase = frame / (float)(count - 1);
                    yunaAnim.transform.position = Vector3.zero;
                    yunaAnim.Play(entry.stateName, 0, Mathf.Min(phase, 0.99999f));
                    yunaAnim.Update(0f);
                    yunaRenderer.BakeMesh(mesh, true);
                    Vector3[] vertices = mesh.vertices;
                    float min = float.MaxValue;
                    foreach (int index in yunaMask)
                    {
                        min = Mathf.Min(min, yunaRenderer.transform.TransformPoint(vertices[index]).y);
                    }
                    float localMin = min / stageScale;
                    rawYunaSoles[frame] = localMin;
                    contactFloor = Mathf.Min(contactFloor, localMin);
                }
                var flight = new float[count];
                for (int frame = 0; frame < count; frame++)
                {
                    // Reproduce natural vertical root elevation 1:1 without damping while keeping
                    // grounded contact frames planted at zero flight.
                    flight[frame] = Mathf.Max(0f, rawYunaSoles[frame] - contactFloor);
                }
                flight[count - 1] = flight[0];
                bench.Cast.SetMixamoFlightCurve(entry.stateName, flight);

                // Pass 2: sample all three dancers with contact-gated Foot IK active on the exact
                // stage scale/rotation and final flight curve.
                bench.Cast.SetFootIkEnabled(true);
                float[][] soles = new float[3][];
                foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                {
                    Animator a = bench.Cast.DancerAnimator(dancer);
                    var renderer = bench.Cast.DancerRenderer(dancer);
                    int[] mask = TheatreDanceFootSupport.VertexIndices(renderer);
                    a.transform.rotation = stageRot;
                    a.transform.localScale = Vector3.one * stageScale;
                    a.speed = 0f;
                    a.SetInteger("Step", -1);
                    soles[(int)dancer] = new float[count];
                    for (int frame = 0; frame < count; frame++)
                    {
                        float phase = frame / (float)(count - 1);
                        a.transform.position = Vector3.zero;
                        a.Play(entry.stateName, 0, Mathf.Min(phase, 0.99999f));
                        a.Update(0f);
                        a.Update(0f);
                        renderer.BakeMesh(mesh, true);
                        Vector3[] vertices = mesh.vertices;
                        float min = float.MaxValue;
                        foreach (int index in mask)
                        {
                            min = Mathf.Min(min, renderer.transform.TransformPoint(vertices[index]).y);
                        }
                        soles[(int)dancer][frame] = min / stageScale;
                    }
                }
                float[][] offsets = new float[3][];
                for (int dancer = 0; dancer < 3; dancer++)
                {
                    offsets[dancer] = new float[count];
                    for (int frame = 0; frame < count; frame++)
                    {
                        offsets[dancer][frame] = flight[frame] - soles[dancer][frame];
                    }
                    offsets[dancer][count - 1] = offsets[dancer][0];
                }
                entry.groundOffsetsYuna = offsets[(int)TheatreDanceDancerId.Yuna];
                entry.groundOffsetsAzul = offsets[(int)TheatreDanceDancerId.Azul];
                entry.groundOffsetsAmarela = offsets[(int)TheatreDanceDancerId.Amarela];
                entry.flightHeights = flight;
                entry.rootHeightOffset = offsets[(int)TheatreDanceDancerId.Yuna][0];
            }
            File.WriteAllText(path, JsonUtility.ToJson(manifest, true) + "\n");
            UnityEngine.Object.Destroy(mesh);
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator CaptureMixamoModelPoses()
        {
            string folder = Environment.GetEnvironmentVariable("YUNA_MODEL_EVIDENCE");
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("Opt-in model deformation evidence.");
            }
            Environment.SetEnvironmentVariable("YUNA_DANCE_EVIDENCE", folder);
            var bench = new Bench(false);
            yield return null;
            bench.Hud.gameObject.SetActive(false);
            foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
            {
                bench.Cast.DancerRoot(dancer).SetActive(dancer == TheatreDanceDancerId.Yuna);
            }
            Animator animator = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
            animator.speed = 0f;
            animator.SetInteger("Step", -1);
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (!clip.name.StartsWith("mixamo-"))
                {
                    continue;
                }
                float extremeTime = 0f;
                float largestAngle = -2f;
                for (float t = 0f; t < clip.length; t += 1f / 30f)
                {
                    animator.Play(clip.name, 0, t / clip.length);
                    animator.Update(0f);
                    float angle = -Vector3.Dot(animator.GetBoneTransform(HumanBodyBones.Head).up,
                        animator.transform.forward);
                    if (angle > largestAngle)
                    {
                        largestAngle = angle;
                        extremeTime = t;
                    }
                }
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "pose-times.csv"),
                    FormattableString.Invariant($"{clip.name},{clip.length:F6},{extremeTime:F6},{largestAngle:F6}\n"));
                float[] times = { 0f, clip.length * 0.25f, clip.length * 0.5f,
                    clip.length * 0.75f, clip.length - 1f / 30f, extremeTime };
                for (int i = 0; i < times.Length; i++)
                {
                    animator.transform.position = Vector3.zero;
                    animator.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    animator.transform.localScale = Vector3.one * 4f;
                    animator.Play(clip.name, 0, times[i] / clip.length);
                    animator.Update(0f);
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(clip.name), Is.True);
                    Assert.That(animator.IsInTransition(0), Is.False, "Direct pose evidence must not sample a frozen crossfade.");
                    animator.transform.position = Vector3.zero;
                    Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                    bench.Camera.orthographicSize = 2.4f;
                    bench.Camera.transform.position = new Vector3(hips.x, hips.y + 0.1f, -15f);
                    bench.Capture(clip.name + "-pose-" + i, times[i]);
                    if (i == 5)
                    {
                        Vector3 neck = animator.GetBoneTransform(HumanBodyBones.Neck).position;
                        bench.Camera.orthographicSize = 0.55f;
                        bench.Camera.transform.position = new Vector3(neck.x, neck.y, -15f);
                        bench.Capture(clip.name + "-neck", times[i]);
                    }
                }
            }
            bench.Dispose();
        }

        [UnityTest]
        public IEnumerator CaptureMixamoVisualSequences()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("YUNA_DANCE_EVIDENCE")))
            {
                Assert.Ignore("Opt-in visual render sequence.");
            }
            var bench = new Bench(false);
            yield return null;
            yield return null;
            string folder = Environment.GetEnvironmentVariable("YUNA_DANCE_EVIDENCE");
            Directory.CreateDirectory(folder);
            var manifest = JsonUtility.FromJson<TheatreDanceMixamoManifest>(Resources.Load<TextAsset>("TheatreDance/mixamo-manifest").text);
            var entries = new Dictionary<int, TheatreDanceMixamoClipEntry>();
            foreach (var entry in manifest.clips)
            {
                entries[Animator.StringToHash(entry.stateName)] = entry;
            }
            using (var csv = new StreamWriter(Path.Combine(folder, "frames.csv")))
            {
                csv.WriteLine("section,frame,time,dancer,state,speed,phase,leftX,leftY,leftZ,rightX,rightY,rightZ,rootY,soleGap,supportError");
                var supportMesh = new Mesh();
                var masks = new int[3][];
                foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                {
                    masks[(int)dancer] = TheatreDanceFootSupport.VertexIndices(bench.Cast.DancerRenderer(dancer));
                }
                Vector2 backdropSize = bench.Cast.BackdropSprite.bounds.size;
                float floor = TheatreDanceFraming.StageFloorY(bench.Camera.aspect, backdropSize.x, backdropSize.y);
                int[] sections = { 0, 48, 112, 160, 232, 272, 320 };
                foreach (int beat in sections)
                {
                    double start = Math.Max(0, bench.Run.Clock.TimeOfBeat(beat) - 0.5);
                    double end = bench.Run.Clock.TimeOfBeat(beat + 16) + 0.25;
                    int frame = 0;
                    for (double t = start; t < end; t += 1.0 / 60.0, frame++)
                    {
                        bench.Cast.Present(bench.Run, t);
                        foreach (TheatreDanceDancerId dancer in Enum.GetValues(typeof(TheatreDanceDancerId)))
                        {
                            Animator a = bench.Cast.DancerAnimator(dancer);
                            a.Update(1f / 60f);
                            bench.Cast.ApplyGrounding();
                            float soleGap = float.NaN;
                            if (frame % 5 == 0)
                            {
                                var renderer = bench.Cast.DancerRenderer(dancer);
                                renderer.BakeMesh(supportMesh, true);
                                Vector3[] vertices = supportMesh.vertices;
                                float sole = float.MaxValue;
                                foreach (int index in masks[(int)dancer])
                                {
                                    sole = Mathf.Min(sole, renderer.transform.TransformPoint(vertices[index]).y);
                                }
                                soleGap = sole - floor;
                            }
                            float supportError = float.NaN;
                            if (!float.IsNaN(soleGap))
                            {
                                var state = a.GetCurrentAnimatorStateInfo(0);
                                float expectedFlight = entries.TryGetValue(state.shortNameHash, out var entry)
                                    ? TheatreDanceMixamoClipEntry.SampleCurve(entry.flightHeights, state.normalizedTime) : 0f;
                                if (a.IsInTransition(0))
                                {
                                    var next = a.GetNextAnimatorStateInfo(0);
                                    float nextFlight = entries.TryGetValue(next.shortNameHash, out var nextEntry)
                                        ? TheatreDanceMixamoClipEntry.SampleCurve(nextEntry.flightHeights, next.normalizedTime) : 0f;
                                    expectedFlight = Mathf.Lerp(expectedFlight, nextFlight,
                                        Mathf.Clamp01(a.GetAnimatorTransitionInfo(0).normalizedTime));
                                }
                                supportError = soleGap - expectedFlight * a.transform.localScale.y;
                                Assert.That(Mathf.Abs(supportError), Is.LessThanOrEqualTo(0.0155f),
                                    FormattableString.Invariant($"Support regression: beat={beat};frame={frame};dancer={dancer};state={bench.Cast.CurrentSample(dancer).StateName};phase={state.normalizedTime:F4};inTrans={a.IsInTransition(0)};soleGap={soleGap:F5};expFlight={expectedFlight * a.transform.localScale.y:F5}"));
                            }
                            Vector3 l = a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                            Vector3 r = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                            csv.WriteLine(FormattableString.Invariant($"{beat},{frame},{t:F5},{dancer},{bench.Cast.CurrentSample(dancer).StateName},{a.speed:F4},{a.GetCurrentAnimatorStateInfo(0).normalizedTime:F4},{l.x:F4},{l.y:F4},{l.z:F4},{r.x:F4},{r.y:F4},{r.z:F4},{a.transform.position.y:F4},{soleGap:F5},{supportError:F6}"));
                        }
                        bench.Cast.ApplyGrounding();
                        if (frame % 5 == 0 && Environment.GetEnvironmentVariable("YUNA_DANCE_METRICS_ONLY") != "1")
                        {
                            bench.Capture($"section-{beat:D3}-frame-{frame:D4}", t);
                        }
                    }
                }
                UnityEngine.Object.Destroy(supportMesh);
            }
            bench.Dispose();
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
                Vector2 size = bench.Cast.BackdropSprite.bounds.size;
                float floorY = TheatreDanceFraming.StageFloorY(bench.Camera.aspect, size.x, size.y);
                float standingHips = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna).GetBoneTransform(HumanBodyBones.Hips).position.y;

                // 1. Default mode is Mixamo mocap when mixamo-manifest.json has imported clips
                Assert.That(bench.Cast.Choreography.AnimationSource, Is.EqualTo(TheatreDanceAnimationSource.Mixamo));
                int[] sectionBeats = { 0, 48, 112, 160, 232, 272, 320 };
                var mixamoSeen = new HashSet<string>();
                foreach (int beat in sectionBeats)
                {
                    double start = bench.Run.Clock.TimeOfBeat(beat);
                    double end = bench.Run.Clock.TimeOfBeat(beat + 8);
                    double time = start + (end - start) * 0.45;
                    bench.Run.Advance(time);
                    double settleUntil = Time.realtimeSinceStartupAsDouble + 0.24;
                    while (Time.realtimeSinceStartupAsDouble < settleUntil)
                    {
                        bench.Cast.Present(bench.Run, time);
                        yield return null;
                    }

                    foreach (TheatreDanceDancerId dancer in new[] { TheatreDanceDancerId.Azul, TheatreDanceDancerId.Yuna, TheatreDanceDancerId.Amarela })
                    {
                        Animator animator = bench.Cast.DancerAnimator(dancer);
                        string expected = bench.Cast.CurrentSample(dancer).StateName;
                        Assert.That(expected, Does.StartWith("mixamo-"));
                        Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(expected), Is.True, dancer + " must enter " + expected);
                        Assert.That(animator.GetCurrentAnimatorClipInfo(0)[0].clip.name, Is.EqualTo(expected),
                            "A matching state must also play its actual Mixamo asset.");
                        mixamoSeen.Add(expected);
                    }

                    using (var support = new TheatreDanceFootSupport(bench.Cast.DancerRenderer(TheatreDanceDancerId.Yuna)))
                    {
                        float soleGap = support.LowestSoleY() - floorY;
                        Debug.Log($"THEATRE_MIXAMO_SOLE_CONTACT beat={beat} gap={soleGap:F5}");
                        Animator animator = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna);
                        var entry = bench.Cast.Choreography.MixamoManifest.ResolveClip(beat, TheatreDanceDancerId.Yuna);
                        float flight = TheatreDanceMixamoClipEntry.SampleCurve(entry.flightHeights,
                            animator.GetCurrentAnimatorStateInfo(0).normalizedTime) * animator.transform.localScale.y;
                        Assert.That(soleGap - flight, Is.InRange(-0.02f, 0.02f), "Shoe support must match the floor or source flight.");
                    }

                    if (beat == 0 || beat == 48 || beat == 160 || beat == 272)
                    {
                        bench.Hud.Present(time, new Rect(0, 0, 1280, 720), 1f);
                        bench.Capture("mixamo-beat-" + beat, time);
                    }
                }
                Assert.That(mixamoSeen.Count, Is.GreaterThanOrEqualTo(7));

                // 2. A/B Switch to Procedural preserves R6 phrases and floor deformation
                bench.Cast.Choreography.AnimationSource = TheatreDanceAnimationSource.Procedural;
                int bridgeBeat = 272; // PhraseBridgeLevelDrop
                double bStart = bench.Run.Clock.TimeOfBeat(bridgeBeat);
                double bEnd = bench.Run.Clock.TimeOfBeat(bridgeBeat + 8);
                double bTime = bStart + (bEnd - bStart) * 0.46;
                bench.Run.Advance(bTime);
                double bSettle = Time.realtimeSinceStartupAsDouble + 0.24;
                while (Time.realtimeSinceStartupAsDouble < bSettle)
                {
                    bench.Cast.Present(bench.Run, bTime);
                    yield return null;
                }
                Assert.That(bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna).GetCurrentAnimatorStateInfo(0).IsName("phrase-bridge-level-drop"), Is.True);
                float loweredHips = bench.Cast.DancerAnimator(TheatreDanceDancerId.Yuna).GetBoneTransform(HumanBodyBones.Hips).position.y;
                Assert.That(loweredHips, Is.LessThan(standingHips - 0.35f), "Procedural fallback floor phrase must remain intact.");
            }
            finally
            {
                bench.Dispose();
            }
        }
    }
}
