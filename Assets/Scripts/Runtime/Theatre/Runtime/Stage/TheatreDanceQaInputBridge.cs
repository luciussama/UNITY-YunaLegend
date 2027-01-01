using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using YunaLegend.Theatre.Core;

namespace YunaLegend.Theatre.Runtime
{
    /// <summary>Opt-in pilot adapter. Exercises the same Keyboard/UI input routes as the player.</summary>
    public sealed class TheatreDanceQaInputBridge : IDisposable
    {
        private readonly TheatreDanceHud hud;
        private readonly List<GameObject> pressedTargets = new List<GameObject>();
        private bool releaseKeyboard;
        public Keyboard Keyboard { get; }
        public bool UsesTouch { get; }

        public TheatreDanceQaInputBridge(TheatreDanceHud presentation, bool usesTouch)
        {
            hud = presentation;
            UsesTouch = usesTouch;
            if (!usesTouch)
            {
                Keyboard = InputSystem.AddDevice<Keyboard>("TheatreDanceQaKeyboard");
            }
        }

        public void Queue(TheatreDanceDirection directions)
        {
            if (!UsesTouch)
            {
                if (directions != TheatreDanceDirection.None)
                {
                    var keys = new List<Key>();
                    if ((directions & TheatreDanceDirection.Left) != 0)
                    {
                        keys.Add(Key.A);
                    }
                    if ((directions & TheatreDanceDirection.Down) != 0)
                    {
                        keys.Add(Key.S);
                    }
                    if ((directions & TheatreDanceDirection.Up) != 0)
                    {
                        keys.Add(Key.W);
                    }
                    if ((directions & TheatreDanceDirection.Right) != 0)
                    {
                        keys.Add(Key.D);
                    }
                    InputSystem.QueueStateEvent(Keyboard, new KeyboardState(keys.ToArray()));
                    releaseKeyboard = true;
                }
                else if (releaseKeyboard)
                {
                    InputSystem.QueueStateEvent(Keyboard, new KeyboardState());
                    releaseKeyboard = false;
                }
                return;
            }

            foreach (GameObject target in pressedTargets)
            {
                ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerUpHandler);
            }
            pressedTargets.Clear();
            for (int bit = 1; bit <= 8; bit <<= 1)
            {
                if (((int)directions & bit) == 0)
                {
                    continue;
                }
                GameObject target = hud.FixedCue((TheatreDanceDirection)bit).transform.parent.gameObject;
                var pointer = new PointerEventData(EventSystem.current)
                {
                    pointerId = 10 + bit,
                    button = PointerEventData.InputButton.Left,
                    position = RectTransformUtility.WorldToScreenPoint(null, target.transform.position)
                };
                ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
                pressedTargets.Add(target);
            }
        }

        public void Dispose()
        {
            if (Keyboard != null && Keyboard.added)
            {
                InputSystem.RemoveDevice(Keyboard);
            }
        }
    }
}
