using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.AI
{
    public enum CpuMode
    {
        Fighter,  // plays the game
        Idle,     // training dummy: stands still
        Crouch,   // training dummy: crouches
        BlockAll, // training dummy: blocks everything correctly
        Jump,     // training dummy: jumps repeatedly
    }

    /// <summary>Immutable AI memory: mode, difficulty, RNG state and the input plan being executed.</summary>
    public sealed record CpuBrain
    {
        public CpuMode Mode { get; init; }
        /// <summary>CPU level 1 (easy) .. <see cref="CpuProfiles.MaxLevel"/> (master); see <see cref="CpuProfile"/>.</summary>
        public int Difficulty { get; init; }

        public CpuProfile Profile => CpuProfiles.For(Difficulty);
        public uint Rng { get; init; }
        public IReadOnlyList<Buttons> Plan { get; init; } = Array.Empty<Buttons>();
        public int PlanIndex { get; init; }
        public int Cooldown { get; init; }
        /// <summary>Numpad direction held while waiting between decisions.</summary>
        public int HoldNumpad { get; init; } = 5;

        public static CpuBrain Create(CpuMode mode, int difficulty, uint seed)
        {
            if (difficulty < 1 || difficulty > CpuProfiles.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty), $"Difficulty must be 1..{CpuProfiles.MaxLevel}");
            }
            return new CpuBrain { Mode = mode, Difficulty = difficulty, Rng = seed == 0 ? 1u : seed };
        }

        public bool HasPlan => PlanIndex < Plan.Count;
    }

    public sealed record CpuDecision(Buttons Input, CpuBrain Brain);

    /// <summary>
    /// Phase-1 CPU opponent: reads distance and the opponent's state, then runs short scripted
    /// plans (pokes, cancels, anti-airs). Deterministic for a given seed.
    /// </summary>
    public static class CpuController
    {
        public static CpuDecision Think(CpuBrain brain, MatchState match, int self)
        {
            if (brain == null) throw new ArgumentNullException(nameof(brain));
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (self != 0 && self != 1) throw new ArgumentOutOfRangeException(nameof(self));

            if (match.Phase != MatchPhase.Fight)
            {
                return new CpuDecision(Buttons.None, brain with { Plan = Array.Empty<Buttons>(), PlanIndex = 0 });
            }

            var me = match.Fighter(self);
            var opp = match.Fighter(1 - self);
            switch (brain.Mode)
            {
                case CpuMode.Idle: return new CpuDecision(Buttons.None, brain);
                case CpuMode.Crouch: return new CpuDecision(Buttons.Down, brain);
                case CpuMode.Jump: return new CpuDecision(Buttons.Up, brain);
                case CpuMode.BlockAll: return new CpuDecision(GuardInput(me, opp), brain);
                default: return ThinkAsFighter(brain, me, opp);
            }
        }

        private static int Toward(FighterState me, FighterState opp) =>
            opp.X > me.X ? 1 : opp.X < me.X ? -1 : me.Facing;

        /// <summary>Correct guard for the opponent's current move: crouch vs lows, stand vs overheads.</summary>
        public static Buttons GuardInput(FighterState me, FighterState opp)
        {
            int toward = Toward(me, opp);
            bool stand = opp.Airborne;
            var move = FighterRules.CurrentMove(opp);
            if (move != null)
            {
                foreach (var h in move.Hits)
                {
                    if (h.Props.Level == HitLevel.Overhead) stand = true;
                }
            }
            return Numpad.ToButtons(stand ? 4 : 1, toward);
        }

        private static CpuDecision ThinkAsFighter(CpuBrain brain, FighterState me, FighterState opp)
        {
            if (brain.HasPlan)
            {
                return new CpuDecision(brain.Plan[brain.PlanIndex], brain with { PlanIndex = brain.PlanIndex + 1 });
            }

            int toward = Toward(me, opp);
            int distance = Math.Abs(opp.X - me.X);
            var book = CpuPlaybook.For(me.CharacterId);
            var profile = brain.Profile;
            uint rng = brain.Rng;

            // Reactions happen before the reaction-time cooldown; each gets one roll per opportunity.
            if (opp.Action == FighterAction.Attack && opp.ActionFrame == 1 && distance < Units.Cm(260))
            {
                bool block;
                (block, rng) = DeterministicRandom.Chance(rng, profile.BlockPercent);
                if (block) return StartPlan(brain with { Rng = rng }, me, Repeat(GuardInput(me, opp), 14), 0);
            }

            if (opp.Airborne && opp.Action == FighterAction.Jump && opp.ActionFrame == 10 && distance < Units.Cm(240) && book.AntiAir != null)
            {
                bool antiAir;
                (antiAir, rng) = DeterministicRandom.Chance(rng, profile.AntiAirPercent);
                if (antiAir) return StartPlan(brain with { Rng = rng }, me, InputPlan.Parse(book.AntiAir, toward), 0);
            }

            if (FighterRules.IsGroundNeutral(me) && JustStartedRecovering(opp) && distance < Units.Cm(book.PokeRangeCm + 40))
            {
                bool punish;
                (punish, rng) = DeterministicRandom.Chance(rng, profile.PunishPercent);
                var plan = distance < Units.Cm(book.PokeRangeCm) ? book.CloseRange[0] : book.LongPoke;
                if (punish) return StartPlan(brain with { Rng = rng }, me, InputPlan.Parse(plan, toward), 0);
            }

            if (brain.Cooldown > 0)
            {
                var held = Numpad.ToButtons(brain.HoldNumpad, toward);
                return new CpuDecision(held, brain with { Rng = rng, Cooldown = brain.Cooldown - 1 });
            }

            if (!FighterRules.IsGroundNeutral(me)) return new CpuDecision(Buttons.None, brain with { Rng = rng });

            return ChooseAction(brain with { Rng = rng }, me, distance, toward, book);
        }

        /// <summary>First frame the opponent is stuck in recovery: a whiffed or blocked move, or a landing.</summary>
        private static bool JustStartedRecovering(FighterState opp)
        {
            if (opp.Airborne) return false;
            if (opp.Action == FighterAction.Landing) return opp.ActionFrame == 1 && opp.StunFrames > 2;
            var move = FighterRules.CurrentMove(opp);
            return move != null && opp.Action == FighterAction.Attack && opp.ActionFrame == move.LastActiveFrame + 1 &&
                   move.TotalFrames - move.LastActiveFrame >= 12;
        }

        private static CpuDecision ChooseAction(CpuBrain brain, FighterState me, int distance, int toward, CpuPlaybook book)
        {
            var profile = brain.Profile;
            uint rng = brain.Rng;
            int roll;
            (roll, rng) = DeterministicRandom.Range(rng, 0, 100);
            int cooldown;
            (cooldown, rng) = DeterministicRandom.Range(rng, profile.ReactionMin, profile.ReactionMax + 1);
            var b = brain with { Rng = rng };

            if (distance > Units.Cm(book.PokeRangeCm + 120))
            {
                if (roll < 70) return Hold(b, 6, cooldown + 10);
                if (roll < 85) return StartPlan(b, me, InputPlan.Parse(book.JumpIn, toward), cooldown);
                return Hold(b, 5, cooldown);
            }

            if (distance > Units.Cm(book.PokeRangeCm))
            {
                if (roll < 55) return Hold(b, 6, cooldown);
                if (roll < 75) return StartPlan(b, me, InputPlan.Parse(book.LongPoke, toward), cooldown);
                return Hold(b, 4, cooldown);
            }

            if (me.Meter >= CombatTuning.MeterPerBar && roll < profile.SuperPercent)
            {
                return StartPlan(b, me, InputPlan.Parse(book.Super, toward), cooldown);
            }
            if (book.CloseGrab != null && distance < Units.Cm(book.GrabRangeCm) && roll < 30)
            {
                return StartPlan(b, me, InputPlan.Parse(book.CloseGrab, toward), cooldown);
            }
            if (roll < 85)
            {
                int pick;
                (pick, rng) = DeterministicRandom.Range(rng, 0, book.CloseRange.Count);
                bool combo;
                (combo, rng) = DeterministicRandom.Chance(rng, profile.ComboPercent);
                string plan = combo ? book.CloseRange[pick] : FirstMove(book.CloseRange[pick]);
                return StartPlan(b with { Rng = rng }, me, InputPlan.Parse(plan, toward), cooldown);
            }
            return Hold(b, 4, cooldown);
        }

        /// <summary>
        /// Just the opening attack of a combo plan ("5L 5*3 2 3 6L" → "5L"); plans that start with a
        /// motion ("2 1 4L") are a single special already and are kept whole.
        /// </summary>
        public static string FirstMove(string plan)
        {
            var tokens = plan.Split(' ');
            bool firstIsAttack = tokens[0].IndexOf('L') >= 0 || tokens[0].IndexOf('H') >= 0;
            return firstIsAttack ? tokens[0] : plan;
        }

        private static CpuDecision Hold(CpuBrain brain, int numpad, int frames)
        {
            var b = brain with { HoldNumpad = numpad, Cooldown = frames, Plan = Array.Empty<Buttons>(), PlanIndex = 0 };
            return new CpuDecision(Buttons.None, b);
        }

        private static CpuDecision StartPlan(CpuBrain brain, FighterState me, IReadOnlyList<Buttons> plan, int cooldownAfter)
        {
            var b = brain with { Plan = plan, PlanIndex = 1, Cooldown = cooldownAfter, HoldNumpad = 5 };
            return new CpuDecision(plan[0], b);
        }

        private static IReadOnlyList<Buttons> Repeat(Buttons b, int frames)
        {
            var list = new Buttons[frames];
            for (int i = 0; i < frames; i++) list[i] = b;
            return list;
        }
    }

    /// <summary>Per-character scripted options, written in InputPlan notation.</summary>
    public sealed record CpuPlaybook(
        int PokeRangeCm,
        IReadOnlyList<string> CloseRange,
        string LongPoke,
        string AntiAir,
        string Super,
        string JumpIn,
        string CloseGrab = null,
        int GrabRangeCm = 0)
    {
        private static readonly CpuPlaybook WuSong = new CpuPlaybook(
            PokeRangeCm: 95,
            CloseRange: new[]
            {
                "5L 5*3 2 3 6L",            // 冲拳 → 醉步冲拳
                "2L 5*4 2L 5*4 2 3 6L",     // 低踢 ×2 → 醉步冲拳
                "5H 5*7 2 3 6H",            // 崩拳 → 醉步冲拳(重)
                "2H",                       // 扫堂腿
                "5L 5*4 5L",
            },
            LongPoke: "2 3 6L",             // 醉步冲拳 closes the gap; Wu's 5H is too short to poke
            AntiAir: "6 2 3L",
            Super: "2 3 6LH",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook LuZhishen = new CpuPlaybook(
            PokeRangeCm: 130,
            CloseRange: new[]
            {
                "5L 5*5 2 3 6L",            // 杖尖点 → 旋风禅杖
                "2L 5*6 2 3 6L",
                "5H 5*12 2 3 6H",
                "2H",
            },
            LongPoke: "5H",
            AntiAir: "5H",
            Super: "2 3 6LH",
            JumpIn: "9 5*24 5H",
            CloseGrab: "2 1 4L",            // 倒拔垂杨柳
            GrabRangeCm: 75);

        private static readonly CpuPlaybook LinChong = new CpuPlaybook(
            PokeRangeCm: 150,
            CloseRange: new[]
            {
                "5L 5*4 2 3 6L",            // 点枪 → 蛇矛突
                "2L 5*5 2 3 6L",            // 扫臁枪 → 蛇矛突
                "5H 5*10 2 3 6H",           // 中平枪 → 蛇矛突(重)
                "2H",                       // 拨草寻蛇
                "2 1 4L",                   // 回马枪
            },
            LongPoke: "5H",                 // 中平枪: the longest normal in the game
            AntiAir: "6 2 3L",              // 蛇矛挑天
            Super: "2 3 6LH",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook LiKui = new CpuPlaybook(
            PokeRangeCm: 95,
            CloseRange: new[]
            {
                "5L 5*4 2 3 6L",            // 斧柄捣 → 黑旋风
                "2L 5*5 2 3 6L",            // 砍脚 → 黑旋风
                "5H 5*10 2 3 6H",           // 双斧劈 → 黑旋风(重)
                "2H",                       // 扫斧
                "2 1 4L",                   // 莽撞冲
            },
            LongPoke: "2 1 4L",             // the charging tackle closes the gap
            AntiAir: "6 2 3L",              // 劈天斧
            Super: "2 3 6LH",
            JumpIn: "9 5*24 5H");

        private static readonly CpuPlaybook HuSanniang = new CpuPlaybook(
            PokeRangeCm: 90,
            CloseRange: new[]
            {
                "5L 5*3 2 3 6L",            // 快刀 → 日月连环
                "2L 5*4 2 3 6L",            // 削足刀 → 日月连环
                "5H 5*15 2 3 6H",           // 日月交剪 → 日月连环(重)
                "2H",                       // 扫堂刀
                "5H 5*12 5H",               // 日月交剪 → 回身斩
            },
            LongPoke: "2 1 4L",             // 红锦套索 from mid-screen
            AntiAir: "6 2 3L",              // 鹞子翻身
            Super: "2 3 6LH",
            JumpIn: "9 5*20 5H");

        public static CpuPlaybook For(string characterId)
        {
            switch (characterId)
            {
                case CharacterIds.WuSong: return WuSong;
                case CharacterIds.LuZhishen: return LuZhishen;
                case CharacterIds.LinChong: return LinChong;
                case CharacterIds.LiKui: return LiKui;
                case CharacterIds.HuSanniang: return HuSanniang;
                default: throw new ArgumentException($"No CPU playbook for '{characterId}'", nameof(characterId));
            }
        }
    }
}
