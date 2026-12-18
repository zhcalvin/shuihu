using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Input
{
    public sealed record CommandMatch(CommandSpec Command, int PressFrame);

    /// <summary>
    /// Finds the highest-priority command whose button press is still buffered and whose
    /// motion was performed. Commands are checked in the order the character lists them.
    /// </summary>
    public static class CommandMatcher
    {
        /// <summary>A press stays usable for this many non-frozen frames.</summary>
        public const int PressBuffer = 4;

        /// <summary>
        /// Two-button commands (绝+重) may be pressed this many frames apart. A move started by the
        /// first button in that time is upgraded (see FighterLogic).
        /// </summary>
        public const int ComboTolerance = 3;

        public static CommandMatch Find(
            IReadOnlyList<CommandSpec> commands,
            InputHistory history,
            int facing,
            int now,
            int lastConsumedPressFrame,
            Func<CommandSpec, bool> isAllowed)
        {
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            if (history == null) throw new ArgumentNullException(nameof(history));
            if (isAllowed == null) throw new ArgumentNullException(nameof(isAllowed));

            foreach (var command in commands)
            {
                if (!isAllowed(command)) continue;
                int pressAge = FindComboPress(history, command.Combo, now, lastConsumedPressFrame);
                if (pressAge < 0) continue;
                if (!MotionDetector.Detect(history, facing, command.Motion, pressAge)) continue;
                return new CommandMatch(command, now - pressAge);
            }
            return null;
        }

        private static int FindComboPress(InputHistory h, ButtonCombo combo, int now, int lastConsumed)
        {
            switch (combo)
            {
                case ButtonCombo.Light: return FindPress(h, Buttons.Light, now, lastConsumed);
                case ButtonCombo.Heavy: return FindPress(h, Buttons.Heavy, now, lastConsumed);
                case ButtonCombo.Special: return FindPress(h, Buttons.Special, now, lastConsumed);
                case ButtonCombo.LightHeavy: return FindPair(h, Buttons.Light, Buttons.Heavy, now, lastConsumed);
                case ButtonCombo.SpecialHeavy: return FindPair(h, Buttons.Special, Buttons.Heavy, now, lastConsumed);
                case ButtonCombo.Super: return FindPress(h, Buttons.Super, now, lastConsumed);
                default: return -1;
            }
        }

        private static int FindPair(InputHistory h, Buttons first, Buttons second, int now, int lastConsumed)
        {
            int a = FindPress(h, first, now, lastConsumed);
            int b = FindPress(h, second, now, lastConsumed);
            if (a < 0 || b < 0 || Math.Abs(a - b) > ComboTolerance) return -1;
            return Math.Min(a, b);
        }

        /// <summary>Age of the most recent unconsumed press inside the buffer, or -1.</summary>
        private static int FindPress(InputHistory h, Buttons button, int now, int lastConsumed)
        {
            int effective = 0;
            for (int age = 0; age < h.Count && effective < PressBuffer; age++)
            {
                if (now - age <= lastConsumed) return -1;
                if (h.WasPressed(age, button)) return age;
                if (!h.IsFrozenAt(age)) effective++;
            }
            return -1;
        }
    }
}
