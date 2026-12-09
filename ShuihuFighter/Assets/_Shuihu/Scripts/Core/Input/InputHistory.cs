using System;

namespace Shuihu.Core.Input
{
    /// <summary>
    /// Immutable ring of recent inputs, newest first (age 0 = this frame). Frames recorded during
    /// hitstop/super-freeze are flagged as frozen so buffers can stretch across them: players
    /// input their cancel during the hit pause, exactly like in modern fighting games.
    /// </summary>
    public sealed class InputHistory
    {
        public const int Capacity = 40;

        public static readonly InputHistory Empty = new InputHistory(new Buttons[Capacity], new bool[Capacity], 0);

        private readonly Buttons[] _buttons;
        private readonly bool[] _frozen;

        private InputHistory(Buttons[] buttons, bool[] frozen, int count)
        {
            _buttons = buttons;
            _frozen = frozen;
            Count = count;
        }

        public int Count { get; }

        public Buttons Latest => At(0);

        public InputHistory Push(Buttons buttons, bool frozen)
        {
            var nextButtons = new Buttons[Capacity];
            var nextFrozen = new bool[Capacity];
            nextButtons[0] = buttons;
            nextFrozen[0] = frozen;
            Array.Copy(_buttons, 0, nextButtons, 1, Capacity - 1);
            Array.Copy(_frozen, 0, nextFrozen, 1, Capacity - 1);
            return new InputHistory(nextButtons, nextFrozen, Math.Min(Count + 1, Capacity));
        }

        public Buttons At(int age) => age >= 0 && age < Count ? _buttons[age] : Buttons.None;

        public bool IsFrozenAt(int age) => age >= 0 && age < Count && _frozen[age];

        /// <summary>True when <paramref name="button"/> went from released to held at this age.</summary>
        public bool WasPressed(int age, Buttons button) =>
            (At(age) & button) != 0 && (At(age + 1) & button) == 0;
    }
}
