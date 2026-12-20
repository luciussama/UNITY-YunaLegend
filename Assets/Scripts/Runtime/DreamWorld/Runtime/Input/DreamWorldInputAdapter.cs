using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.DreamWorld.Core;
using YunaLegend.Presentation;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Leitura de teclado + controles multitouch mobile via New Input System convertida em DreamWorldInput puro.
    /// Segurar direcoes horizontais/verticais enquanto toca PULAR nunca cancela o movimento (PADRAO-UNIFICADO §4.2).
    /// </summary>
    public sealed class DreamWorldInputAdapter : MonoBehaviour
    {
        private bool touchLeft;
        private bool touchRight;
        private bool touchUp;
        private bool touchDown;
        private Vector2 touchDpadAxis;
        private bool touchJumpQueued;
        private string advanceContext;
        private string confirmContext;
        private bool blockGameplayJump;

        public bool ToggleEasyPressed { get; private set; }
        public bool RetryPressed { get; private set; }

        public void SetTouchLeft(bool held) => touchLeft = held;
        public void SetTouchRight(bool held) => touchRight = held;
        public void SetTouchUp(bool held) => touchUp = held;
        public void SetTouchDown(bool held) => touchDown = held;
        public void SetTouchAxis(Vector2 axis) => touchDpadAxis = axis;
        public void TriggerTouchJump() => touchJumpQueued = true;
        public void TriggerTouchAdvance()
        {
            if (!string.IsNullOrEmpty(advanceContext))
            {
                NarrativeCommandInput.RequestAdvance(advanceContext);
            }
        }

        public void TriggerTouchRetry()
        {
            if (!string.IsNullOrEmpty(confirmContext))
            {
                NarrativeCommandInput.RequestRetry(confirmContext);
            }
        }

        public void ConfigureNarrativeCommands(string dialogueContext, string retryContext, bool blockJump)
        {
            advanceContext = dialogueContext;
            confirmContext = retryContext;
            blockGameplayJump = blockJump;
        }

        public void ClearTouchState()
        {
            touchLeft = false;
            touchRight = false;
            touchUp = false;
            touchDown = false;
            touchDpadAxis = Vector2.zero;
            touchJumpQueued = false;
        }

        public DreamWorldInput Sample(bool qaAdvanceRequested = false, bool qaConfirmRequested = false)
        {
            ToggleEasyPressed = false;
            RetryPressed = false;

            float move = touchDpadAxis.x;
            float vertical = touchDpadAxis.y;
            bool jumpPressed = touchJumpQueued;
            touchJumpQueued = false;

            if (touchLeft)
            {
                move -= 1f;
            }

            if (touchRight)
            {
                move += 1f;
            }

            if (touchUp)
            {
                vertical += 1f;
            }

            if (touchDown)
            {
                vertical -= 1f;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    move -= 1f;
                }

                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    move += 1f;
                }

                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    vertical += 1f;
                }

                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    vertical -= 1f;
                }

                if (!blockGameplayJump && (keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame))
                {
                    jumpPressed = true;
                }

                ToggleEasyPressed = keyboard.f2Key.wasPressedThisFrame;

            }

            bool advance = !string.IsNullOrEmpty(advanceContext) && NarrativeCommandInput.Advance(advanceContext, qaAdvanceRequested);
            RetryPressed = !string.IsNullOrEmpty(confirmContext) && NarrativeCommandInput.Retry(confirmContext, qaConfirmRequested);
            bool touchPrecision = touchDpadAxis != Vector2.zero || touchLeft || touchRight || touchUp || touchDown;
            return new DreamWorldInput(
                Mathf.Clamp(move, -1f, 1f),
                Mathf.Clamp(vertical, -1f, 1f),
                jumpPressed && !blockGameplayJump && !NarrativeCommandInput.ConsumedThisFrame,
                advance,
                RetryPressed,
                touchPrecision);
        }
    }
}
