using System;

namespace Shuihu.Core.Input
{
    /// <summary>
    /// Raw (absolute) input for one frame. 轻 = Light, 重 = Heavy, 绝 = Special (specials),
    /// 怒 = Super (the super in one press).
    /// </summary>
    [Flags]
    public enum Buttons : ushort
    {
        None = 0,
        Up = 1 << 0,
        Down = 1 << 1,
        Left = 1 << 2,
        Right = 1 << 3,
        Light = 1 << 4,
        Heavy = 1 << 5,
        Special = 1 << 6,
        Super = 1 << 7,

        Directions = Up | Down | Left | Right,
        Attacks = Light | Heavy | Special | Super,
        All = Directions | Attacks,
    }

    /// <summary>
    /// Numpad notation relative to facing: 6 = forward, 4 = back, 2 = down, 8 = up, 5 = neutral.
    /// </summary>
    public static class Numpad
    {
        public static int FromButtons(Buttons b, int facing)
        {
            bool up = (b & Buttons.Up) != 0;
            bool down = (b & Buttons.Down) != 0;
            if (up && down) up = down = false; // SOCD: opposing directions cancel

            bool left = (b & Buttons.Left) != 0;
            bool right = (b & Buttons.Right) != 0;
            if (left && right) left = right = false;

            bool forward = facing >= 0 ? right : left;
            bool back = facing >= 0 ? left : right;
            int h = forward ? 1 : back ? -1 : 0;
            int v = up ? 1 : down ? -1 : 0;
            return 5 + h + v * 3;
        }

        public static Buttons ToButtons(int numpad, int facing)
        {
            if (numpad < 1 || numpad > 9) throw new ArgumentOutOfRangeException(nameof(numpad));
            int h = (numpad - 1) % 3 - 1; // -1 back, 0, 1 forward
            int v = (numpad - 1) / 3 - 1; // -1 down, 0, 1 up
            var result = Buttons.None;
            if (v > 0) result |= Buttons.Up;
            if (v < 0) result |= Buttons.Down;
            if (h != 0)
            {
                bool right = (h > 0) == (facing >= 0);
                result |= right ? Buttons.Right : Buttons.Left;
            }
            return result;
        }

        public static bool IsDown(int n) => n >= 1 && n <= 3;
        public static bool IsUp(int n) => n >= 7;
        public static bool IsBack(int n) => n == 1 || n == 4 || n == 7;
        public static bool IsForward(int n) => n == 3 || n == 6 || n == 9;
    }
}
