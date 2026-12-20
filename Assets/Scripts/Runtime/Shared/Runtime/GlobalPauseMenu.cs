using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YunaLegend.Shared.Runtime
{
    /// <summary>
    /// Menu de pausa global presente em todas as fases de gameplay: pausar/continuar,
    /// voltar ao menu principal e ligar/desligar o som. Arena e BearChase ja trazem os
    /// tres recursos nos HUDs nativos, entao o overlay global nao aparece nelas.
    /// </summary>
    public sealed class GlobalPauseMenu : MonoBehaviour
    {
        private const string MutedPrefsKey = "yuna.audio.muted";
        private const string TitleSceneName = "TitleScreen";

        private static readonly string[] ScenesWithNativePauseHud = { "Arena_Gameplay", "BearChase_Gameplay" };
        private static readonly string[] ScenesWithNativePauseKey = { "Picnic_Gameplay", "Fase-Jogavel-Completa" };

        private Canvas canvas;
        private GameObject pauseButtonRoot;
        private GameObject panelRoot;
        private Text muteButtonLabel;
        private bool paused;
        private bool keyToggleEnabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("GlobalPauseMenu");
            DontDestroyOnLoad(go);
            go.AddComponent<GlobalPauseMenu>();
        }

        private void Awake()
        {
            ApplyMuted(PlayerPrefs.GetInt(MutedPrefsKey, 0) == 1);
            BuildUi();
            SceneManager.sceneLoaded += OnSceneLoaded;
            RefreshForScene(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                SetPaused(false);
                RefreshForScene(scene);
            }
        }

        private void RefreshForScene(Scene scene)
        {
            bool isTitle = scene.name == TitleSceneName;
            bool nativeHud = System.Array.IndexOf(ScenesWithNativePauseHud, scene.name) >= 0;
            keyToggleEnabled = System.Array.IndexOf(ScenesWithNativePauseKey, scene.name) < 0;
            bool show = !isTitle && !nativeHud;
            if (pauseButtonRoot != null)
            {
                pauseButtonRoot.SetActive(show);
            }

            if (!show && panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!keyToggleEnabled || pauseButtonRoot == null || !pauseButtonRoot.activeSelf)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                SetPaused(!paused);
            }
        }

        public void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = paused ? 0f : 1f;
            if (panelRoot != null)
            {
                panelRoot.SetActive(paused);
            }

            if (pauseButtonRoot != null)
            {
                pauseButtonRoot.SetActive(!paused && ShouldShowButton());
            }
        }

        private bool ShouldShowButton()
        {
            Scene scene = SceneManager.GetActiveScene();
            return scene.name != TitleSceneName
                && System.Array.IndexOf(ScenesWithNativePauseHud, scene.name) < 0;
        }

        private void GoToTitle()
        {
            SetPaused(false);
            SceneManager.LoadScene(TitleSceneName);
        }

        private void ToggleMute()
        {
            bool muted = PlayerPrefs.GetInt(MutedPrefsKey, 0) != 1;
            PlayerPrefs.SetInt(MutedPrefsKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuted(muted);
        }

        private void ApplyMuted(bool muted)
        {
            AudioListener.volume = muted ? 0f : 1f;
            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = muted ? "Som: desligado" : "Som: ligado";
            }
        }

        private void BuildUi()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(eventSystem);
            }

            var canvasGo = new GameObject("GlobalPauseCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            pauseButtonRoot = CreateButton(canvasGo.transform, "GlobalPauseButton", "II", font,
                new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(84f, 84f), 30,
                () => SetPaused(true));

            panelRoot = new GameObject("GlobalPausePanel");
            panelRoot.transform.SetParent(canvasGo.transform, false);
            var panelImage = panelRoot.AddComponent<Image>();
            panelImage.color = new Color(0.02f, 0.02f, 0.05f, 0.78f);
            RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            CreateButton(panelRoot.transform, "ResumeButton", "Continuar", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(380f, 84f), 30,
                () => SetPaused(false));
            CreateButton(panelRoot.transform, "TitleButton", "Menu principal", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(380f, 84f), 30,
                GoToTitle);
            GameObject muteButton = CreateButton(panelRoot.transform, "MuteButton", "Som: ligado", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(380f, 84f), 30,
                ToggleMute);
            muteButtonLabel = muteButton.GetComponentInChildren<Text>();
            ApplyMuted(PlayerPrefs.GetInt(MutedPrefsKey, 0) == 1);

            panelRoot.SetActive(false);
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Font font,
            Vector2 anchor, Vector2 anchoredPosition, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.10f, 0.12f, 0.20f, 0.92f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, anchor.y);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return go;
        }
    }
}
