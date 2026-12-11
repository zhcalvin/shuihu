using System.Collections.Generic;
using Shuihu.Core.Input;
using UnityEngine;
#if SHUIHU_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Shuihu.Game.Input
{
    /// <summary>Keys the game listens to. Mapped to the new Input System or the legacy Input Manager.</summary>
    public enum GameKey
    {
        Up, Down, Left, Right,
        Light, Heavy, Special, SuperShortcut,
        ToggleHitboxes, CycleDummy, ToggleTouch, Restart, Pause, SwitchMode, SwapCharacters, Language,
        MoveList, NextTrial,
        Confirm, Back,
    }

    public readonly struct TouchPoint
    {
        public readonly int Id;
        public readonly Vector2 Position; // screen pixels, origin bottom-left
        public readonly bool Began;

        public TouchPoint(int id, Vector2 position, bool began)
        {
            Id = id;
            Position = position;
            Began = began;
        }
    }

    /// <summary>
    /// The only place that talks to Unity's input backends. Works whether the project uses the
    /// Input System package, the legacy Input Manager, or both.
    /// </summary>
    public static class PlatformInput
    {
        public const int MouseTouchId = 9999;

#if SHUIHU_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        private static readonly Key[][] KeyTable = BuildKeyTable();

        private static Key[][] BuildKeyTable()
        {
            var values = (GameKey[])System.Enum.GetValues(typeof(GameKey));
            var table = new Key[values.Length][];
            foreach (var v in values) table[(int)v] = KeysFor(v);
            return table;
        }

        private static Key[] KeysFor(GameKey k)
        {
            switch (k)
            {
                case GameKey.Up: return new[] { Key.W, Key.UpArrow };
                case GameKey.Down: return new[] { Key.S, Key.DownArrow };
                case GameKey.Left: return new[] { Key.A, Key.LeftArrow };
                case GameKey.Right: return new[] { Key.D, Key.RightArrow };
                case GameKey.Light: return new[] { Key.J };
                case GameKey.Heavy: return new[] { Key.K };
                case GameKey.Special: return new[] { Key.L };
                case GameKey.SuperShortcut: return new[] { Key.I };
                case GameKey.ToggleHitboxes: return new[] { Key.F1 };
                case GameKey.CycleDummy: return new[] { Key.F2 };
                case GameKey.ToggleTouch: return new[] { Key.F3 };
                case GameKey.Restart: return new[] { Key.R };
                case GameKey.Pause: return new[] { Key.Escape, Key.P };
                case GameKey.SwitchMode: return new[] { Key.Tab };
                case GameKey.SwapCharacters: return new[] { Key.C };
                case GameKey.Language: return new[] { Key.F4 };
                case GameKey.MoveList: return new[] { Key.F5 };
                case GameKey.NextTrial: return new[] { Key.T };
                case GameKey.Confirm: return new[] { Key.Enter, Key.Space, Key.J, Key.NumpadEnter };
                case GameKey.Back: return new[] { Key.Escape, Key.Backspace, Key.K };
                default: return new Key[0];
            }
        }

        public static bool IsHeld(GameKey key)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var k in KeyTable[(int)key]) if (kb[k].isPressed) return true;
            return false;
        }

        public static bool WasPressed(GameKey key)
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            foreach (var k in KeyTable[(int)key]) if (kb[k].wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>Layout: □/X = 轻, △/Y = 重, ×/A = 绝, R1/RB = 怒 (绝+重).</summary>
        public static Buttons ReadGamepad()
        {
            var pad = Gamepad.current;
            if (pad == null) return Buttons.None;
            var b = Buttons.None;
            Vector2 stick = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
            const float dead = 0.45f;
            if (stick.y > dead) b |= Buttons.Up;
            if (stick.y < -dead) b |= Buttons.Down;
            if (stick.x < -dead) b |= Buttons.Left;
            if (stick.x > dead) b |= Buttons.Right;
            if (pad.buttonWest.isPressed) b |= Buttons.Light;
            if (pad.buttonNorth.isPressed) b |= Buttons.Heavy;
            if (pad.buttonSouth.isPressed) b |= Buttons.Special;
            if (pad.rightShoulder.isPressed) b |= Buttons.Special | Buttons.Heavy;
            return b;
        }

        public static void ReadTouches(List<TouchPoint> into, bool mouseAsTouch)
        {
            into.Clear();
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var t in screen.touches)
                {
                    if (!t.press.isPressed) continue;
                    into.Add(new TouchPoint(t.touchId.ReadValue(), t.position.ReadValue(), t.press.wasPressedThisFrame));
                }
            }
            var mouse = Mouse.current;
            if (mouseAsTouch && into.Count == 0 && mouse != null && mouse.leftButton.isPressed)
            {
                into.Add(new TouchPoint(MouseTouchId, mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame));
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        private static readonly KeyCode[][] KeyTable = BuildKeyTable();

        private static KeyCode[][] BuildKeyTable()
        {
            var values = (GameKey[])System.Enum.GetValues(typeof(GameKey));
            var table = new KeyCode[values.Length][];
            foreach (var v in values) table[(int)v] = KeysFor(v);
            return table;
        }

        private static KeyCode[] KeysFor(GameKey k)
        {
            switch (k)
            {
                case GameKey.Up: return new[] { KeyCode.W, KeyCode.UpArrow };
                case GameKey.Down: return new[] { KeyCode.S, KeyCode.DownArrow };
                case GameKey.Left: return new[] { KeyCode.A, KeyCode.LeftArrow };
                case GameKey.Right: return new[] { KeyCode.D, KeyCode.RightArrow };
                case GameKey.Light: return new[] { KeyCode.J };
                case GameKey.Heavy: return new[] { KeyCode.K };
                case GameKey.Special: return new[] { KeyCode.L };
                case GameKey.SuperShortcut: return new[] { KeyCode.I };
                case GameKey.ToggleHitboxes: return new[] { KeyCode.F1 };
                case GameKey.CycleDummy: return new[] { KeyCode.F2 };
                case GameKey.ToggleTouch: return new[] { KeyCode.F3 };
                case GameKey.Restart: return new[] { KeyCode.R };
                case GameKey.Pause: return new[] { KeyCode.Escape, KeyCode.P };
                case GameKey.SwitchMode: return new[] { KeyCode.Tab };
                case GameKey.SwapCharacters: return new[] { KeyCode.C };
                case GameKey.Language: return new[] { KeyCode.F4 };
                case GameKey.MoveList: return new[] { KeyCode.F5 };
                case GameKey.NextTrial: return new[] { KeyCode.T };
                case GameKey.Confirm: return new[] { KeyCode.Return, KeyCode.Space, KeyCode.J, KeyCode.KeypadEnter };
                case GameKey.Back: return new[] { KeyCode.Escape, KeyCode.Backspace, KeyCode.K };
                default: return new KeyCode[0];
            }
        }

        public static bool IsHeld(GameKey key)
        {
            foreach (var k in KeyTable[(int)key]) if (UnityEngine.Input.GetKey(k)) return true;
            return false;
        }

        public static bool WasPressed(GameKey key)
        {
            foreach (var k in KeyTable[(int)key]) if (UnityEngine.Input.GetKeyDown(k)) return true;
            return false;
        }

        /// <summary>Gamepads need the Input System package; the legacy backend supports keyboard and touch.</summary>
        public static Buttons ReadGamepad() => Buttons.None;

        public static void ReadTouches(List<TouchPoint> into, bool mouseAsTouch)
        {
            into.Clear();
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var t = UnityEngine.Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                into.Add(new TouchPoint(t.fingerId, t.position, t.phase == TouchPhase.Began));
            }
            if (mouseAsTouch && into.Count == 0 && UnityEngine.Input.GetMouseButton(0))
            {
                into.Add(new TouchPoint(MouseTouchId, UnityEngine.Input.mousePosition, UnityEngine.Input.GetMouseButtonDown(0)));
            }
        }
#else
        public static bool IsHeld(GameKey key) => false;
        public static bool WasPressed(GameKey key) => false;
        public static Buttons ReadGamepad() => Buttons.None;
        public static void ReadTouches(List<TouchPoint> into, bool mouseAsTouch) => into.Clear();
#endif
    }
}
