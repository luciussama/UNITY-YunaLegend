using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YunaLegend.Brinquedao.Core;
using YunaLegend.Presentation;

namespace YunaLegend.Brinquedao.Runtime
{
    internal sealed class PlaygroundHud : MonoBehaviour
    {
        private Transform canvas;
        private Font font;
        private Text status;
        private Text end;
        private GameObject retry;
        private GameObject nextStage;
        private GameObject menu;
        private bool left;
        private bool right;
        private bool jump;
        public float Axis => (right ? 1f : 0f) - (left ? 1f : 0f);
        public bool MenuPressed { get; private set; }
        public bool RetryPressed { get; private set; }
        public bool NextStagePressed { get; private set; }

        public void Build(bool mobile)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("HUD", typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas = root.transform;
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            status = Label("Status", new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(332, 52), 20);
            end = Label("Resultado", new Vector2(0.5f, 0.5f), new Vector2(0, 48), new Vector2(340, 68), 26);
            end.transform.parent.gameObject.SetActive(false);
            retry = Control("Tentar de novo", new Vector2(0.5f, 0.5f), new Vector2(0, -22),
                new Vector2(220, 56), () => RetryPressed = true);
            nextStage = Control("Próxima fase", new Vector2(0.5f, 0.5f), new Vector2(0, -162),
                new Vector2(240, 56), () => NextStagePressed = true);
            menu = Control("Menu", new Vector2(0.5f, 0.5f), new Vector2(0, -92),
                new Vector2(160, 48), () => MenuPressed = true);
            retry.SetActive(false);
            nextStage.SetActive(false);
            menu.SetActive(false);
            if (!TouchControlVisibility.HasTouch)
            {
                YunaLegend.Qa.Runtime.WebQaRuntime.LogEvent("touch_controls_not_created",
                    $"scene={gameObject.scene.name};hasTouch=False");
                return;
            }
            MobileDirectionalPad.Create(canvas, direction =>
            {
                left = direction.x < 0f;
                right = direction.x > 0f;
                jump |= direction.y > 0f;
            });
            var jumpControl = Control("PULAR", Vector2.right, new Vector2(-66, 61), new Vector2(98, 75), null);
            MobileControlVisuals.StyleAction(jumpControl.GetComponent<Image>());
            MobileControlLayout.Attach(jumpControl.GetComponent<RectTransform>(), true);
            Hold(jumpControl, value => jump |= value);
        }

        public bool IsMenuPointer(Vector2 screenPosition) =>
            menu.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)menu.transform, screenPosition);

        public void SetVisible(bool visible) => canvas.gameObject.SetActive(visible);

        public bool ConsumeJump()
        {
            bool requested = jump;
            jump = false;
            return requested;
        }

        public void Present(PlaygroundRun run)
        {
            RetryPressed = false;
            NextStagePressed = false;
            bool napping = run.NapTime > 0f;
            status.transform.parent.gameObject.SetActive(!napping);
            status.text = $"Velocidade  {Mathf.RoundToInt(Mathf.Abs(run.Speed))}     ·     Vidas  {run.HitLimit - run.Hits}/{run.HitLimit}";
            status.color = run.Hits == 0 ? Color.white : run.Hits == 1
                ? new Color(1f, 0.85f, 0.54f) : new Color(1f, 0.63f, 0.68f);
            bool finished = run.Section == PlaygroundSection.Finished;
            // Standard continuous flow: victory advances straight into City_Gameplay without a "Next stage" menu.
            bool showResult = !finished && run.Lost && (run.LostToCollapse ? run.CollapseFinished : run.LoseTime >= 0.65f);
            end.transform.parent.gameObject.SetActive(showResult);
            menu.SetActive(showResult);
            retry.SetActive(showResult);
            nextStage.SetActive(false);
            if (showResult)
            {
                var endRect = (RectTransform)end.transform.parent;
                var menuRect = (RectTransform)menu.transform;
                endRect.anchoredPosition = finished ? new Vector2(0f, 220f) : new Vector2(0f, 48f);
                menuRect.anchoredPosition = finished ? new Vector2(0f, -238f) : new Vector2(0f, -92f);
                end.text = finished ? "Brincadeira completa!" : run.LostToCollapse ? "A ponte desmoronou!" : "Ops! Que cambalhota!";
            }
        }

        private Text Label(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = new Color(0.18f, 0.12f, 0.31f, 0.89f);
            var goText = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            goText.transform.SetParent(go.transform, false);
            var text = goText.GetComponent<Text>();
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private GameObject Control(string label, Vector2 anchor, Vector2 offset, Vector2 size, System.Action action)
        {
            Text text = Label(label, anchor, offset, size, 22);
            text.text = label;
            GameObject target = text.transform.parent.gameObject;
            if (action != null) target.AddComponent<Button>().onClick.AddListener(() => action());
            return target;
        }

        private static void Hold(GameObject target, System.Action<bool> set)
        {
            var events = target.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => set(true));
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => set(false));
            events.triggers.Add(down);
            events.triggers.Add(up);
        }
    }
}
