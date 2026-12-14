using Shuihu.Core;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;
using Shuihu.Core.Training;
using Shuihu.Game.Input;
using UnityEngine;

namespace Shuihu.Game.Hud
{
    public enum HudAction { None, Pause, Resume, Restart, SwitchMode, Swap, ToggleHitboxes, CycleDummy, Language, MoveList, NextTrial, Menu }

    public sealed record HudContext(
        bool Training,
        bool Paused,
        bool HitboxesVisible,
        CpuMode DummyMode,
        FrameAdvantageTracker Advantage,
        string Error,
        bool WithMenus = false);

    /// <summary>Grey-box fighting HUD drawn with OnGUI in 1080p reference units.</summary>
    public sealed class FightHud
    {
        private const float BarY = 40f;
        private const float BarH = 34f;
        private const float Margin = 60f;

        private static readonly Color BarBack = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color Life = new Color(0.95f, 0.78f, 0.2f);
        private static readonly Color Trail = new Color(0.85f, 0.15f, 0.1f);
        private static readonly Color Rage = new Color(0.95f, 0.35f, 0.12f);
        private static readonly Color Ink = new Color(0.1f, 0.1f, 0.12f);

        private readonly float[] _trail = { 1f, 1f };
        private readonly float[] _comboUntil = new float[2];
        private readonly int[] _comboHits = new int[2];
        private readonly int[] _comboDamage = new int[2];
        private readonly float[] _counterUntil = new float[2];
        private string _banner;
        private float _bannerUntil;
        private bool _bannerSticky;
        private string _superName;
        private int _superSide;
        private float _superUntil;

        /// <summary>Call after every simulation tick.</summary>
        public void Observe(MatchState s)
        {
            float now = FrameClock.Now;
            foreach (var e in s.Events)
            {
                switch (e.Type)
                {
                    case FightEventType.Hit:
                    case FightEventType.Throw:
                        int side = e.Player;
                        _comboHits[side] = e.Combo;
                        _comboDamage[side] = s.Fighter(1 - side).ComboDamage;
                        _comboUntil[side] = now + 1.3f;
                        if (e.Counter) _counterUntil[side] = now + 0.8f;
                        break;
                    case FightEventType.SuperFreeze:
                        _superName = Loc.T(e.MoveId);
                        _superSide = e.Player;
                        _superUntil = now + 1.4f;
                        break;
                    case FightEventType.RoundStart:
                        bool final = s.P1Wins == s.Config.RoundsToWin - 1 && s.P2Wins == s.Config.RoundsToWin - 1;
                        ShowBanner(final ? Loc.T("hud.final") : Loc.T("hud.round", e.Value), 1.4f);
                        break;
                    case FightEventType.Fight: ShowBanner(Loc.T("hud.fight"), 0.8f); break;
                    case FightEventType.KO: ShowBanner(Loc.T("hud.ko"), 2.5f); break;
                    case FightEventType.TimeOver: ShowBanner(Loc.T("hud.timeover"), 2.5f); break;
                    case FightEventType.MatchEnd:
                        ShowBanner(e.Player == MatchState.DrawResult
                            ? Loc.T("hud.draw")
                            : Loc.T("hud.wins", Loc.CharacterName(s.Fighter(e.Player).CharacterId)), 0f, true);
                        break;
                }
            }
        }

        /// <summary>Call once per rendered frame (OnGUI runs several times per frame).</summary>
        public void Tick(MatchState s)
        {
            for (int side = 0; side < 2; side++)
            {
                var f = s.Fighter(side);
                float pct = Mathf.Clamp01(f.Health / (float)f.Def.MaxHealth);
                // Red damage trail catches up after the combo, the classic way to show combo damage.
                bool inCombo = f.Action == FighterAction.Hitstun || f.Action == FighterAction.Launched;
                if (!inCombo) _trail[side] = Mathf.MoveTowards(_trail[side], pct, FrameClock.Delta * 0.6f);
                _trail[side] = Mathf.Max(_trail[side], pct);
            }
        }

        public void Reset()
        {
            _trail[0] = _trail[1] = 1f;
            _comboUntil[0] = _comboUntil[1] = 0f;
            _counterUntil[0] = _counterUntil[1] = 0f;
            _bannerUntil = 0f;
            _bannerSticky = false;
            _superUntil = 0f;
        }

        private void ShowBanner(string text, float seconds, bool sticky = false)
        {
            _banner = text;
            _bannerUntil = FrameClock.Now + seconds;
            _bannerSticky = sticky;
        }

        /// <summary>Call from OnGUI. Returns the button the player tapped, if any.</summary>
        public HudAction Draw(MatchState s, HudContext ctx)
        {
            float w = GuiKit.RefWidth;
            if (s.SuperFreeze > 0) GuiKit.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.35f));

