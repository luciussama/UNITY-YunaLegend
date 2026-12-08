using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YunaLegend.UI
{
    /// <summary>
    /// Bandeirinha no topo da tela de entrada: abre um dropdown para escolher a fase.
    /// Hoje existe apenas O Quarto Escuro; a lista e serializada para crescer sem codigo novo.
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
        private static readonly Color Gold = new Color(1f, 0.84f, 0.55f);

        public bool IsOpen => dropdownRoot != null && dropdownRoot.activeSelf;
        public int ItemCount => itemScenes != null ? itemScenes.Length : 0;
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

            return TitleScreenController.ShouldForceFirstStageOnStart()
                ? itemScenes[0]
                : itemScenes[itemScenes.Length - 1];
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
            if (EventSystem.current != null && itemButtons != null && itemButtons.Length > 0 && itemButtons[0] != null)
                EventSystem.current.SetSelectedGameObject(itemButtons[0].gameObject);
        }

        private void FitDropdownToViewport()
        {
            var rect = dropdownRoot.GetComponent<RectTransform>();
            if (rect == null) return;
            var layout = dropdownRoot.GetComponent<VerticalLayoutGroup>();
            if (layout != null && ItemCount >= 7)
            {
                layout.spacing = Mathf.Min(layout.spacing, 4f);
                layout.padding.top = Mathf.Min(layout.padding.top, 8);
                layout.padding.bottom = Mathf.Min(layout.padding.bottom, 8);
            }
            if (ItemCount >= 7 && Screen.height <= 800)
                rect.localScale = Vector3.one * 0.86f;
            else
                rect.localScale = Vector3.one;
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
                itemLabels[i].color = selected ? Gold : Cream;
                itemLabels[i].text = selected ? "• " + PhaseLabel(i) : PhaseLabel(i);
            }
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
