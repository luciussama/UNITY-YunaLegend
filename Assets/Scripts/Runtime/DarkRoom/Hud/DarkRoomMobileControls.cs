using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YunaLegend.Presentation;

namespace YunaLegend.DarkRoom
{
    /// <summary>Touch jump adapter for the automatic runner; route direction stays owned by progression.</summary>
    public sealed class DarkRoomMobileControls : MonoBehaviour
    {
        private Canvas canvas;
        private MobileDirectionalPad pad;
        private bool held;
        private bool queued;
        private bool gameplayVisible;

        public void SetGameplayVisible(bool visible)
        {
            gameplayVisible = visible;
        }
        public bool Held => held || (pad != null && pad.Direction.y > 0f);

        public bool ConsumeJump()
        {
            bool result = queued || (pad != null && pad.ConsumeJumpPressed());
            queued = false;
            return result;
        }

        private void Awake()
        {
            var root = new GameObject("DarkRoom_MobileControls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            pad = MobileDirectionalPad.Create(root.transform, null);
            var action = new GameObject("Jump", typeof(RectTransform), typeof(Image), typeof(MobileHoldButton));
            action.transform.SetParent(root.transform, false);
            var image = action.GetComponent<Image>();
            MobileControlVisuals.StyleAction(image);
            MobileControlLayout.Attach(action.GetComponent<RectTransform>(), true);
            var button = action.GetComponent<MobileHoldButton>();
            button.targetGraphic = image;
            HudTheme.Button(button);
            MobileControlVisuals.StyleAction(image);
            button.HeldChanged = value =>
            {
                queued |= value && !held;
                held = value;
            };
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(action.transform, false);
            var text = label.GetComponent<Text>();
            text.font = HudTheme.DefaultFont;
            text.fontStyle = FontStyle.Bold;
            text.text = "PULAR";
            text.raycastTarget = false;
        }

        private void Update()
        {
            bool visible = gameplayVisible && (Application.isMobilePlatform || Touchscreen.current != null);
            if (canvas.gameObject.activeSelf != visible)
            {
                canvas.gameObject.SetActive(visible);
            }
        }
    }
}
