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
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../NandaSoftReachCaptures"));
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
                    foreach (float amount in new[] { 0f, .18f })
                    {
                        strength.SetValue(lighting, .65f);
                        lightType.GetField("nandaSoftReach").SetValue(lighting, amount);
                        foreach (var trail in UnityEngine.Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None)) trail.Clear();
                        apply.Invoke(lighting, null);
                        Capture(camera, Path.Combine(output, $"view-{view}-reach-{amount:0.00}.png"));
                    }
                }
                Debug.Log("MOON_BOUNCE_CAPTURES_OK " + output);
            }
            finally
            {
                Time.timeScale = previousTimeScale;
            }
        }

        [Test]
        public void FairyHalo_KeepsPeakAndSpriteUnchangedAndOnlyExtendsSoftFringe()
        {
            var cameraGo = new GameObject("HaloContractCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = .5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 1 << 31;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.layer = 31;
            var material = new Material(Shader.Find("YunaLegend/RoomPenumbraT054"));
            material.mainTexture = Texture2D.whiteTexture;
            material.SetFloat("_HasMoonWindow", 0f);
            material.SetFloat("_MoonStrength", 0f);
            material.SetFloat("_Phosphor", 0f);
            quad.GetComponent<Renderer>().sharedMaterial = material;
            var rt = new RenderTexture(33, 33, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(33, 33, TextureFormat.RGB24, false);
            var oldActive = RenderTexture.active;
            camera.targetTexture = rt;
            Color Sample(float reach, float distance, int role = 0, float source = 1f)
            {
                material.SetFloat("_NandaSoftReach", reach);
                material.SetVector("_NandaPosition", new Vector4(distance, 0f, 0f, 0f));
                material.SetFloat("_NandaStrength", source);
                material.SetFloat("_Role", role);
                camera.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0f, 0f, 33f, 33f), 0, 0);
                tex.Apply();
                return tex.GetPixel(16, 16);
            }
            try
            {
                Assert.That(Vector3.Distance((Vector4)Sample(0f, 0f), (Vector4)Sample(.18f, 0f)), Is.LessThan(.005f), "Peak intensity changed");
                var originalFringe = Sample(0f, 4f);
                var softFringe = Sample(.18f, 4f);
                Assert.Greater(softFringe.b, originalFringe.b + .005f, "Outer halo did not extend");
                Assert.That(Vector3.Distance((Vector4)Sample(0f, 0f, 3), (Vector4)Sample(.18f, 0f, 3)), Is.LessThan(.005f), "Fairy sprite changed");
                Assert.That(Sample(.18f, 0f, 0, 0f).maxColorComponent, Is.LessThan(.005f), "Halo stayed on with source off");
                float previous = float.PositiveInfinity;
                for (int i = 0; i <= 24; i++)
                {
                    float value = Sample(.18f, i * .5f).b;
                    Assert.LessOrEqual(value, previous + .005f, "Visible ring in halo falloff");
                    previous = value;
                }
                Debug.Log($"SOFT_HALO_CONTRACT_OK fringeBefore={originalFringe.b:F4} fringeAfter={softFringe.b:F4}");
            }
            finally
            {
                RenderTexture.active = oldActive;
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(quad);
                UnityEngine.Object.DestroyImmediate(cameraGo);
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
