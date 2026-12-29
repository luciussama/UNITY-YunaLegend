using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YunaLegend.UI
{
    /// <summary>
    /// Bandeirinha no topo da tela de entrada: abre um dropdown para escolher a fase.
    /// Lista rolavel de fases, limitada ao viewport e acessivel por mouse e teclado.
    /// </summary>
    public sealed class TitlePhaseSelector : MonoBehaviour
    {
        [SerializeField] private TitleScreenController controller;
        [SerializeField] private Button flagButton;
        [SerializeField] private GameObject dropdownRoot;
        [SerializeField] private Button backdropButton;
        [SerializeField] private Button[] itemButtons;
        [SerializeField] private Text[] itemLabels;
        [SerializeField] private string[] itemScenes;

        private static readonly Color Cream = new Color(0.95f, 0.90f, 0.78f);
        private static readonly Color SubOptionCream = new Color(0.84f, 0.89f, 0.79f);
        private static readonly Color Gold = new Color(1f, 0.84f, 0.55f);

        public bool IsOpen => dropdownRoot != null && dropdownRoot.activeSelf;
        public int ItemCount => itemScenes != null ? itemScenes.Length : 0;
        private ScrollRect phaseScroll;
        private RectTransform phasePanel;
        private RectTransform phaseViewport;
        private RectTransform phaseContent;
        private Scrollbar phaseScrollbar;
        private GameObject lastFocusedItem;
        private Vector2 lastViewportSize;
        private float rowStep;
        private string selectedScene;
        public string CurrentPhaseScene
        {
            get => !string.IsNullOrEmpty(selectedScene) ? selectedScene : ResolveDefaultPhaseScene();
            private set => selectedScene = value;
        }

        private string ResolveDefaultPhaseScene()
        {
            if (itemScenes == null || itemScenes.Length == 0)
            {
                return null;
            }

            var labels = new string[itemScenes.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = itemLabels != null && i < itemLabels.Length ? PhaseLabel(i) : string.Empty;
            }
            int index = ResolveInitialPhaseIndex(TitleScreenController.ShouldForceFirstStageOnStart(),
                Application.isEditor, labels);
            return itemScenes[index];
        }

        /// <summary>Playtest suboptions stay explicit in players; only the Editor defaults to the newest entry.</summary>
        public static int ResolveInitialPhaseIndex(bool forceFirstStage, bool editor, string[] labels)
        {
            if (labels == null || labels.Length == 0)
            {
                return -1;
            }
            if (forceFirstStage)
            {
                return 0;
            }
            if (editor)
            {
                return labels.Length - 1;
            }
            for (int i = labels.Length - 1; i >= 0; i--)
            {
                if (!IsSubOptionLabel(labels[i]))
                {
                    return i;
                }
            }
            return 0;
        }

        private void Awake()
        {
            if (flagButton != null) flagButton.onClick.AddListener(Toggle);
            if (backdropButton != null) backdropButton.onClick.AddListener(Close);
        }

        private void Start()
        {
            // Initial hiding must not steal the main menu's New Game selection.
            // Close() restores focus only after an actual dropdown interaction.
            if (dropdownRoot != null) dropdownRoot.SetActive(false);
            if (itemButtons != null)
            {
                for (int i = 0; i < itemButtons.Length; i++)
                {
                    int index = i;
                    if (itemButtons[i] != null)
                    {
                        if (itemButtons[i].GetComponent<Graphic>() == null)
                        {
                            var hitArea = itemButtons[i].gameObject.AddComponent<Image>();
                            hitArea.color = new Color(1f, 1f, 1f, 0.002f);
                            hitArea.raycastTarget = true;
                        }

                        itemButtons[i].onClick.AddListener(() => Choose(index));
                    }
                }
            }
            CurrentPhaseScene = ResolveDefaultPhaseScene();
            if (controller != null && !string.IsNullOrEmpty(CurrentPhaseScene))
            {
                controller.SetPhase(CurrentPhaseScene);
            }
            UpdateSelection();
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        public void Toggle()
        {
            Debug.Log($"[TitlePhaseSelector] Toggle dropdown (wasOpen={IsOpen}, items={ItemCount})");
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (dropdownRoot == null) return;
            dropdownRoot.SetActive(true);
            FitDropdownToViewport();
            UpdateSelection();
            if (phaseScroll != null) phaseScroll.verticalNormalizedPosition = 1f;
            lastFocusedItem = null;
            if (EventSystem.current != null && itemButtons != null && itemButtons.Length > 0 && itemButtons[0] != null)
                EventSystem.current.SetSelectedGameObject(itemButtons[0].gameObject);
        }

        private void LateUpdate()
        {
            if (!IsOpen)
            {
                return;
            }
            var parent = dropdownRoot.transform as RectTransform;
            if (parent != null && parent.rect.size != lastViewportSize)
            {
                FitDropdownToViewport();
            }
            GameObject focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (focused != lastFocusedItem)
            {
                RevealFocusedItem(focused);
                lastFocusedItem = focused;
            }
        }

        private void FitDropdownToViewport()
        {
            EnsureScrollableList();
            var parent = dropdownRoot.transform as RectTransform;
            if (parent == null || phasePanel == null)
            {
                return;
            }
            dropdownRoot.transform.localScale = Vector3.one;
            lastViewportSize = parent.rect.size;
            lastFocusedItem = null;
            float unit = parent.rect.width / Mathf.Max(1f, LogicalViewportWidth());
            float width = Mathf.Min(360f * unit, parent.rect.width - 24f * unit);
            float height = Mathf.Min(414f * unit, parent.rect.height - 40f * unit);
            phasePanel.anchorMin = phasePanel.anchorMax = new Vector2(0.5f, 0.5f);
            phasePanel.pivot = new Vector2(0.5f, 0.5f);
            phasePanel.anchoredPosition = Vector2.zero;
            phasePanel.sizeDelta = new Vector2(width, height);
            var header = phasePanel.Find("Titulo_Fases")?.GetComponent<Text>();
            if (header != null)
            {
                header.fontSize = Mathf.CeilToInt(26f * unit);
                header.alignment = TextAnchor.MiddleCenter;
                header.rectTransform.anchorMin = new Vector2(0f, 1f);
                header.rectTransform.anchorMax = Vector2.one;
                header.rectTransform.pivot = new Vector2(0.5f, 1f);
                header.rectTransform.anchoredPosition = new Vector2(0f, -10f * unit);
                header.rectTransform.sizeDelta = new Vector2(-24f * unit, 36f * unit);
            }
            phaseViewport.offsetMin = new Vector2(14f * unit, 14f * unit);
            phaseViewport.offsetMax = new Vector2(-38f * unit, -54f * unit);
            var bar = phaseScrollbar.GetComponent<RectTransform>();
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = Vector2.one;
            bar.offsetMin = new Vector2(-26f * unit, 14f * unit);
            bar.offsetMax = new Vector2(-10f * unit, -54f * unit);
            rowStep = 62f * unit;
            phaseContent.sizeDelta = new Vector2(0f, ItemCount * rowStep);
            for (int i = 0; i < itemButtons.Length; i++)
            {
                if (itemButtons[i] == null)
                {
                    continue;
                }
                var row = itemButtons[i].GetComponent<RectTransform>();
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = Vector2.one;
                row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, -i * rowStep);
                row.sizeDelta = new Vector2(0f, rowStep - 6f * unit);
                if (itemLabels[i] != null)
                {
                    bool isSubOption = IsSubOptionLabel(PhaseLabel(i));
                    float baseSize = isSubOption ? 19f : 22f;
                    itemLabels[i].fontSize = Mathf.Max(14, Mathf.CeilToInt(baseSize * unit));
                    itemLabels[i].resizeTextForBestFit = false;
                    itemLabels[i].rectTransform.offsetMin = new Vector2(isSubOption ? 22f * unit : 0f, 0f);
                    itemLabels[i].rectTransform.offsetMax = Vector2.zero;
                }
            }
            phaseScroll.scrollSensitivity = 30f * unit;
            Canvas.ForceUpdateCanvases();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int emscripten_get_element_css_size(string target, out double width, out double height);
#endif

        private static float LogicalViewportWidth()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (emscripten_get_element_css_size("#unity-canvas", out double width, out double height) == 0 && width > 0)
            {
                return (float)width;
            }
#endif
            return Screen.width;
        }

        private void EnsureScrollableList()
        {
            if (phaseScroll != null || dropdownRoot == null)
            {
                return;
            }
            phasePanel = dropdownRoot.transform.Find("Painel_Fases") as RectTransform;
            if (phasePanel == null)
            {
                return;
            }
            phaseViewport = MakeRect("Viewport_Fases", phasePanel);
            phaseViewport.anchorMin = Vector2.zero;
            phaseViewport.anchorMax = Vector2.one;
            phaseViewport.gameObject.AddComponent<RectMask2D>();
            var hitArea = phaseViewport.gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0.002f);
            phaseContent = MakeRect("Conteudo_Fases", phaseViewport);
            phaseContent.anchorMin = new Vector2(0f, 1f);
            phaseContent.anchorMax = Vector2.one;
            phaseContent.pivot = new Vector2(0.5f, 1f);
            phaseContent.anchoredPosition = Vector2.zero;
            for (int i = 0; i < itemButtons.Length; i++)
            {
                if (itemButtons[i] == null)
                {
                    continue;
                }
                itemButtons[i].transform.SetParent(phaseContent, false);
                var navigation = itemButtons[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = i > 0 ? itemButtons[i - 1] : null;
                navigation.selectOnDown = i + 1 < itemButtons.Length ? itemButtons[i + 1] : null;
                itemButtons[i].navigation = navigation;
            }
            var track = MakeRect("Rolagem_Lateral", phasePanel);
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.28f, 0.20f, 0.35f, 0.24f);
            var handle = MakeRect("Alca", track);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.48f, 0.34f, 0.57f);
            phaseScrollbar = track.gameObject.AddComponent<Scrollbar>();
            phaseScrollbar.handleRect = handle;
            phaseScrollbar.targetGraphic = handleImage;
            phaseScrollbar.direction = Scrollbar.Direction.BottomToTop;
            phaseScrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            phaseScroll = phasePanel.gameObject.AddComponent<ScrollRect>();
            phaseScroll.viewport = phaseViewport;
            phaseScroll.content = phaseContent;
            phaseScroll.horizontal = false;
            phaseScroll.vertical = true;
            phaseScroll.movementType = ScrollRect.MovementType.Clamped;
            phaseScroll.verticalScrollbar = phaseScrollbar;
            phaseScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private static RectTransform MakeRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private void RevealFocusedItem(GameObject focused)
        {
            if (phaseContent == null || focused == null || !focused.transform.IsChildOf(phaseContent))
            {
                return;
            }
            var row = focused.transform as RectTransform;
            float top = -row.anchoredPosition.y;
            float offset = phaseContent.anchoredPosition.y;
            float viewportHeight = phaseViewport.rect.height;
            if (top < offset)
            {
                offset = top;
            }
            else if (top + row.rect.height > offset + viewportHeight)
            {
                offset = top + row.rect.height - viewportHeight;
            }
            phaseScroll.StopMovement();
            phaseContent.anchoredPosition = new Vector2(0f,
                Mathf.Clamp(offset, 0f, Mathf.Max(0f, phaseContent.rect.height - viewportHeight)));
        }

        public void Close()
        {
            if (dropdownRoot != null) dropdownRoot.SetActive(false);
            if (EventSystem.current != null && flagButton != null)
                EventSystem.current.SetSelectedGameObject(flagButton.gameObject);
        }

        public void Choose(int index)
        {
            if (itemScenes == null || index < 0 || index >= itemScenes.Length) return;
            CurrentPhaseScene = itemScenes[index];
            Debug.Log($"[TitlePhaseSelector] Fase selecionada: {CurrentPhaseScene}");
            UpdateSelection();
            Close();
            if (controller != null) controller.StartPhase(CurrentPhaseScene);
        }

        private void UpdateSelection()
        {
            if (itemLabels == null || itemScenes == null) return;
            for (int i = 0; i < itemLabels.Length && i < itemScenes.Length; i++)
            {
                if (itemLabels[i] == null) continue;
                bool selected = itemScenes[i] == CurrentPhaseScene;
                string baseLabel = PhaseLabel(i);
                bool isSubOption = IsSubOptionLabel(baseLabel);
                itemLabels[i].color = selected ? Gold : (isSubOption ? SubOptionCream : Cream);
                itemLabels[i].text = selected ? "• " + baseLabel : baseLabel;
            }
        }

        private static bool IsSubOptionLabel(string label)
        {
            return !string.IsNullOrEmpty(label) && label.TrimStart().StartsWith("↳");
        }

        private string PhaseLabel(int index)
        {
            if (itemLabels[index] == null) return string.Empty;
            string text = itemLabels[index].text;
            return text.StartsWith("• ") ? text.Substring(2) : text;
        }

        public void Configure(TitleScreenController owner, Button flag, GameObject root, Button backdrop,
            Button[] buttons, Text[] labels, string[] scenes)
        {
            controller = owner;
            flagButton = flag;
            dropdownRoot = root;
            backdropButton = backdrop;
            itemButtons = buttons;
            itemLabels = labels;
            itemScenes = scenes;
            if (scenes != null && scenes.Length > 0) CurrentPhaseScene = ResolveDefaultPhaseScene();
        }
    }
}
