using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;
using YunaLegend.ToyRoom.Runtime;

namespace YunaLegend.DialoguePreview
{
    public static class ToyRoomDialogueCapture
    {
        public static void Capture()
        {
            Directory.CreateDirectory("Evidence/DialogueUx20261130/toyroom-cards");
            foreach (Vector2Int size in new[] { new Vector2Int(390, 844), new Vector2Int(844, 390), new Vector2Int(1280, 720) })
            {
                CaptureViewport(size.x, size.y);
            }
            Debug.Log("[TOYROOM_DIALOGUE] All nine narrative samples passed.");
        }

        private static void CaptureViewport(int width, int height)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = new GameObject("IntroFixture", typeof(ToyRoomIntroCinematicController)).GetComponent<ToyRoomIntroCinematicController>();
            controller.SetViewportOverride(width, height);
            controller.Configure(null);
            controller.BeginIntroCinematic();
            var camera = new GameObject("CaptureCamera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var target = new RenderTexture(width, height, 24);
            target.Create();
            camera.targetTexture = target;
            Canvas canvas = controller.GetComponentInChildren<Canvas>(true);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            var presenter = new GameObject("Presenter", typeof(MobileDialoguePresenter)).GetComponent<MobileDialoguePresenter>();
            presenter.SetMobileViewportOverride(Mathf.Min(width, height) < 480, width, height);
            try
            {
                foreach (float time in new[] { 2f, 5f, 12f })
                {
                    for (int frame = 0; frame < 300; frame++)
                    {
                        controller.EvaluateAtTime(time);
                        presenter.ApplyNow();
                        Canvas.ForceUpdateCanvases();
                    }
                    var body = Array.Find(controller.GetComponentsInChildren<Text>(true), t => t.name == "BodyText");
                    if (body == null || body.text != controller.CurrentSample.DialogueText
                        || body.preferredHeight > body.rectTransform.rect.height + 1f)
                    {
                        throw new InvalidOperationException("ToyRoom narrative missing or clipped.");
                    }
                    foreach (Text text in controller.GetComponentsInChildren<Text>(true))
                    {
                        if (text.name == "AutoHintText" || text.name == "ClickHintText")
                        {
                            throw new InvalidOperationException("ToyRoom recreated advance instructions.");
                        }
                    }
                    camera.Render();
                    var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    pixels.Apply();
                    File.WriteAllBytes($"Evidence/DialogueUx20261130/toyroom-cards/{width}x{height}-{time:F0}.png", pixels.EncodeToPNG());
                    RenderTexture.active = null;
                    UnityEngine.Object.DestroyImmediate(pixels);
                    Debug.Log($"[TOYROOM_DIALOGUE] {width}x{height} t={time} no-instructions content=preserved stable-updates=300");
                }
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }
}
