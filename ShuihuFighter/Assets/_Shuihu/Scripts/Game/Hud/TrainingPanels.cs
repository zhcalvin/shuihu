using Shuihu.Core.Data;
using Shuihu.Core.Training;
using Shuihu.Game.Input;
using UnityEngine;

namespace Shuihu.Game.Hud
{
    /// <summary>Command list (出招表) and combo-trial (连段挑战) overlays, drawn with OnGUI.</summary>
    public static class TrainingPanels
    {
        private const float RowH = 40f;
        private static readonly Color Ink = new Color(0.1f, 0.1f, 0.12f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color Done = new Color(0.25f, 0.8f, 0.35f);

        public static void DrawMoveList(CharacterDef def, float w)
        {
            const float rowH = 33f;
            var list = MoveList.For(def);
            var layout = MoveListLayout.For(w);
            float panelW = layout.ListW;
            float x = layout.ListX;
            float y = 140f;
            float height = 70f + (list.Count + 7) * rowH;
            float pad = MoveListLayout.Pad;
            GuiKit.Fill(GuiKit.S(new Rect(x - pad, y - pad, panelW + 2f * pad, height)), new Color(0f, 0f, 0f, 0.72f));

            GuiKit.Text(new Rect(x, y, panelW, 50f), Loc.CharacterName(def.Id) + " · " + Loc.T("hud.movelist"), 38, TextAnchor.MiddleLeft, Gold);
            if (TouchUi.KeyboardHints) GuiKit.Text(new Rect(x, y, panelW, 50f), Loc.T("hud.movelist.close"), 24, TextAnchor.MiddleRight, Color.gray, false);
            y += 52f;
            GuiKit.Text(new Rect(x, y, panelW, rowH), Loc.T("hud.system"), 23, TextAnchor.MiddleLeft, Color.white, false);
            y += rowH;

            int group = -1;
            foreach (var c in list)
            {
                int g = MoveList.GroupOf(c, def);
                if (g != group)
                {
                    group = g;
                    y += 4f;
                    GuiKit.Text(new Rect(x, y, panelW, rowH), Loc.T("hud.movegroup." + g), 23, TextAnchor.MiddleLeft, Gold);
                    y += rowH;
                }
                float nameW = layout.NameW;
                GuiKit.Text(new Rect(x + 20f, y, nameW, rowH), Loc.T(c.MoveId), 23, TextAnchor.MiddleLeft, Color.white, false);
                GuiKit.Text(new Rect(x + 20f + nameW, y, panelW - 20f - nameW, rowH), MoveNotation.Format(c, def), 23, TextAnchor.MiddleLeft, Color.white, false);
                y += rowH;
            }
            DrawCombos(def, layout.CombosX, 140f, layout.CombosW);
        }

        /// <summary>Beside the move list: every combo trial (all proven playable) and how super cancels work.</summary>
        private static void DrawCombos(CharacterDef def, float x, float y, float panelW)
        {
            var trials = ComboTrials.For(def.Id);
            float height = 110f + trials.Count * 66f + 40f;
            GuiKit.Fill(GuiKit.S(new Rect(x - 20f, y - 20f, panelW + 40f, height)), new Color(0f, 0f, 0f, 0.72f));
            GuiKit.Text(new Rect(x, y, panelW, 50f), Loc.T("hud.combos"), 38, TextAnchor.MiddleLeft, Gold);
            y += 56f;
            foreach (var t in trials)
            {
                GuiKit.Text(new Rect(x, y, panelW, 32f), CommandPanel.Names(t.Steps), 23, TextAnchor.MiddleLeft, Gold, false);
                GuiKit.Text(new Rect(x + 24f, y + 30f, panelW - 24f, 32f), CommandPanel.Inputs(t.Steps, def), 23, TextAnchor.MiddleLeft, Color.white, false);
                y += 66f;
            }
            GuiKit.Text(new Rect(x, y + 6f, panelW, 60f), Loc.T("guide.rules"), 20, TextAnchor.UpperLeft, Color.gray, false);
        }

        public static void DrawTrial(TrialProgress progress, int index, int count, CharacterDef def)
        {
            float x = 40f;
            float y = 360f;
            float panelW = 640f;
            float height = 110f + progress.StepCount * RowH;
            GuiKit.Fill(GuiKit.S(new Rect(x - 16f, y - 12f, panelW, height)), new Color(1f, 1f, 1f, 0.35f));

            GuiKit.Text(new Rect(x, y, panelW, 46f), Loc.T("hud.trial", (index + 1) + "/" + count), 32, TextAnchor.MiddleLeft, Ink);
            y += 50f;
            for (int i = 0; i < progress.StepCount; i++)
            {
                string step = progress.Trial.Steps[i];
                bool done = progress.Completed || i < progress.Next;
                bool current = !progress.Completed && i == progress.Next;
                string mark = done ? "✓ " : current ? "▶ " : "　 ";
                var color = done ? Done : current ? new Color(0.75f, 0.35f, 0.05f) : Ink;
                string line = mark + Loc.T(step) + "   " + MoveNotation.ForMove(step, def);
                GuiKit.Text(new Rect(x, y, panelW, RowH), line, 26, TextAnchor.MiddleLeft, color, current);
                y += RowH;
            }
            string footer = progress.Completed ? Loc.T("hud.trial.done") : TouchUi.KeyboardHints ? Loc.T("hud.trial.hint") : "";
            GuiKit.Text(new Rect(x, y + 4f, panelW, RowH), footer, 24, TextAnchor.MiddleLeft, progress.Completed ? Done : Ink, progress.Completed);
        }
    }
}
