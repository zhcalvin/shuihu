using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Training
{
    /// <summary>A special move as taught: one direction, the buttons it works with (绝 / 绝+重), the light version's move.</summary>
    public sealed record SpecialLine(string MoveId, Motion Motion, IReadOnlyList<ButtonCombo> Buttons);

    /// <summary>
    /// What the game teaches about a character outside training: its specials, its super command and a
    /// combo that ends in the super (KOF-style: normal → special → super cancel). Combos come from the
    /// shipped combo trials, which tests prove playable with real inputs.
    /// </summary>
    public static class CommandGuide
    {
        /// <summary>The super's listed command (↓+绝+重), not the 怒 shortcut.</summary>
        public static CommandSpec Super(CharacterDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            foreach (var c in def.Commands)
            {
                if (!c.Shortcut && def.Move(c.MoveId).Kind == MoveKind.Super) return c;
            }
            return null;
        }

        /// <summary>One line per special direction, in move-list order (lightest first).</summary>
        public static IReadOnlyList<SpecialLine> Specials(CharacterDef def)
        {
            var order = new List<Motion>();
            var first = new Dictionary<Motion, string>();
            var buttons = new Dictionary<Motion, List<ButtonCombo>>();
            foreach (var c in MoveList.For(def))
            {
                if (MoveList.GroupOf(c, def) != 3) continue;
                if (!buttons.TryGetValue(c.Motion, out var list))
                {
                    order.Add(c.Motion);
                    first[c.Motion] = c.MoveId;
                    buttons[c.Motion] = list = new List<ButtonCombo>();
                }
                if (!list.Contains(c.Combo)) list.Add(c.Combo);
            }
            var lines = new List<SpecialLine>();
            foreach (var m in order)
            {
                buttons[m].Sort();
                lines.Add(new SpecialLine(first[m], m, buttons[m]));
            }
            return lines;
        }

        /// <summary>The first combo trial that finishes with the super, or null (a throw super can't be comboed into).</summary>
        public static ComboTrial SuperCombo(string characterId)
        {
            string super = characterId + ".super";
            foreach (var t in ComboTrials.For(characterId))
            {
                if (t.Steps[t.Steps.Count - 1] == super) return t;
            }
            return null;
        }
    }
}
