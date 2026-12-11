using System.Collections.Generic;
using Shuihu.Core.AI;
using Shuihu.Core.Sim;
using Shuihu.Game.Hud;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>What a selector screen reported this frame: a clicked row, or an arrow nudge on a row.</summary>
    public readonly struct MenuClick
    {
        public readonly int Row;
        public readonly int Delta;

        public MenuClick(int row, int delta)
        {
            Row = row;
            Delta = delta;
        }

        public static MenuClick None => new MenuClick(-1, 0);
        public bool Any => Row >= 0;
    }

    /// <summary>Title, versus setup and versus result screens (drawing + mouse; keys live in the director).</summary>
    public static class MenuScreens
    {
        private const float ItemW = 620f;
        private const float ItemH = 78f;
        private const float ItemGap = 92f;
        private const float LogoHeight = 290f;
        private static Texture2D _logo;
        private static bool _logoLoaded;

        /// <summary>Game logo (Resources/Branding/logo.png); null falls back to the text title.</summary>
        private static Texture2D Logo
        {
            get
            {
                if (_logoLoaded) return _logo;
                _logoLoaded = true;
                _logo = Resources.Load<Texture2D>("Branding/logo");
                return _logo;
            }
        }

        /// <summary>Returns the clicked item index, or -1.</summary>
        public static int Title(int cursor, IReadOnlyList<string> items, string record)
        {
            float w = MenuUi.Width;
            MenuUi.Dim(0.35f);
            var logo = Logo;
            if (logo != null)
            {
                float lw = LogoHeight * logo.width / logo.height;
                GUI.DrawTexture(GuiKit.S(new Rect((w - lw) / 2f, 12f, lw, LogoHeight)), logo, ScaleMode.ScaleToFit);
                MenuUi.Title(Loc.T("game.subtitle"), 300f, 36, MenuUi.Paper);
            }
            else
            {
                MenuUi.Title(Loc.T("game.title"), 110f, 104, MenuUi.Gold);
                MenuUi.Title(Loc.T("game.subtitle"), 262f, 40, MenuUi.Paper);
            }
            int clicked = -1;
            float x = (w - ItemW) / 2f;
            for (int i = 0; i < items.Count; i++)
            {
                if (MenuUi.Item(new Rect(x, 380f + i * ItemGap, ItemW, ItemH), items[i], i == cursor)) clicked = i;
            }
            if (record != null) MenuUi.Title(record, 380f + items.Count * ItemGap + 20f, 30, MenuUi.Gold);
            Hint();
            return clicked;
        }

        /// <summary>Rows: 0 your fighter, 1 opponent, 2 difficulty, 3 start, 4 back.</summary>
        public static MenuClick VersusSetup(int cursor, string you, string cpu, AiDifficulty difficulty)
        {
            float w = MenuUi.Width;
            MenuUi.Dim(0.55f);
            MenuUi.Title(Loc.T("setup.title"), 120f, 80, MenuUi.Gold);
            float rowW = 860f;
            float x = (w - rowW) / 2f;
            var result = MenuClick.None;
            int d;
            if ((d = MenuUi.Selector(new Rect(x, 300f, rowW, 86f), Loc.T("setup.player"), you, cursor == 0)) != 0) result = new MenuClick(0, d);
            if ((d = MenuUi.Selector(new Rect(x, 400f, rowW, 86f), Loc.T("setup.cpu"), cpu, cursor == 1)) != 0) result = new MenuClick(1, d);
            if ((d = MenuUi.Selector(new Rect(x, 500f, rowW, 86f), Loc.T("setup.difficulty"), Loc.T("diff." + difficulty), cursor == 2)) != 0)
                result = new MenuClick(2, d);
            MenuUi.Title(Loc.T("diff.desc." + difficulty) + "   " + MenuUi.Stars(CpuProfiles.LevelOf(difficulty), CpuProfiles.MaxLevel), 596f, 30, MenuUi.Muted);
            float bx = (w - ItemW) / 2f;
            if (MenuUi.Item(new Rect(bx, 690f, ItemW, ItemH), Loc.T("setup.start"), cursor == 3, 46)) result = new MenuClick(3, 0);
            if (MenuUi.Item(new Rect(bx, 690f + ItemGap, ItemW, ItemH), Loc.T("setup.back"), cursor == 4)) result = new MenuClick(4, 0);
            Hint();
            return result;
        }

        /// <summary>Rows: 0 rematch, 1 main menu. Returns the clicked row, or -1.</summary>
        public static int VersusResult(int cursor, MatchState s)
        {
            float w = MenuUi.Width;
            MenuUi.Dim(0.5f);
            bool draw = s.Winner == MatchState.DrawResult;
            bool won = s.Winner == 0;
            string headline = Loc.T(draw ? "result.draw" : won ? "result.win" : "result.lose");
            MenuUi.Title(headline, 170f, 130, won ? MenuUi.Gold : draw ? MenuUi.Paper : MenuUi.Vermilion);
            string names = Loc.CharacterName(s.P1.CharacterId) + "  vs  " + Loc.CharacterName(s.P2.CharacterId, s.P1.CharacterId == s.P2.CharacterId);
            MenuUi.Title(names, 360f, 44, MenuUi.Paper);
            MenuUi.Title(Loc.T("result.rounds", s.P1Wins, s.P2Wins), 430f, 40, MenuUi.Muted);
            float x = (w - ItemW) / 2f;
            int clicked = -1;
            if (MenuUi.Item(new Rect(x, 600f, ItemW, ItemH), Loc.T("result.rematch"), cursor == 0)) clicked = 0;
            if (MenuUi.Item(new Rect(x, 600f + ItemGap, ItemW, ItemH), Loc.T("menu.backtomenu"), cursor == 1)) clicked = 1;
            Hint();
            return clicked;
        }

        public static void Hint() => MenuUi.Title(Loc.T("menu.hint"), 1010f, 24, MenuUi.Muted);
    }
}
