using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Game.Hud
{
    /// <summary>Human-readable command notation for the move list and trials (arrows + localized buttons).</summary>
    public static class MoveNotation
    {
        public static string Format(CommandSpec command, CharacterDef def)
        {
            string input = Arrows(command.Motion) + Button(command.Combo);
            if (command.IsFollowUp) return Loc.T("notation.after", Loc.T(command.After)) + " " + input;
            return command.Context == CommandContext.Air ? Loc.T("notation.air") + " " + input : input;
        }

        /// <summary>Notation of the classic command for <paramref name="moveId"/>, or "" if none.</summary>
        public static string ForMove(string moveId, CharacterDef def)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId == moveId) return Format(c, def);
            }
            return string.Empty;
        }

        public static string Arrows(Motion motion)
        {
            string arrows = MotionInputs.Arrows(motion);
            return arrows.Length == 0 ? string.Empty : arrows + " ";
        }

        /// <summary>A combo step's input, compact: "↓↘→轻", or just the button for a follow-up.</summary>
        public static string Step(string moveId, CharacterDef def)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId != moveId) continue;
                return c.IsFollowUp ? Button(c.Combo) : MotionInputs.Arrows(c.Motion) + Button(c.Combo);
            }
            return string.Empty;
        }

        /// <summary>"轻/重" for a special that works with either button.</summary>
        public static string Buttons(IReadOnlyList<ButtonCombo> combos)
        {
            var parts = new List<string>();
            foreach (var c in combos) parts.Add(Button(c));
            return string.Join("/", parts);
        }

        public static string Button(ButtonCombo combo)
        {
            switch (combo)
            {
                case ButtonCombo.Light: return Loc.T("touch.light");
                case ButtonCombo.Heavy: return Loc.T("touch.heavy");
                case ButtonCombo.Special: return Loc.T("touch.special");
                case ButtonCombo.LightHeavy: return Loc.T("touch.light") + "+" + Loc.T("touch.heavy");
                default: return Loc.T("touch.special") + "+" + Loc.T("touch.heavy");
            }
        }
    }
}
