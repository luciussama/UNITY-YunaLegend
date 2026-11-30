using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.DialoguePreview
{
    /// <summary>Regression fixture for the shared dialogue adapter, distinct from gameplay evidence.</summary>
    public static class DialogueAdvanceCapture
    {
        private static readonly string[] PanelNames =
        {
            "DialogueBox", "PoeticCard", "PoeticOverlay", "PoeticNarration", "IntroPoeticNarrationCard", "EndingDialogueCard"
        };

        public static void Capture()
        {
            string folder = "Evidence/DialogueUx20261130/shared-cards";
            Directory.CreateDirectory(folder);
            int[,] sizes = { { 360, 640 }, { 390, 844 }, { 640, 360 }, { 844, 390 },
                { 1280, 720 }, { 1920, 1080 }, { 2560, 1440 } };
            for (int i = 0; i < sizes.GetLength(0); i++)
            {
                foreach (string name in PanelNames)
                {
                    VerifyAndCapture(folder, name, sizes[i, 0], sizes[i, 1]);
                }
            }
            Debug.Log("[DIALOGUE_SHARED] All 42 fixtures passed.");
        }

        private static void VerifyAndCapture(string folder, string name, int width, int height)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("FixtureCamera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.07f, .10f, .15f);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var target = new RenderTexture(width, height, 24);
            target.Create();
            camera.targetTexture = target;
            try
            {
                var canvas = new GameObject("FixtureCanvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                float scale = Mathf.Max(1f, height / 720f);
                var panel = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                panel.transform.SetParent(canvas.transform, false);
                HudTheme.Panel(panel.GetComponent<Image>());
                var rect = (RectTransform)panel.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
                rect.pivot = new Vector2(.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -24f * scale);
                rect.sizeDelta = new Vector2(Mathf.Min(width - 32f, 680f * scale), 240f * scale);
                Transform textParent = panel.transform;
                if (name == "EndingDialogueCard")
                {
                    var wrapper = new GameObject("InnerCreamCard", typeof(RectTransform));
                    wrapper.transform.SetParent(panel.transform, false);
                    var wrapperRect = (RectTransform)wrapper.transform;
                    wrapperRect.anchorMin = Vector2.zero;
                    wrapperRect.anchorMax = Vector2.one;
                    wrapperRect.offsetMin = wrapperRect.offsetMax = Vector2.zero;
                    textParent = wrapper.transform;
                }
                Text speaker = Label("Speaker", textParent, "Nanda", 16, new Vector2(.04f, .72f), new Vector2(.94f, .95f));
                const string message = "Yuna, estamos juntas.\nVamos seguir pelo caminho de flores.";
                Text body = Label("Body", textParent, message, 18, new Vector2(.04f, .22f), new Vector2(.94f, .70f));
                Text instruction = Label("AutoHintText", panel.transform, "Avança sozinho", 11,
                    new Vector2(0f, .04f), new Vector2(1f, .20f));
                var presenter = new GameObject("FixturePresenter", typeof(MobileDialoguePresenter)).GetComponent<MobileDialoguePresenter>();
                presenter.SetMobileViewportOverride(Mathf.Min(width, height) < 480, width, height);
                presenter.ApplyNow();
                Canvas.ForceUpdateCanvases();
                Vector3 position = rect.position;
                Vector2 size = rect.sizeDelta;
                for (int frame = 0; frame < 300; frame++)
                {
                    presenter.ApplyNow();
                    Canvas.ForceUpdateCanvases();
                }
                Require((rect.position - position).sqrMagnitude < .001f && (rect.sizeDelta - size).sqrMagnitude < .001f,
                    "Layout drift");
                Require(!instruction.gameObject.activeInHierarchy, "Advance instruction still visible");
                Require(body.text == message, "Dialogue changed");
                Require(panel.GetComponentsInChildren<Image>().Length == 2, "Missing or duplicated corner icon");
                VerifyBounds(rect, speaker);
                VerifyBounds(rect, body);
                if (width >= 1280)
                {
                    Require(rect.rect.height < 200f * scale, "Former footer space retained");
                }
                int advances = 0;
                panel.GetComponent<Button>().onClick.AddListener(() => advances++);
                panel.GetComponent<Button>().onClick.Invoke();
                Require(advances == 1, "Advance action failed");
                camera.Render();
                Save(target, Path.Combine(folder, $"{width}x{height}-{name}.png"));
                Debug.Log($"[DIALOGUE_SHARED] {name} {width}x{height} stable=300 instruction=absent content=preserved action=1");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static Text Label(string name, Transform parent, string content, int fontSize, Vector2 min, Vector2 max)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = HudTheme.DefaultFont;
            text.fontSize = fontSize;
            text.text = content;
            text.color = HudTheme.Ink;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = min;
            text.rectTransform.anchorMax = max;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return text;
        }

        private static void VerifyBounds(RectTransform panel, Text text)
        {
            Require(text.preferredHeight <= text.rectTransform.rect.height + 1f, "Text clipped");
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Vector3 point = panel.InverseTransformPoint(corner);
                Require(point.x >= panel.rect.xMin - 1f && point.x <= panel.rect.xMax + 1f
                    && point.y >= panel.rect.yMin - 1f && point.y <= panel.rect.yMax + 1f, "Text escaped paper");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Save(RenderTexture source, string path)
        {
            var pixels = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
            RenderTexture.active = source;
            pixels.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
