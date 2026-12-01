using UnityEngine;
using UnityEngine.UI;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// HUD atmosferico do Jardim dos Sonhos: caixa de dialogo da abertura (7 beats),
    /// cartoes poeticos/tutoriais contextuais, banner de secao, toast de checkpoint e tela de retry.
    /// </summary>
    public sealed class DreamWorldHudController : MonoBehaviour
    {
        private Canvas canvas;
        private DreamWorldOpeningView openingView;
        private GameObject dialoguePanel;
        private Text speakerText;
        private Text dialogueText;
        private Text advanceHintText;

        private GameObject toastPanel;
        private Text toastText;
        private float toastRemaining;

        private Text sectionTitleText;
        private Text modeBadgeText;
        private GameObject gameOverPanel;
        private Text gameOverTitle;

        private int lastTutorialTier = -1;
        private int lastSectionIndex = -1;

        public void EnsureBuilt()
        {
            if (canvas != null)
            {
                return;
            }

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            openingView = new DreamWorldOpeningView(transform);
            BuildTopBar(font);
            BuildDialoguePanel(font);
            BuildToastPanel(font);
            BuildGameOverPanel(font);
        }

        public void UpdateHud(DreamWorldSimulation sim, float dt)
        {
            EnsureBuilt();
            if (sim == null)
            {
                return;
            }

            if (toastRemaining > 0f)
            {
                toastRemaining = Mathf.Max(0f, toastRemaining - dt);
                toastPanel.SetActive(toastRemaining > 0f);
            }

            if (modeBadgeText != null)
            {
                modeBadgeText.text = sim.EasyMode ? "MODO FÁCIL (F2)" : "MODO NORMAL (F2)";
            }

            int secIdx = sim.SectionIndex;
            if (secIdx != lastSectionIndex && secIdx >= 0 && secIdx < sim.Layout.Sections.Count)
            {
                lastSectionIndex = secIdx;
                sectionTitleText.text = sim.Layout.Sections[secIdx].Title;
            }

            openingView.Update(sim);
            bool showGameHud = sim.Phase != DreamWorldPhase.Opening;
            sectionTitleText.gameObject.SetActive(showGameHud);
            modeBadgeText.gameObject.SetActive(showGameHud);
            UpdateOpeningDialogue(sim);
            UpdateContextualTutorials(sim);

            bool showGameOver = sim.Phase == DreamWorldPhase.GameOver || sim.Phase == DreamWorldPhase.Finished;
            gameOverPanel.SetActive(showGameOver);
            if (sim.Phase == DreamWorldPhase.GameOver)
            {
                gameOverTitle.text = "O SONHO SE DESFEZ\nPressione ESPAÇO ou R para tentar do último checkpoint";
            }
            else if (sim.Phase == DreamWorldPhase.Finished)
            {
                gameOverTitle.text = "O VENTO CESSOU...\nYuna cai nas profundezas do sonho (Capítulo 2 — Parte 3)";
            }
        }

        public void ShowToast(string message, float duration = 4.2f)
        {
            EnsureBuilt();
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            toastText.text = message;
            toastRemaining = duration;
            toastPanel.SetActive(true);
        }

        private void UpdateOpeningDialogue(DreamWorldSimulation sim)
        {
            if (sim.Phase != DreamWorldPhase.Opening || sim.Opening.Current == null || !sim.Opening.Current.HasDialogue)
            {
                dialoguePanel.SetActive(false);
                return;
            }

            DreamWorldBeat beat = sim.Opening.Current;
            dialoguePanel.SetActive(true);
            speakerText.text = beat.Speaker.ToUpperInvariant();
            dialogueText.text = beat.Text;
            advanceHintText.text = sim.Opening.CanAdvance ? "ESPAÇO para continuar" : string.Empty;
        }

        private void UpdateContextualTutorials(DreamWorldSimulation sim)
        {
            if (sim.Phase == DreamWorldPhase.Opening)
            {
                return;
            }

            if (lastTutorialTier < 0 && sim.X >= 280f)
            {
                lastTutorialTier = 0;
                ShowToast("O jardim cresceu por dentro do sono.\nUma folha podia esconder a lua.", 4.5f);
            }
            else if (lastTutorialTier < 1 && sim.X >= 410f)
            {
                lastTutorialTier = 1;
                ShowToast("Ao tocar as gramas, Yuna se agarra.\nW/S ou ▲/▼ escala; ESPAÇO salta.", 5.0f);
            }
            else if (lastTutorialTier < 2 && sim.X >= 13900f)
            {
                lastTutorialTier = 2;
                ShowToast("Suba no lombo do besouro e espere o voo.\nSalte quando o próximo apoio estiver perto.", 5.0f);
            }
        }

        private void BuildTopBar(Font font)
        {
            sectionTitleText = CreateText(
                transform,
                "SectionTitle",
                font,
                28,
                TextAnchor.UpperLeft,
                new Color(0.84f, 0.93f, 1f, 0.92f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(44f, -32f),
                new Vector2(760f, 48f));

            modeBadgeText = CreateText(
                transform,
                "ModeBadge",
                font,
                20,
                TextAnchor.UpperRight,
                new Color(0.72f, 0.86f, 0.98f, 0.85f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-44f, -34f),
                new Vector2(360f, 40f));
        }

        private void BuildDialoguePanel(Font font)
        {
            dialoguePanel = CreatePanel(
                transform,
                "OpeningDialoguePanel",
                new Color(0.05f, 0.08f, 0.16f, 0.84f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 96f),
                new Vector2(1180f, 168f));

            speakerText = CreateText(
                dialoguePanel.transform,
                "Speaker",
                font,
                24,
                TextAnchor.UpperLeft,
                new Color(0.62f, 0.86f, 1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(34f, -20f),
                new Vector2(400f, 34f));

            dialogueText = CreateText(
                dialoguePanel.transform,
                "Body",
                font,
                30,
                TextAnchor.MiddleLeft,
                new Color(0.95f, 0.97f, 1f, 1f),
                new Vector2(0f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(0f, -8f),
                new Vector2(-68f, 88f));

            advanceHintText = CreateText(
                dialoguePanel.transform,
                "AdvanceHint",
                font,
                18,
                TextAnchor.LowerRight,
                new Color(0.72f, 0.84f, 0.96f, 0.85f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-28f, 16f),
                new Vector2(340f, 28f));

            dialoguePanel.SetActive(false);
        }

        private void BuildToastPanel(Font font)
        {
            toastPanel = CreatePanel(
                transform,
                "ToastPanel",
                new Color(0.06f, 0.11f, 0.22f, 0.82f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -110f),
                new Vector2(960f, 94f));

            toastText = CreateText(
                toastPanel.transform,
                "ToastText",
                font,
                25,
                TextAnchor.MiddleCenter,
                new Color(0.90f, 0.96f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-40f, -16f));

            toastPanel.SetActive(false);
        }

        private void BuildGameOverPanel(Font font)
        {
            gameOverPanel = CreatePanel(
                transform,
                "GameOverPanel",
                new Color(0.03f, 0.05f, 0.12f, 0.88f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(980f, 220f));

            gameOverTitle = CreateText(
                gameOverPanel.transform,
                "GameOverTitle",
                font,
                32,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.96f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-48f, -32f));

            gameOverPanel.SetActive(false);
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(
                Mathf.Approximately(anchorMin.x, anchorMax.x) ? anchorMin.x : 0.5f,
                Mathf.Approximately(anchorMin.y, anchorMax.y) ? anchorMin.y : 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return text;
        }
    }
}
