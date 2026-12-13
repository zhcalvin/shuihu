namespace Shuihu.Core.Input
{
    /// <summary>
    /// The textbook direction sequence of each motion (numpad notation, facing right): what the CPU
    /// types, what tests play, and what the move list draws as arrows.
    /// </summary>
    public static class MotionInputs
    {
        public static int[] Directions(Motion motion)
        {
            switch (motion)
            {
                case Motion.Forward: return new[] { 6 };
                case Motion.Back: return new[] { 4 };
                case Motion.Down: return new[] { 2 };
                case Motion.QuarterCircleForward: return new[] { 2, 3, 6 };
                case Motion.QuarterCircleBack: return new[] { 2, 1, 4 };
                case Motion.DragonPunch: return new[] { 6, 2, 3 };
                case Motion.DoubleQuarterCircleForward: return new[] { 2, 3, 6, 2, 3, 6 };
                case Motion.DoubleQuarterCircleBack: return new[] { 2, 1, 4, 2, 1, 4 };
                case Motion.HalfCircleForward: return new[] { 4, 1, 2, 3, 6 };
                case Motion.HalfCircleBack: return new[] { 6, 3, 2, 1, 4 };
                default: return new int[0];
            }
        }

        /// <summary>A numpad direction as an arrow (5 = none).</summary>
        public static string Arrow(int numpad)
        {
            switch (numpad)
            {
                case 1: return "↙";
                case 2: return "↓";
                case 3: return "↘";
                case 4: return "←";
                case 6: return "→";
                case 7: return "↖";
                case 8: return "↑";
                case 9: return "↗";
                default: return "";
            }
        }

        /// <summary>The motion as arrows, e.g. ↓↘→↓↘→ (empty for no motion).</summary>
        public static string Arrows(Motion motion)
        {
            var sb = new System.Text.StringBuilder();
            foreach (int d in Directions(motion)) sb.Append(Arrow(d));
            return sb.ToString();
        }
    }
}
