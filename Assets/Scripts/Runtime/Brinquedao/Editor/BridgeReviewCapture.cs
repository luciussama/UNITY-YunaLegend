using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Brinquedao.Runtime;

namespace YunaLegend.Brinquedao.Review
{
    // Explicit file trigger only. Never included in player builds.
    [InitializeOnLoad]
    public static class BridgeReviewCapture
    {
        private const string Trigger = "/tmp/yuna-bridge-review.trigger";
        private const string Active = "Yuna.BridgeReview.Active";
        private static string Output => "Evidence/BrinquedaoTexturas/TorrePonteV1/" + SessionState.GetString("Yuna.BridgeReview.Variant", "current");
        private static int snapshot;
        private static readonly float[] Stations = { 968f, 978f, 989.5f };
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static PlaygroundStage stage;
        private static PlaygroundRun run;
        private static int frame;
        private static bool initialized;
        private static bool paired;
        private static double deadline;
        static BridgeReviewCapture()
        {
            EditorApplication.update += Poll;
        }
        private static void Poll()
        {
            if (File.Exists(Trigger) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                string requestedVariant = File.ReadAllText(Trigger).Trim();
                string variant = requestedVariant == "baseline" ? "baseline"
                    : requestedVariant == "verify" ? "verify"
                    : "current";
                SessionState.SetString("Yuna.BridgeReview.Variant", variant);
                File.Delete(Trigger);
                Directory.CreateDirectory(Output + "/frames");
                SessionState.SetBool(Active, true);
                EditorSceneManager.OpenScene("Assets/Scenes/Brinquedao_Gameplay.unity");
                EditorApplication.isPlaying = true;
                return;
            }
            if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying) return;
            try
            {
                if (!initialized)
                {
                    stage = UnityEngine.Object.FindFirstObjectByType<PlaygroundStage>();
                    if (stage == null) return;
                    run = Get("run") as PlaygroundRun;
                    if (run == null) return;
                    var openingView = Get("openingView") as Component;
                    if (openingView != null) openingView.gameObject.SetActive(false);
                    Set("opening", null);
                    run = new PlaygroundRun(7);
                    Set("run", run);
                    Set("autoPlay", true);
                    typeof(PlaygroundStage).GetMethod("StartGameplay", Private).Invoke(stage, null);
                    File.WriteAllText(Output + "/materials.txt", DescribePilotMaterials());
                    Time.captureFramerate = 30;
                    frame = 0;
                    paired = false;
                    snapshot = 0;
                    initialized = true;
                    deadline = EditorApplication.timeSinceStartup + 120;
                }
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Review exceeded 120 seconds");
                if (run.X < 960f) return;
                Camera camera = Get("stageCamera") as Camera;
                if (run.X <= 995f)
                {
                    Render(camera, Output + "/frames/" + frame.ToString("D4") + ".png");
                    frame++;
                    if (snapshot < Stations.Length && run.X >= Stations[snapshot])
                    {
                        Render(camera, Output + "/passagem-" + snapshot + ".png");
                        File.AppendAllText(Output + "/stations.txt", snapshot + " X=" + run.X + " Y=" + run.Y + " time=" + run.Time + "\n");
                        snapshot++;
                    }
                    return;
                }
                File.WriteAllText(Output + "/capture.txt", "Unity=" + Application.unityVersion + "\nResolution=1280x720\nMode=Editor PlayMode existing QA pilot checkpoint7; normal gameplay camera via RenderTexture; overlay excluded\nFrames=" + frame + "\nCaptureFramerate=30\nResult=completed\n");
                Finish();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                File.WriteAllText(Output + "/error.txt", error.ToString());
                Finish();
            }
        }
        private static object Get(string name) => typeof(PlaygroundStage).GetField(name, Private).GetValue(stage);
        private static void Set(string name, object value) => typeof(PlaygroundStage).GetField(name, Private).SetValue(stage, value);

        private static string DescribePilotMaterials()
        {
            string[] targets =
            {
                "Tábua chanfrada da ponte piloto",
                "Soleira de madeira nivelada",
                "Arco acolchoado da torre piloto",
                "Torreão com encaixe acolchoado"
            };
            var lines = new List<string>();
            foreach (Renderer renderer in stage.GetComponentsInChildren<Renderer>(true))
            {
                if (!targets.Any(target => renderer.name.IndexOf(target, StringComparison.Ordinal) >= 0))
                    continue;

                var materials = new List<string>();
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                    {
                        materials.Add("<missing>");
                        continue;
                    }

                    Texture texture = material.HasProperty("_BaseMap")
                        ? material.GetTexture("_BaseMap")
                        : material.mainTexture;
                    materials.Add(material.name + " texture=" + (texture != null ? texture.name : "<none>"));
                }

                lines.Add(renderer.name + ": " + string.Join(", ", materials));
            }

            return string.Join("\n", lines);
        }

        private static void Finish()
        {
            SessionState.SetBool(Active, false);
            Time.captureFramerate = 0;
            initialized = false;
            EditorApplication.isPlaying = false;
        }
        private static void Render(Camera camera, string path)
        {
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
