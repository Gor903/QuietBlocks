using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace QuietBlocks.Game
{
    // Один активный указатель, мышь и палец обрабатываются одинаково
    public static class PointerInput
    {
        static Vector2 last;

        public static void Read(out Vector2 position, out bool held)
        {
#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                position = touch.primaryTouch.position.ReadValue();
                held = true;
                last = position;
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                position = mouse.position.ReadValue();
                held = mouse.leftButton.isPressed;
                last = position;
                return;
            }

            if (touch != null)
            {
                position = touch.primaryTouch.position.ReadValue();
                held = false;
                last = position;
                return;
            }

            position = last;
            held = false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                position = t.position;
                held = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                last = position;
                return;
            }

            position = Input.mousePosition;
            held = Input.GetMouseButton(0);
            last = position;
#else
            position = last;
            held = false;
#endif
        }

        // Системная «Назад» на Android приходит в Unity как Escape. На iOS её нет, а Escape
        // внешней клавиатуры не должен закрывать игру: правила App Store это запрещают
        public static bool BackPressed()
        {
            if (Application.platform == RuntimePlatform.IPhonePlayer) return false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}
