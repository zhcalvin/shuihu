namespace Shuihu.Core.Input
{
    public enum Motion
    {
        None,
        Forward,
        Back,
        Down,
        QuarterCircleForward, // 236
        QuarterCircleBack,    // 214
        DragonPunch,          // 623
    }

    /// <summary>
    /// Detects motion inputs with touch-friendly leniency (diagonals optional, DP shortcut 323).
    /// </summary>
    public static class MotionDetector
    {
        /// <summary>Max non-frozen frames a motion may take, counted back from the button press.</summary>
        public const int MotionWindow = 16;

        private sealed class Step
        {
            public readonly int[] Dirs;
            public readonly bool Optional;

            public Step(bool optional, params int[] dirs)
            {
                Dirs = dirs;
                Optional = optional;
            }

            public bool Accepts(int dir)
            {
                foreach (int d in Dirs)
                {
                    if (d == dir) return true;
                }
                return false;
            }
        }

        private static readonly Step[] Qcf = { new Step(false, 2), new Step(true, 3), new Step(false, 6) };
        private static readonly Step[] Qcb = { new Step(false, 2), new Step(true, 1), new Step(false, 4) };
        private static readonly Step[] Dp = { new Step(false, 6, 3), new Step(false, 2, 1), new Step(false, 3) };

        public static bool Detect(InputHistory history, int facing, Motion motion, int pressAge)
        {
            int dirAtPress = Numpad.FromButtons(history.At(pressAge), facing);
            switch (motion)
            {
                case Motion.None: return true;
                case Motion.Forward: return Numpad.IsForward(dirAtPress);
                case Motion.Back: return Numpad.IsBack(dirAtPress);
                case Motion.Down: return Numpad.IsDown(dirAtPress);
                case Motion.QuarterCircleForward: return MatchSequence(history, facing, Qcf, pressAge);
                case Motion.QuarterCircleBack: return MatchSequence(history, facing, Qcb, pressAge);
                case Motion.DragonPunch: return MatchSequence(history, facing, Dp, pressAge);
                default: return false;
            }
        }

        // Walks back in time from the press, consuming steps from last to first.
        private static bool MatchSequence(InputHistory history, int facing, Step[] steps, int pressAge)
        {
            int idx = steps.Length - 1;
            int effective = 0;
            for (int age = pressAge; age < history.Count && effective <= MotionWindow; age++)
            {
                int dir = Numpad.FromButtons(history.At(age), facing);
                if (steps[idx].Accepts(dir))
                {
                    idx--;
                }
                else if (steps[idx].Optional && idx > 0 && steps[idx - 1].Accepts(dir))
                {
                    idx -= 2;
                }
                if (idx < 0) return true;
                if (!history.IsFrozenAt(age)) effective++;
            }
            return false;
        }
    }
}
