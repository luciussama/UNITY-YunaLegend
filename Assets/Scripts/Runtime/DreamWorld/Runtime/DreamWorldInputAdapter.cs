using UnityEngine;
using UnityEngine.InputSystem;
using YunaLegend.DreamWorld.Core;

namespace YunaLegend.DreamWorld.Runtime
{
    /// <summary>
    /// Leitura de teclado/controles via New Input System convertida em DreamWorldInput puro.
    /// </summary>
    public sealed class DreamWorldInputAdapter : MonoBehaviour
    {
        public bool ToggleEasyPressed { get; private set; }
        public bool RetryPressed { get; private set; }

        public DreamWorldInput Sample()
        {
            ToggleEasyPressed = false;
            RetryPressed = false;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return DreamWorldInput.None;
            }

            float move = 0f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                move -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                move += 1f;
            }

            float vertical = 0f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                vertical += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                vertical -= 1f;
            }

            bool jumpPressed = keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame;

            ToggleEasyPressed = keyboard.f2Key.wasPressedThisFrame;
            RetryPressed = keyboard.rKey.wasPressedThisFrame;

            return new DreamWorldInput(move, vertical, jumpPressed);
        }
    }
}
