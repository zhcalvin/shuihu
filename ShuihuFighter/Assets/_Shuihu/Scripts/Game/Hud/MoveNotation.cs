using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Game.Hud
{
    /// <summary>Human-readable command notation for the move list and trials: "→+绝", "↓+绝+重".</summary>
    public static class MoveNotation
    {
        public static string Format(CommandSpec command, CharacterDef def)
        {
            string input = Input(command.Motion, command.Combo);
            if (command.IsFollowUp) return Loc.T("notation.after", Loc.T(command.After)) + " " + input;
            return command.Context == CommandContext.Air ? Loc.T("notation.air") + " " + input : input;
        }

        /// <summary>Notation of the listed command for <paramref name="moveId"/>, or "" if none.</summary>
        public static string ForMove(string moveId, CharacterDef def)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId == moveId) return Format(c, def);
            }
            return string.Empty;
        }

        /// <summary>A direction (if any) and buttons joined with "+", e.g. "→+绝+重" or "绝".</summary>
        public static string Input(Motion motion, ButtonCombo combo)
        {
            string arrow = MotionInputs.Arrows(motion);
            return arrow.Length == 0 ? Button(combo) : arrow + "+" + Button(combo);
        }

        /// <summary>A combo step's input: "→+绝", or just the button for a follow-up.</summary>
        public static string Step(string moveId, CharacterDef def)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId != moveId) continue;
                return c.IsFollowUp ? Button(c.Combo) : Input(c.Motion, c.Combo);
            }
            return string.Empty;
        }

        /// <summary>"→+绝 / →+绝+重" for a special that works with either strength.</summary>
        public static string Inputs(Motion motion, IReadOnlyList<ButtonCombo> combos)
        {
            var parts = new List<string>();
            foreach (var c in combos) parts.Add(Input(motion, c));
            return string.Join(" / ", parts);
        }

        public static string Button(ButtonCombo combo)
        {
            switch (combo)
            {
                case ButtonCombo.Light: return Loc.T("touch.light");
                case ButtonCombo.Heavy: return Loc.T("touch.heavy");
                case ButtonCombo.Special: return Loc.T("touch.special");
                case ButtonCombo.LightHeavy: return Loc.T("touch.light") + "+" + Loc.T("touch.heavy");
                case ButtonCombo.Super: return Loc.T("touch.super");
                default: return Loc.T("touch.special") + "+" + Loc.T("touch.heavy");
            }
        }
    }
}
