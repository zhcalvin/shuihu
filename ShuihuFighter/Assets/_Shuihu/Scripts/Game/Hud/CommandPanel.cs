using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Training;
using UnityEngine;

namespace Shuihu.Game.Hud
{
    /// <summary>
    /// A character's essentials at a glance (select screen and move list): the specials, the super's
    /// KOF-style command, and a combo that cancels into it (or, for a throw super, how to land it).
    /// </summary>
    public static class CommandPanel
    {
        private const float Row = 32f;
        private static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        private static readonly Color Red = new Color(1f, 0.45f, 0.35f);
        private static readonly Color Soft = new Color(0.86f, 0.82f, 0.76f);

        /// <summary>Draws from the top of <paramref name="area"/> (1080p reference units); returns the height used.</summary>
        public static float Draw(CharacterDef def, Rect area, bool withTitle = true)
        {
            float x = area.x, y = area.y, w = area.width;
            float split = Mathf.Min(300f, w * 0.45f);
            if (withTitle)
            {
                GuiKit.Text(new Rect(x, y, w, 36f), Loc.CharacterName(def.Id) + " · " + Loc.T("guide.moves"), 28, TextAnchor.MiddleLeft, Gold);
                y += 40f;
            }
            foreach (var line in CommandGuide.Specials(def))
            {
                GuiKit.Text(new Rect(x, y, split, Row), MotionInputs.Arrows(line.Motion) + " " + MoveNotation.Buttons(line.Buttons), 24, TextAnchor.MiddleLeft, Color.white);
                GuiKit.Text(new Rect(x + split, y, w - split, Row), BaseName(line.MoveId), 24, TextAnchor.MiddleLeft, Soft, false);
                y += Row;
            }
            var super = CommandGuide.Super(def);
            if (super != null)
            {
                y += 4f;
                GuiKit.Text(new Rect(x, y, split, Row + 2f), MotionInputs.Arrows(super.Motion) + " " + MoveNotation.Button(super.Combo), 25, TextAnchor.MiddleLeft, Red);
                GuiKit.Text(new Rect(x + split, y, w - split, Row + 2f), Loc.T("guide.super") + " · " + Loc.T(super.MoveId), 25, TextAnchor.MiddleLeft, Red);
                y += Row + 4f;
            }
            y += DrawSuperRoute(def, new Rect(x, y, w, 0f));
            return y - area.y;
        }

        /// <summary>The combo into the super (names, then inputs), or the throw-super tip.</summary>
        public static float DrawSuperRoute(CharacterDef def, Rect at)
        {
            var combo = CommandGuide.SuperCombo(def.Id);
            if (combo == null)
            {
                GuiKit.Text(new Rect(at.x, at.y, at.width, Row), Loc.T("guide.throwsuper"), 22, TextAnchor.MiddleLeft, Soft, false);
                return Row;
            }
            GuiKit.Text(new Rect(at.x, at.y, at.width, Row), Loc.T("guide.combo") + "  " + Names(combo.Steps), 22, TextAnchor.MiddleLeft, Gold);
            GuiKit.Text(new Rect(at.x, at.y + Row - 2f, at.width, Row), "　　 " + Inputs(combo.Steps, def), 22, TextAnchor.MiddleLeft, Color.white, false);
            return Row * 2f;
        }

        public static string Names(IReadOnlyList<string> steps)
        {
            var names = new List<string>();
            foreach (var s in steps) names.Add(BaseName(s));
            return string.Join(" → ", names);
        }

        public static string Inputs(IReadOnlyList<string> steps, CharacterDef def)
        {
            var inputs = new List<string>();
            foreach (var s in steps) inputs.Add(MoveNotation.Step(s, def));
            return string.Join(" → ", inputs);
        }

        /// <summary>A move's name without its "·重" / "·远" strength suffix.</summary>
        private static string BaseName(string moveId)
        {
            string name = Loc.T(moveId);
            int dot = name.LastIndexOf('·');
            return dot > 0 && name.Length - dot <= 2 ? name.Substring(0, dot) : name;
        }
    }
}
