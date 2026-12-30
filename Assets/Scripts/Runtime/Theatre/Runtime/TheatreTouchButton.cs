using UnityEngine;
using UnityEngine.EventSystems;

namespace YunaLegend.Theatre.Runtime
{
    public sealed class TheatreTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Kind
        {
            MoveLeft,
            MoveRight,
            Jump
        }

        [SerializeField] private TheatrePlayerController player;
        [SerializeField] private Kind kind;

        private bool isPressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;

            if (player == null)
            {
                return;
            }

            switch (kind)
            {
                case Kind.MoveLeft:
                    player.SetMoveInput(-1f);
                    break;
                case Kind.MoveRight:
                    player.SetMoveInput(1f);
                    break;
                case Kind.Jump:
                    player.PressJump();
                    break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseIfMove();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ReleaseIfMove();
        }

        private void ReleaseIfMove()
        {
            if (!isPressed)
            {
                return;
            }

            isPressed = false;

            if (player != null && kind != Kind.Jump)
            {
                player.SetMoveInput(0f);
            }
        }
    }
}
