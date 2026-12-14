using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Game.Hud;
using Shuihu.Game.Input;
using Shuihu.Game.View;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    public enum SelectClickKind { None, Pick, Difficulty, Stage, Start, Back }

    /// <summary>What the select screen reported this frame (mouse / touch).</summary>
    public readonly struct SelectClick
    {
        public readonly SelectClickKind Kind;
        /// <summary>Portrait index for Pick, -1 / +1 for Difficulty and Stage.</summary>
        public readonly int Value;

        public SelectClick(SelectClickKind kind, int value = 0)
        {
            Kind = kind;
            Value = value;
        }
    }

    /// <summary>
    /// KOF / SF-style character select (OnGUI, 1080p reference units): a portrait grid in the
    /// middle with a red 1P cursor and a blue CPU cursor, and each side's pick standing full-length
    /// on its side of the screen with name, nickname and fighting style. The cursor being chosen
    /// pulses. Once both are picked, the stage and difficulty rows and the start button appear; the
    /// stage on the select screen's background is the one chosen. Drawing and taps only; keys live in
    /// the director.
    /// </summary>
    public static class SelectScreen
    {
        public const int Columns = 3;
        public const float TileW = 210f;
        public const float TileH = 256f;
        public const float TileGap = 16f;
        public const float GridTop = 150f;
        public const float StartButtonY = 922f;
        private const float ButtonW = 460f;
        private const float ButtonH = 72f;
        private const float RowH = 60f;
        private const float StageRowY = 748f;
        private const float DifficultyRowY = 818f;
        private const float DescriptionY = 884f;
        private const float GuideHeight = 256f;
        /// <summary>Lighter dim once both fighters are picked, so the chosen stage shows behind.</summary>
        private const float ReadyDim = 0.62f;
        private const float PickDim = 0.88f;
        private const float FigureAspect = 0.625f;
        private const float FloorY = 1000f;
        private const float MaxFigureW = 560f;
        private const float MinFigureW = 240f;

        public static readonly Color PlayerColor = new Color(0.9f, 0.16f, 0.1f);
        public static readonly Color CpuColor = new Color(0.25f, 0.55f, 1f);
        private static readonly Color TileColor = new Color(0.1f, 0.07f, 0.06f, 0.92f);
        private static readonly Color Plate = new Color(0f, 0f, 0f, 0.55f);

        public static float GridWidth => Columns * TileW + (Columns - 1) * TileGap;

        /// <summary>Reference-space rect of portrait <paramref name="index"/> (row-major).</summary>
        public static Rect Tile(int index)
        {
            float x0 = (MenuUi.Width - GridWidth) / 2f;
            int row = index / Columns;
            int col = index % Columns;
            return new Rect(x0 + col * (TileW + TileGap), GridTop + row * (TileH + TileGap), TileW, TileH);
        }

        /// <param name="readyRow">Row with keyboard focus on the ready step: 0 stage, 1 difficulty.</param>
        public static SelectClick Draw(CharacterSelect s, AiDifficulty difficulty, bool training, string stage, int readyRow)
        {
            MenuUi.Dim(s.Step == SelectStep.Ready ? ReadyDim : PickDim);
            var result = new SelectClick(SelectClickKind.None);
            float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(FrameClock.Now * 4f));

            DrawFigure(s.PlayerId, left: true, PlayerColor, "1P");
            DrawFigure(s.OpponentId, left: false, CpuColor, training ? Loc.T("select.dummy") : "CPU");
            MenuUi.Title(Loc.T("select.title"), 36f, 60, MenuUi.Gold);

            for (int i = 0; i < s.Roster.Count; i++)
            {
                if (DrawTile(i, s.Roster[i])) result = new SelectClick(SelectClickKind.Pick, i);
            }
            float playerAlpha = s.Step == SelectStep.Player ? pulse : 1f;
            float cpuAlpha = s.Step == SelectStep.Opponent ? pulse : 1f;
            DrawCursor(Tile(s.Opponent), CpuColor, cpuAlpha, training ? Loc.T("select.dummy") : "CPU", tagRight: true, inset: s.Player == s.Opponent ? 10f : 0f);
            DrawCursor(Tile(s.Player), PlayerColor, playerAlpha, "1P", tagRight: false, inset: 0f);

            float below = Tile(s.Roster.Count - 1).yMax + 12f;
            string prompt = s.Step == SelectStep.Player ? Loc.T("select.you")
                : s.Step == SelectStep.Opponent ? Loc.T(training ? "select.dummy.pick" : "select.cpu")
                : Loc.T("select.ready");
            var promptColor = s.Step == SelectStep.Opponent ? CpuColor : s.Step == SelectStep.Player ? PlayerColor : MenuUi.Gold;
            MenuUi.Title(prompt, below, 34, promptColor);
            if (s.Step != SelectStep.Ready) DrawGuide(s.Roster[s.Active], below + 48f);

            if (s.Step == SelectStep.Ready)
            {
                var click = DrawReady(difficulty, training, stage, readyRow);
                if (click.Kind != SelectClickKind.None) result = click;
            }
            if (MenuUi.Item(new Rect(28f, 28f, 190f, 64f), "◀ " + Loc.T("setup.back"), false, 30)) result = new SelectClick(SelectClickKind.Back);
            if (TouchUi.KeyboardHints) MenuUi.Title(Loc.T("select.hint"), 1010f, 24, MenuUi.Muted);
            return result;
        }

        /// <summary>The hovered hero's specials, super command and a combo into it, under the grid.</summary>
        private static void DrawGuide(string characterId, float y)
        {
            float x = (MenuUi.Width - GridWidth) / 2f - 30f;
            float w = GridWidth + 60f;
            GuiKit.Fill(GuiKit.S(new Rect(x, y, w, GuideHeight)), Plate);
            CommandPanel.Draw(CharacterRegistry.Get(characterId), new Rect(x + 22f, y + 8f, w - 44f, GuideHeight - 16f));
        }

        private static SelectClick DrawReady(AiDifficulty difficulty, bool training, string stage, int readyRow)
        {
            var result = new SelectClick(SelectClickKind.None);
            float w = MenuUi.Width;
            float rowX = (w - GridWidth) / 2f;
            int st = MenuUi.Selector(new Rect(rowX, StageRowY, GridWidth, RowH), Loc.T("setup.stage"), Loc.T("stage." + stage), readyRow == 0);
            if (st != 0) result = new SelectClick(SelectClickKind.Stage, st);
            if (!training)
            {
                int d = MenuUi.Selector(new Rect(rowX, DifficultyRowY, GridWidth, RowH), Loc.T("setup.difficulty"), Loc.T("diff." + difficulty), readyRow == 1);
                if (d != 0) result = new SelectClick(SelectClickKind.Difficulty, d);
                MenuUi.Title(Loc.T("diff.desc." + difficulty) + "   " + MenuUi.Stars(CpuProfiles.LevelOf(difficulty), CpuProfiles.MaxLevel), DescriptionY, 22, MenuUi.Muted);
            }
            string label = Loc.T(training ? "select.training" : "setup.start");
            if (MenuUi.Item(new Rect((w - ButtonW) / 2f, StartButtonY, ButtonW, ButtonH), label, true, 46)) result = new SelectClick(SelectClickKind.Start);
            return result;
        }

        private static bool DrawTile(int index, string characterId)
        {
            var r = Tile(index);
            GuiKit.Fill(GuiKit.S(r), TileColor);
            var look = FighterLook.For(characterId);
            var glow = new Color(look.Robe.r, look.Robe.g, look.Robe.b, 0.25f);
            GuiKit.Fill(GuiKit.S(new Rect(r.x, r.y + r.height * 0.45f, r.width, r.height * 0.55f)), glow);
            var face = Portraits.Face(characterId);
            if (face != null) GuiKit.Draw(GuiKit.S(r), face, Color.white);
            var plate = new Rect(r.x, r.yMax - 44f, r.width, 44f);
            GuiKit.Fill(GuiKit.S(plate), Plate);
            MenuUi.Label(plate, Loc.CharacterName(characterId), 28, MenuUi.Paper, TextAnchor.MiddleCenter);
            return GUI.Button(GuiKit.S(r), GUIContent.none, GUIStyle.none);
        }

        private static void DrawCursor(Rect r, Color color, float alpha, string tag, bool tagRight, float inset)
        {
            const float t = 6f;
            var c = new Color(color.r, color.g, color.b, alpha);
            var box = new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f);
            GuiKit.Fill(GuiKit.S(new Rect(box.x, box.y, box.width, t)), c);
            GuiKit.Fill(GuiKit.S(new Rect(box.x, box.yMax - t, box.width, t)), c);
            GuiKit.Fill(GuiKit.S(new Rect(box.x, box.y, t, box.height)), c);
            GuiKit.Fill(GuiKit.S(new Rect(box.xMax - t, box.y, t, box.height)), c);
            var label = new Rect(tagRight ? box.xMax - 76f : box.x, box.y + t, 76f, 34f);
            GuiKit.Fill(GuiKit.S(label), c);
            MenuUi.Label(label, tag, 24, Color.white, TextAnchor.MiddleCenter);
        }

        /// <summary>The pick standing full-length on its side, facing the middle, with name and style.</summary>
        private static void DrawFigure(string characterId, bool left, Color side, string tag)
        {
            float w = MenuUi.Width;
            float figW = Mathf.Clamp((w - GridWidth) / 2f - 60f, MinFigureW, MaxFigureW);
            float figH = figW / FigureAspect;
            float x = left ? 30f : w - 30f - figW;
            var r = new Rect(x, FloorY - figH, figW, figH);
            var full = Portraits.Full(characterId);
            if (full != null)
            {
                var old = GUI.color;
                GUI.color = Color.white;
                // Art faces right; the opponent's side is mirrored to face the middle.
                GUI.DrawTextureWithTexCoords(GuiKit.S(r), full, left ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
                GUI.color = old;
            }
            var plate = new Rect(x - 10f, FloorY - 190f, figW + 20f, 180f);
            GuiKit.Fill(GuiKit.S(plate), Plate);
            GuiKit.Fill(GuiKit.S(new Rect(plate.x, plate.y, plate.width, 5f)), side);
            var anchor = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            float pad = 24f;
            var text = new Rect(plate.x + pad, plate.y, plate.width - pad * 2f, 0f);
            MenuUi.Label(new Rect(text.x, plate.y + 10f, text.width, 40f), tag + "  " + Loc.T("title." + characterId), 30, side, anchor);
            MenuUi.Label(new Rect(text.x, plate.y + 48f, text.width, 80f), Loc.CharacterName(characterId), 68, MenuUi.Gold, anchor);
            MenuUi.Label(new Rect(text.x, plate.y + 130f, text.width, 40f), Loc.T("style." + characterId), 26, MenuUi.Paper, anchor, bold: false);
        }
    }
}
