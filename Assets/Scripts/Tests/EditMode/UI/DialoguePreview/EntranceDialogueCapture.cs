using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.DreamForest.Core;
using YunaLegend.DreamForestEntrance.Runtime;

namespace YunaLegend.DialoguePreview
{
    /// <summary>Stationary Unity renders of every opening dialogue; not a gameplay run.</summary>
    public static class EntranceDialogueCapture
    {
        public static void Capture()
        {
            string folder = Environment.GetEnvironmentVariable("YUNA_DIALOGUE_CAPTURE")
                ?? "Evidence/DialogueUx20261130/baseline";
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int[,] sizes = { { 360, 640 }, { 390, 844 }, { 640, 360 }, { 844, 390 },
                { 1280, 720 }, { 1920, 1080 }, { 2560, 1440 } };
            for (int i = 0; i < sizes.GetLength(0); i++)
            {
                CaptureViewport(folder, sizes[i, 0], sizes[i, 1]);
            }
            Debug.Log("[DIALOGUE_CAPTURE] Completed seven viewport fixtures.");
        }

        private static void CaptureViewport(string folder, int width, int height)
        {
            var owner = new GameObject("DialogueCapture");
            var view = owner.AddComponent<DreamEntranceView>();
            var target = new RenderTexture(width, height, 24);
            target.Create();
            try
            {
                view.Build();
                view.RenderCamera.targetTexture = target;
                var sim = new DreamForestSimulation();
                foreach (int beat in new[] { 1, 2, 4, 5 })
                {
                    sim.Opening.Index = beat;
                    sim.Opening.Age = 1.2f;
                    sim.Opening.Time = 10.2f;
                    view.Apply(sim, false, false, width, height);
                    Canvas.ForceUpdateCanvases();
                    VerifyDialogue(owner, view, sim, width, height);
                    view.RenderPainting();
                    view.RenderCamera.Render();
                    Save(target, Path.Combine(folder, $"{width}x{height}-beat{beat}.png"));
                }
                foreach (Text label in owner.GetComponentsInChildren<Text>(true))
                {
                    if (label.name == "LegacyAutoReading" || label.name == "LegacyAdvanceReading")
                    {
                        Debug.Log($"[DIALOGUE_BASELINE] {width}x{height} {label.name} font={label.fontSize}");
                    }
                }
                owner.GetComponentInChildren<EntrancePhaseMenuView>(true).Toggle();
                view.Apply(sim, false, false, width, height);
                Canvas.ForceUpdateCanvases();
                VerifyMenu(owner);
                view.RenderCamera.Render();
                Save(target, Path.Combine(folder, $"{width}x{height}-menu.png"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                RenderTexture.active = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static void VerifyMenu(GameObject owner)
        {
            RectTransform menu = Array.Find(owner.GetComponentsInChildren<RectTransform>(true),
                rect => rect.name == "EntrancePhasePanel");
            RectTransform card = Array.Find(owner.GetComponentsInChildren<RectTransform>(true),
                rect => rect.name == "EntranceNarration");
            if (menu == null || card == null)
            {
                throw new InvalidOperationException("Missing dialogue or menu surface.");
            }
            var corners = new Vector3[4];
            menu.GetWorldCorners(corners);
            Vector3 min = card.InverseTransformPoint(corners[0]);
            Vector3 max = card.InverseTransformPoint(corners[2]);
            if (card.rect.Overlaps(Rect.MinMaxRect(min.x, min.y, max.x, max.y)))
            {
                throw new InvalidOperationException("Phase menu overlaps the dialogue.");
            }
            foreach (Text text in menu.GetComponentsInChildren<Text>(true))
            {
                if (text.fontSize < 14 || text.resizeTextForBestFit)
                {
                    throw new InvalidOperationException("Phase menu violates the font floor.");
                }
            }
        }

        private static void VerifyDialogue(GameObject owner, DreamEntranceView view, DreamForestSimulation sim, int width, int height)
        {
            Text body = Array.Find(owner.GetComponentsInChildren<Text>(true), text => text.name == "EntranceBody");
            if (body == null)
            {
                return;
            }
            Text speaker = Array.Find(owner.GetComponentsInChildren<Text>(true), text => text.name == "EntranceSpeaker");
            RectTransform panel = (RectTransform)body.transform.parent;
            Vector3 position = panel.localPosition;
            Vector2 size = panel.sizeDelta;
            for (int frame = 0; frame < 300; frame++)
            {
                view.Apply(sim, false, false, width, height);
                Canvas.ForceUpdateCanvases();
            }
            if (panel.localPosition != position || panel.sizeDelta != size)
            {
                throw new InvalidOperationException("Dialogue layout drifted over 300 frames.");
            }
            float scale = Mathf.Min(width, height) < 480
                ? Mathf.Max(1f, Mathf.Min(width, height) / 390f) : Mathf.Max(1f, height / 720f);
            foreach (Text text in new[] { speaker, body })
            {
                if (text.fontSize / scale < 14f || text.preferredHeight > text.rectTransform.rect.height + 1f)
                {
                    throw new InvalidOperationException($"Unreadable or clipped {text.name} at {width}x{height}");
                }
                var corners = new Vector3[4];
                text.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector3 point = panel.InverseTransformPoint(corner);
                    if (point.x < panel.rect.xMin - 1f || point.x > panel.rect.xMax + 1f
                        || point.y < panel.rect.yMin - 1f || point.y > panel.rect.yMax + 1f)
                    {
                        throw new InvalidOperationException("Text bounds escape the paper.");
                    }
                }
            }
            if (body.text != DreamForestLevelData.OpeningBeats[sim.Opening.Index].Text)
            {
                throw new InvalidOperationException("Narrative content changed.");
            }
            Debug.Log($"[DIALOGUE_CHECK] {width}x{height} beat={sim.Opening.Index} body={body.fontSize / scale:F1}logical height={panel.rect.height:F1} stable=300 content=preserved");
        }

        private static void Save(RenderTexture source, string path)
        {
            RenderTexture previous = RenderTexture.active;
            var pixels = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = source;
                pixels.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