            DrawFighterBar(s, 0, w);
            DrawFighterBar(s, 1, w);
            DrawTimer(s, ctx, w);
            DrawCombos(w);
            DrawBanners(w);
            if (ctx.Training) DrawTraining(ctx);
            if (TouchUi.KeyboardHints) GuiKit.Text(new Rect(0, 1030, w, 40), Loc.T(ctx.Training ? "hud.help" : "hud.help.fight"), 22, TextAnchor.MiddleCenter, new Color(0.15f, 0.15f, 0.15f, 0.85f), false);
            if (ctx.Error != null) GuiKit.Text(new Rect(0, 560, w, 60), ctx.Error, 28, TextAnchor.MiddleCenter, Color.red);

            if (ctx.Paused) return DrawPauseMenu(ctx, w);
            if (GuiKit.Button(new Rect(w / 2f - 45f, 128f, 90f, 64f), "II")) return HudAction.Pause;
            if (!ctx.WithMenus && s.Phase == MatchPhase.MatchOver && GuiKit.Button(new Rect(w / 2f - 160f, 680f, 320f, 90f), Loc.T("hud.restart"), 40))
                return HudAction.Restart;
            return HudAction.None;
        }

        private void DrawFighterBar(MatchState s, int side, float w)
        {
            var f = s.Fighter(side);
            int max = f.Def.MaxHealth;
            float barW = w / 2f - Margin - 110f;
            float x = side == 0 ? Margin : w / 2f + 110f;
            float pct = Mathf.Clamp01(f.Health / (float)max);

            var back = new Rect(x - 4f, BarY - 4f, barW + 8f, BarH + 8f);
            GuiKit.Fill(GuiKit.S(back), BarBack);
            GuiKit.Fill(GuiKit.S(Anchored(x, barW, _trail[side], side)), Trail);
            GuiKit.Fill(GuiKit.S(Anchored(x, barW, pct, side)), pct < 0.25f ? new Color(1f, 0.45f, 0.2f) : Life);

            var anchor = side == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
            bool mirrorCopy = side == 1 && s.P1.CharacterId == s.P2.CharacterId;
            GuiKit.Text(new Rect(x, BarY + BarH + 6f, barW, 44f), Loc.CharacterName(f.CharacterId, mirrorCopy), 36, anchor, Ink);

            DrawMeter(f, side, x, barW);
            int wins = side == 0 ? s.P1Wins : s.P2Wins;
            for (int i = 0; i < s.Config.RoundsToWin; i++)
            {
                float cx = side == 0 ? x + barW - 26f - i * 34f : x + 4f + i * 34f;
                GuiKit.Draw(GuiKit.S(new Rect(cx, BarY + BarH + 12f, 22f, 22f)), GuiKit.Disc,
                    i < wins ? new Color(0.75f, 0.12f, 0.1f) : new Color(0f, 0f, 0f, 0.3f));
            }
        }

        private static Rect Anchored(float x, float barW, float pct, int side)
        {
            float fw = barW * pct;
            return side == 0 ? new Rect(x + barW - fw, BarY, fw, BarH) : new Rect(x, BarY, fw, BarH);
        }

        private static void DrawMeter(FighterState f, int side, float x, float barW)
        {
            float meterW = Mathf.Min(420f, barW * 0.55f);
            float mx = side == 0 ? x : x + barW - meterW;
            float my = BarY + BarH + 56f;
            const int bars = CombatTuning.MaxMeter / CombatTuning.MeterPerBar;
            float segW = (meterW - (bars - 1) * 6f) / bars;
            for (int i = 0; i < bars; i++)
            {
                float fill = Mathf.Clamp01((f.Meter - i * CombatTuning.MeterPerBar) / (float)CombatTuning.MeterPerBar);
                int slot = side == 0 ? i : bars - 1 - i;
                var seg = new Rect(mx + slot * (segW + 6f), my, segW, 18f);
                GuiKit.Fill(GuiKit.S(seg), BarBack);
                float fw = segW * fill;
                var filled = side == 0 ? new Rect(seg.x, seg.y, fw, 18f) : new Rect(seg.xMax - fw, seg.y, fw, 18f);
                GuiKit.Fill(GuiKit.S(filled), fill >= 1f ? Rage : new Color(0.7f, 0.5f, 0.3f));
            }
            int full = f.Meter / CombatTuning.MeterPerBar;
            var labelRect = side == 0 ? new Rect(mx + meterW + 10f, my - 8f, 120f, 34f) : new Rect(mx - 130f, my - 8f, 120f, 34f);
            GuiKit.Text(labelRect, Loc.T("hud.meter") + " " + full, 28, side == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, Rage);
            if (side == 0 && full > 0) DrawSuperHint(f, mx, my + 26f);
        }

        /// <summary>1P has a bar of rage: show how to spend it (KOF-style command, and the one-button way).</summary>
        private static void DrawSuperHint(FighterState f, float x, float y)
        {
            var super = CommandGuide.Super(f.Def);
            if (super == null) return;
            string command = MotionInputs.Arrows(super.Motion) + "+" + MoveNotation.Button(super.Combo);
            string easy = MoveNotation.Button(ButtonCombo.SpecialHeavy);
            var color = Color.Lerp(Rage, Color.white, 0.5f + 0.5f * Mathf.Sin(FrameClock.Now * 5f));
            GuiKit.Text(new Rect(x, y, 760f, 34f), Loc.T("hud.superready", command, easy), 24, TextAnchor.MiddleLeft, color);
        }

        private static void DrawTimer(MatchState s, HudContext ctx, float w)
        {
            var box = new Rect(w / 2f - 80f, 18f, 160f, 100f);
            GuiKit.Fill(GuiKit.S(box), new Color(0.1f, 0.1f, 0.12f, 0.8f));
            string text = ctx.Training ? "∞" : s.TimerSeconds.ToString();
            GuiKit.Text(box, text, 64, TextAnchor.MiddleCenter, Color.white);
        }

        private void DrawCombos(float w)
        {
            float now = FrameClock.Now;
            for (int side = 0; side < 2; side++)
            {
                var anchor = side == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                float x = side == 0 ? Margin : w - Margin - 500f;
                if (now < _comboUntil[side] && _comboHits[side] >= 2)
                {
                    GuiKit.Text(new Rect(x, 330f, 500f, 80f), Loc.T("hud.combo", _comboHits[side]), 66, anchor, new Color(1f, 0.82f, 0.2f));
                    GuiKit.Text(new Rect(x, 400f, 500f, 50f), Loc.T("hud.damage", _comboDamage[side]), 32, anchor, Color.white);
                }
                if (now < _counterUntil[side])
                {
                    GuiKit.Text(new Rect(x, 270f, 500f, 60f), Loc.T("hud.counter"), 46, anchor, new Color(1f, 0.25f, 0.15f));
                }
            }
        }

        private void DrawBanners(float w)
        {
            float now = FrameClock.Now;
            if (_banner != null && (_bannerSticky || now < _bannerUntil))
            {
                GuiKit.Fill(GuiKit.S(new Rect(0f, 440f, w, 160f)), new Color(0f, 0f, 0f, 0.45f));
                GuiKit.Text(new Rect(0f, 440f, w, 160f), _banner, 110, TextAnchor.MiddleCenter, Color.white);
            }
            if (_superName != null && now < _superUntil)
            {
                var anchor = _superSide == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                GuiKit.Text(new Rect(Margin + 40f, 620f, w - 2f * Margin - 80f, 120f), _superName, 84, anchor, new Color(1f, 0.85f, 0.35f));
            }
        }

        private static void DrawTraining(HudContext ctx)
        {
            float y = 210f;
            var c = new Color(0.1f, 0.1f, 0.12f);
            GuiKit.Text(new Rect(Margin, y, 600f, 40f), Loc.T("hud.training"), 30, TextAnchor.MiddleLeft, c);
            GuiKit.Text(new Rect(Margin, y + 40f, 600f, 40f), Loc.T("hud.dummy", Loc.T("dummy." + ctx.DummyMode)), 28, TextAnchor.MiddleLeft, c, false);
            if (ctx.Advantage != null && ctx.Advantage.HasResult)
            {
                int adv = ctx.Advantage.LastAdvantage;
                string value = (adv > 0 ? "+" : "") + adv + " (" + Loc.T(ctx.Advantage.LastWasBlock ? "hud.onblock" : "hud.onhit") + ")";
                var color = adv > 0 ? new Color(0.1f, 0.55f, 0.2f) : adv < 0 ? new Color(0.75f, 0.15f, 0.1f) : c;
                GuiKit.Text(new Rect(Margin, y + 80f, 600f, 40f), Loc.T("hud.frameadv", value), 28, TextAnchor.MiddleLeft, color);
            }
        }

        private static HudAction DrawPauseMenu(HudContext ctx, float w)
        {
            GuiKit.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            GuiKit.Text(new Rect(0f, 120f, w, 110f), Loc.T("hud.paused"), 84, TextAnchor.MiddleCenter, Color.white);
            float bx = w / 2f - 220f;
            float by = 250f;
            const float bh = 70f;
            const float gap = 80f;
            int row = 0;
            if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.resume"), 36)) return HudAction.Resume;
            if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.restart"), 36)) return HudAction.Restart;
            if (ctx.WithMenus)
            {
                if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("menu.backtomenu"), 36)) return HudAction.Menu;
            }
            else
            {
                string mode = Loc.T("hud.switchmode") + " (" + Loc.T(ctx.Training ? "hud.versus" : "hud.training") + ")";
                if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), mode, 32)) return HudAction.SwitchMode;
            }
            if (ctx.Training && GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.swap"), 36)) return HudAction.Swap;
            if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.movelist"), 36)) return HudAction.MoveList;
            if (ctx.Training && GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.trials"), 36)) return HudAction.NextTrial;
            string boxes = Loc.T("hud.hitboxes") + (ctx.HitboxesVisible ? " ✓" : "");
            if (GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), boxes, 36)) return HudAction.ToggleHitboxes;
            if (ctx.Training && GuiKit.Button(new Rect(bx, by + gap * row++, 440f, bh), Loc.T("hud.cycledummy"), 36)) return HudAction.CycleDummy;
            if (GuiKit.Button(new Rect(bx, by + gap * row, 440f, bh), Loc.T("hud.language"), 36)) return HudAction.Language;
            return HudAction.None;
        }
    }
}
