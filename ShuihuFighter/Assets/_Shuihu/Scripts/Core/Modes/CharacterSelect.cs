using System;
using System.Collections.Generic;

namespace Shuihu.Core.Modes
{
    /// <summary>Which side the select screen is choosing for, or Ready once both are picked.</summary>
    public enum SelectStep { Player, Opponent, Ready }

    public enum SelectOutcome { None, Start, Cancel }

    /// <summary>
    /// The KOF / SF-style select screen as an immutable state: a grid of portraits (row-major, the last
    /// row may be short) with a 1P cursor and an opponent cursor. Only the cursor of the side being
    /// chosen moves; confirming goes you → opponent → ready → start, and back undoes one step.
    /// </summary>
    public sealed record CharacterSelect
    {
        public IReadOnlyList<string> Roster { get; private init; }
        public int Columns { get; private init; }
        public SelectStep Step { get; private init; }
        public int Player { get; private init; }
        public int Opponent { get; private init; }

        public int Rows => (Roster.Count + Columns - 1) / Columns;
        public string PlayerId => Roster[Player];
        public string OpponentId => Roster[Opponent];

        /// <summary>The cursor that moves now (the opponent's on the opponent step, else yours).</summary>
        public int Active => Step == SelectStep.Opponent ? Opponent : Player;

        public static CharacterSelect Start(IReadOnlyList<string> roster, int columns, int player, int opponent)
        {
            if (roster == null || roster.Count == 0) throw new ArgumentException("The roster is empty", nameof(roster));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns), "At least one column");
            CheckIndex(roster, player, nameof(player));
            CheckIndex(roster, opponent, nameof(opponent));
            return new CharacterSelect { Roster = roster, Columns = columns, Step = SelectStep.Player, Player = player, Opponent = opponent };
        }

        /// <summary>Moves the active cursor: left/right wrap within its row, up/down wrap across rows.</summary>
        public CharacterSelect Move(int dx, int dy)
        {
            if (Step == SelectStep.Ready || (dx == 0 && dy == 0)) return this;
            int row = Active / Columns;
            int col = Active % Columns;
            if (dy != 0)
            {
                row = Wrap(row + Math.Sign(dy), Rows);
                col = Math.Min(col, RowLength(row) - 1);
            }
            if (dx != 0) col = Wrap(col + Math.Sign(dx), RowLength(row));
            return WithActive(row * Columns + col);
        }

        /// <summary>Puts the active cursor on a portrait (mouse hover).</summary>
        public CharacterSelect Point(int index)
        {
            CheckIndex(Roster, index, nameof(index));
            return Step == SelectStep.Ready ? this : WithActive(index);
        }

        public (CharacterSelect Next, SelectOutcome Outcome) Confirm()
        {
            switch (Step)
            {
                case SelectStep.Player: return (this with { Step = SelectStep.Opponent }, SelectOutcome.None);
                case SelectStep.Opponent: return (this with { Step = SelectStep.Ready }, SelectOutcome.None);
                default: return (this, SelectOutcome.Start);
            }
        }

        public (CharacterSelect Next, SelectOutcome Outcome) Back()
        {
            switch (Step)
            {
                case SelectStep.Ready: return (this with { Step = SelectStep.Opponent }, SelectOutcome.None);
                case SelectStep.Opponent: return (this with { Step = SelectStep.Player }, SelectOutcome.None);
                default: return (this, SelectOutcome.Cancel);
            }
        }

        /// <summary>
        /// A tap on a portrait: picks it for the side being chosen and moves on. Once both are picked,
        /// a tap swaps the opponent (the start button starts the fight).
        /// </summary>
        public (CharacterSelect Next, SelectOutcome Outcome) Pick(int index)
        {
            CheckIndex(Roster, index, nameof(index));
            if (Step == SelectStep.Ready) return (this with { Opponent = index }, SelectOutcome.None);
            return Point(index).Confirm();
        }

        private CharacterSelect WithActive(int index) =>
            Step == SelectStep.Opponent ? this with { Opponent = index } : this with { Player = index };

        private int RowLength(int row) => Math.Min(Columns, Roster.Count - row * Columns);

        private static int Wrap(int value, int count) => ((value % count) + count) % count;

        private static void CheckIndex(IReadOnlyList<string> roster, int index, string name)
        {
            if (index < 0 || index >= roster.Count) throw new ArgumentOutOfRangeException(name, $"{index} is not a portrait (0..{roster.Count - 1})");
        }
    }
}
