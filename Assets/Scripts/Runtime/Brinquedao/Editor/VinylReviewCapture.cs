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
    public static class VinylReviewCapture
    {
        private const string Trigger = "/tmp/yuna-vinyl-review.trigger";
        private const string Active = "Yuna.VinylReview.Active";
        private const string Output = "Evidence/BrinquedaoTexturas/UnityVinilReview";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static PlaygroundStage stage;
        private static PlaygroundRun run;
        private static int frame;
        private static bool initialized;
        private static bool paired;
        private static double deadline;
        static VinylReviewCapture()
        {
            EditorApplication.update += Poll;
        }
        private static void Poll()
        {
            if (File.Exists(Trigger) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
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
                    run = new PlaygroundRun(0);
                    Set("run", run);
                    Set("autoPlay", true);
                    typeof(PlaygroundStage).GetMethod("StartGameplay", Private).Invoke(stage, null);
                    Time.captureFramerate = 30;
                    frame = 0;
                    paired = false;
                    initialized = true;
                    deadline = EditorApplication.timeSinceStartup + 120;
                }
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Review exceeded 120 seconds");
                if (run.X < 24f) return;
                Camera camera = Get("stageCamera") as Camera;
                if (run.X <= 55f)
                {
                    Render(camera, Output + "/frames/" + frame.ToString("D4") + ".png");
                    frame++;
                    if (!paired && run.X >= 40.5f)
                    {
                        Render(camera, Output + "/piloto-vinil-depois.png");
                        CaptureBefore(camera);
                        File.WriteAllText(Output + "/capture.txt", "Unity=" + Application.unityVersion +
                            "\nResolution=1280x720\nMode=Editor PlayMode; existing QA pilot enabled by editor fixture; opening skipped" +
                            "\nCamera=normal gameplay camera, RenderTexture capture (overlay UI excluded)" +
                            "\nBefore=original surface/trim triangle assignments reconstructed in memory; same pose/camera" +
                            "\nX=" + run.X + "\nY=" + run.Y + "\nSimulationTime=" + run.Time);
                        paired = true;
                    }
                    return;
                }
                File.AppendAllText(Output + "/capture.txt", "\nFrames=" + frame + "\nCaptureFramerate=30\nResult=completed\n");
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
        private static void Finish()
        {
            SessionState.SetBool(Active, false);
            Time.captureFramerate = 0;
            initialized = false;
            EditorApplication.isPlaying = false;
        }
        private static void CaptureBefore(Camera camera)
        {
            var renderer = stage.GetComponentsInChildren<MeshRenderer>().First(r =>
                r.sharedMaterials.Length == 3 && r.sharedMaterials[2] != null &&
                r.sharedMaterials[2].name.Contains("VinilCosturado"));
            var filter = renderer.GetComponent<MeshFilter>();
            Mesh original = filter.sharedMesh;
            Mesh before = UnityEngine.Object.Instantiate(original);
            var surface = original.GetTriangles(0).ToList();
            var trim = original.GetTriangles(1).ToList();
            int[] finish = original.GetTriangles(2);
            for (int i = 0; i < finish.Length; i += 6)
            {
                int side = finish[i] % 18;
                var target = side < 6 || side >= 8 ? trim : surface;
                for (int j = 0; j < 6; j++) target.Add(finish[i + j]);
            }
            before.subMeshCount = 2;
            before.SetTriangles(surface, 0);
            before.SetTriangles(trim, 1);
            var materials = renderer.sharedMaterials;
            try
            {
                filter.sharedMesh = before;
                renderer.sharedMaterials = new[] { materials[0], materials[1] };
                Render(camera, Output + "/piloto-vinil-antes.png");
            }
            finally
            {
                filter.sharedMesh = original;
                renderer.sharedMaterials = materials;
                UnityEngine.Object.DestroyImmediate(before);
            }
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
