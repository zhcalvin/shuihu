using Shuihu.Core.Data;
using Shuihu.Core.Modes;
using Shuihu.Game.Hud;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>The 十八碗 screens: stage card, stage clear tally, final results. Return the clicked row or -1.</summary>
    public static class ChallengeScreens
    {
        private const float ItemW = 560f;
        private const float ItemH = 76f;

        private static int PlayerMax => CharacterRegistry.Get(ChallengeRules.PlayerId).MaxHealth;

        /// <summary>Before each stage. Rows: 0 fight, 1 main menu.</summary>
        public static int StageCard(int cursor, ChallengeRun run)
        {
            float w = MenuUi.Width;
            var stage = ChallengeRules.StageFor(run.Stage);
            MenuUi.Dim(0.55f);
            if (run.Stage == 1)
            {
                MenuUi.Title(Loc.T("menu.challenge"), 70f, 70, MenuUi.Gold);
                MenuUi.Title(Loc.T("ch.lore"), 175f, 34, MenuUi.Paper);
                MenuUi.Title(Loc.T("ch.rules"), 225f, 26, MenuUi.Muted);
            }
            var panel = new Rect((w - 900f) / 2f, 290f, 900f, 430f);
            MenuUi.Panel(panel);
            MenuUi.Title(Loc.T("ch.stage", run.Stage) + "  /  " + ChallengeRules.StageCount, 310f, 76, MenuUi.Gold);
            float x = panel.x + 60f;
            float cw = panel.width - 120f;
            MenuUi.Label(new Rect(x, 420f, cw, 50f), Loc.T("ch.opponent", Loc.CharacterName(stage.OpponentId, stage.OpponentId == ChallengeRules.PlayerId)), 40, MenuUi.Paper);
            MenuUi.Label(new Rect(x, 475f, cw, 44f), Loc.T("ch.level", stage.AiLevel) + "   " + MenuUi.Stars(stage.AiLevel, 8), 32, MenuUi.Paper);
            if (stage.CpuDamagePercent > 100)
                MenuUi.Label(new Rect(x, 525f, cw, 44f), Loc.T("ch.damage", stage.CpuDamagePercent - 100), 32, MenuUi.Vermilion);
            MenuUi.Label(new Rect(x, 585f, cw, 40f), Loc.T("ch.health"), 30, MenuUi.Muted);
            MenuUi.Bar(new Rect(x, 630f, cw, 30f), run.PlayerHealth / (float)PlayerMax, new Color(0.95f, 0.78f, 0.2f));
            MenuUi.Label(new Rect(x, 670f, cw, 40f), Loc.T("ch.total", run.TotalScore), 30, MenuUi.Gold, TextAnchor.MiddleRight);
            return TwoButtons(cursor, Loc.T("ch.go"), Loc.T("menu.backtomenu"), 760f);
        }

        /// <summary>After a won stage. Rows: 0 next (or results after the last stage).</summary>
        public static int StageClear(int cursor, ChallengeRun run)
        {
            float w = MenuUi.Width;
            var last = run.Results[run.Results.Count - 1];
            var o = last.Outcome;
            var b = ChallengeRules.Breakdown(last.Stage.Number, o);
            MenuUi.Dim(0.55f);
            MenuUi.Title(Loc.T("ch.clear", last.Stage.Number), 70f, 76, MenuUi.Gold);
            var panel = new Rect((w - 820f) / 2f, 190f, 820f, 560f);
            MenuUi.Panel(panel);
            float y = 215f;
            y = Row(panel, y, Loc.T("ch.score.win"), "", b.Win);
            y = Row(panel, y, Loc.T("ch.score.health"), Mathf.RoundToInt(100f * o.HealthLeft / PlayerMax) + "%", b.Health);
            y = Row(panel, y, Loc.T("ch.score.time"), o.SecondsLeft + "s", b.Time);
            y = Row(panel, y, Loc.T("ch.score.combo"), o.MaxCombo.ToString(), b.Combo);
            if (b.Perfect > 0) y = Row(panel, y, Loc.T("ch.score.perfect"), "", b.Perfect);
            y = Row(panel, y, Loc.T("ch.score.mult", (b.MultiplierPercent / 100f).ToString("0.0")), "", -1);
            GuiKit.Fill(GuiKit.S(new Rect(panel.x + 40f, y + 6f, panel.width - 80f, 3f)), MenuUi.Gold);
            Row(panel, y + 16f, Loc.T("ch.score.stage"), "", last.Score, MenuUi.Gold);
            MenuUi.Title(RecoveryLine(o), 650f, 32, ChallengeRules.WasWounded(o) ? MenuUi.Vermilion : MenuUi.Good);
            MenuUi.Title(Loc.T("ch.total", run.TotalScore), 700f, 32, MenuUi.Paper);
            float x = (w - ItemW) / 2f;
            string next = run.Over ? Loc.T("ch.over") : Loc.T("ch.next");
            return MenuUi.Item(new Rect(x, 790f, ItemW, ItemH), next, cursor == 0) ? 0 : -1;
        }

        /// <summary>The run is over (lost or all cleared). Rows: 0 try again, 1 main menu.</summary>
        public static int Final(int cursor, ChallengeRun run, int bestStages, int bestScore, bool newRecord)
        {
            float w = MenuUi.Width;
            MenuUi.Dim(0.6f);
            MenuUi.Title(Loc.T(run.Cleared ? "ch.cleared" : "ch.over"), 60f, run.Cleared ? 64 : 84, run.Cleared ? MenuUi.Gold : MenuUi.Vermilion);
            MenuUi.Title(Loc.T("ch.reached", run.StagesCleared, ChallengeRules.StageCount) + "    " + Loc.T("ch.total", run.TotalScore), 170f, 44, MenuUi.Paper);
            if (newRecord) MenuUi.Title(Loc.T("ch.newbest"), 230f, 40, MenuUi.Gold);
            else MenuUi.Title(Loc.T("ch.best", bestStages, bestScore), 230f, 30, MenuUi.Muted);

            var panel = new Rect((w - 1100f) / 2f, 290f, 1100f, 430f);
            MenuUi.Panel(panel);
            int count = run.Results.Count;
            int first = Mathf.Max(0, count - 12);
            for (int i = first; i < count; i++)
            {
                var r = run.Results[i];
                int slot = i - first;
                float cx = panel.x + 40f + (slot % 2) * 530f;
                float cy = panel.y + 20f + (slot / 2) * 66f;
                string who = Loc.CharacterName(r.Stage.OpponentId, r.Stage.OpponentId == ChallengeRules.PlayerId);
                string text = r.Outcome.Won
                    ? Loc.T("ch.stage", r.Stage.Number) + "  " + who + "   " + r.Score
                    : Loc.T("ch.stage", r.Stage.Number) + "  " + Loc.T("ch.lost", who);
                MenuUi.Label(new Rect(cx, cy, 500f, 60f), text, 30, r.Outcome.Won ? MenuUi.Paper : MenuUi.Vermilion);
            }
            return TwoButtons(cursor, Loc.T("ch.retry"), Loc.T("menu.backtomenu"), 760f);
        }

        private static string RecoveryLine(StageOutcome o)
        {
            if (o.DamageTaken <= 0) return Loc.T("ch.recover.full");
            int healed = ChallengeRules.Recover(o) - o.HealthLeft;
            int pct = Mathf.RoundToInt(100f * healed / PlayerMax);
            return Loc.T(ChallengeRules.WasWounded(o) ? "ch.recover.wounded" : "ch.recover", pct);
        }

        private static float Row(Rect panel, float y, string label, string detail, int points, Color? color = null)
        {
            var c = color ?? MenuUi.Paper;
            MenuUi.Label(new Rect(panel.x + 50f, y, 420f, 52f), label, 34, c);
            MenuUi.Label(new Rect(panel.x + 420f, y, 160f, 52f), detail, 32, MenuUi.Muted, TextAnchor.MiddleRight, false);
            if (points >= 0) MenuUi.Label(new Rect(panel.xMax - 250f, y, 200f, 52f), "+" + points, 34, c, TextAnchor.MiddleRight);
            return y + 54f;
        }

        private static int TwoButtons(int cursor, string first, string second, float y)
        {
            float w = MenuUi.Width;
            float x = (w - ItemW * 2f - 40f) / 2f;
            int clicked = -1;
            if (MenuUi.Item(new Rect(x, y, ItemW, ItemH), first, cursor == 0, 42)) clicked = 0;
            if (MenuUi.Item(new Rect(x + ItemW + 40f, y, ItemW, ItemH), second, cursor == 1)) clicked = 1;
            MenuScreens.Hint();
            return clicked;
        }
    }
}
