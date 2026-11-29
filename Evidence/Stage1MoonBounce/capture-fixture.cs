using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YunaLegend.DarkRoom;
using YunaLegend.Camera25D;

namespace YunaLegend.Tests
{
    public sealed class MoonBounceCaptureTests
    {
        [UnityTest]
        public IEnumerator RenderControlledBeforeAndAfter()
        {
            const string scene = "Assets/Art/Illustrated25D/Environment/Stage2Runtime/Fase-Jogavel-Completa.unity";
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../MoonBounceCaptures"));
            Directory.CreateDirectory(output);
            float previousTimeScale = Time.timeScale;
            try
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;
                var all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                var flow = all.First(c => c.GetType().Name == "LegacyPlayableStageFlow");
                var lighting = all.First(c => c.GetType().Name == "PenumbraLightingT054");
                var scenery = all.First(c => c.GetType().Name == "StageSceneryController");
                var lightType = lighting.GetType();
                for (int i = 0; i < 4; i++) flow.GetType().GetMethod("AdvanceStepForAutomation").Invoke(flow, null);
                Time.timeScale = 0f;
                var player = UnityEngine.Object.FindFirstObjectByType<Yuna25DPlayerController>();
                var camera = Camera.main;
                Assert.IsNotNull(camera);
                var cameraDriver = camera.GetComponent<SideScroll25DCamera>();
                var nanda = (Transform)lightType.GetField("nanda").GetValue(lighting);
                var apply = lightType.GetMethod("Apply");
                var strength = lightType.GetField("moonBounceStrength");
                for (int view = 0; view < 2; view++)
                {
                    player.ResetPlayer(new Vector3(view == 0 ? -2f : 8f, -9f, 0f));
                    player.AutoRunActive = false;
                    player.SetFloorDeathActive(false);
                    camera.aspect = 16f / 9f;
                    cameraDriver.SnapToTargetX(player.transform.position.x);
                    scenery.GetType().GetMethod("FollowCamera").Invoke(scenery, new object[] { camera.transform.position });
                    nanda.position = player.transform.position + new Vector3(2.2f, 1.7f, -.15f);
                    yield return null;
                    nanda.position = player.transform.position + new Vector3(2.2f, 1.7f, -.15f);
                    foreach (float amount in new[] { 0f, .65f, 1f })
                    {
                        strength.SetValue(lighting, amount);
                        apply.Invoke(lighting, null);
                        Capture(camera, Path.Combine(output, $"view-{view}-bounce-{amount:0.00}.png"));
                    }
                }
                Debug.Log("MOON_BOUNCE_CAPTURES_OK " + output);
            }
            finally
            {
                Time.timeScale = previousTimeScale;
            }
        }

        private static void Capture(Camera camera, string filename)
        {
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes(filename, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
