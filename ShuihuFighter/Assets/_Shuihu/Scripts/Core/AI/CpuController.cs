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
                default: return ThinkAsFighter(brain, me, opp, match.Projectiles);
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

        private static CpuDecision ThinkAsFighter(CpuBrain brain, FighterState me, FighterState opp,
            IReadOnlyList<ProjectileState> projectiles)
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

            int incoming = FramesUntilBoltArrives(me, projectiles);
            if (incoming >= 0 && FighterRules.IsGroundNeutral(me))
            {
                bool guard;
                (guard, rng) = DeterministicRandom.Chance(rng, profile.BlockPercent);
                var plan = Repeat(Numpad.ToButtons(1, toward), Math.Min(incoming + BoltGuardSlack, MaxBoltGuardFrames));
                if (guard) return StartPlan(brain with { Rng = rng }, me, plan, 0);
            }

            if (opp.Airborne && opp.Action == FighterAction.Jump && opp.ActionFrame == 10 && distance < Units.Cm(240) && book.AntiAir != null)
            {
                bool antiAir;
                (antiAir, rng) = DeterministicRandom.Chance(rng, profile.AntiAirPercent);
                int wait = AntiAirDelay(me, opp, book);
                if (antiAir && wait >= 0)
                {
                    string plan = wait > 0 ? $"5*{wait} {book.AntiAir}" : book.AntiAir;
                    return StartPlan(brain with { Rng = rng }, me, InputPlan.Parse(plan, toward), 0);
                }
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

        /// <summary>Frames from starting an anti-air's input to the middle of its active window.</summary>
        private const int AntiAirLead = 8;
        private const int MaxAntiAirLookahead = 60;

        /// <summary>
        /// Frames to wait before the anti-air so it meets the jumper: none for strikes that cover the
        /// air at once; for a catch (燕青's 倒栽葱) until the jumper comes within reach, or -1 when they
        /// land before they ever do.
        /// </summary>
        private static int AntiAirDelay(FighterState me, FighterState opp, CpuPlaybook book)
        {
            if (book.AntiAirReachCm <= 0) return 0;
            int reach = Units.Cm(book.AntiAirReachCm);
            int gap = Math.Abs(opp.X - me.X);
            int closing = opp.X > me.X ? -opp.Vx : opp.Vx;
            int y = opp.Y;
            int vy = opp.Vy;
            for (int t = 0; t <= MaxAntiAirLookahead; t++)
            {
                if (gap <= reach) return Math.Max(0, t - AntiAirLead);
                gap -= closing;
                y += vy;
                vy -= opp.Def.Gravity;
                if (y <= 0) return -1;
            }
            return -1;
        }

        private const int BoltNoticeAge = 2;
        private const int BoltGuardSlack = 8;
        private const int MaxBoltGuardFrames = 60;

        /// <summary>
        /// Frames until an enemy missile reaches me, or -1. Reported once per missile, on the frame it
        /// is first noticed, so each one gets a single reaction roll.
        /// </summary>
        private static int FramesUntilBoltArrives(FighterState me, IReadOnlyList<ProjectileState> projectiles)
        {
            foreach (var b in projectiles)
            {
                if (b.Owner == me.Player || b.Age != BoltNoticeAge) continue;
                int gap = (me.X - b.X) * b.Facing;
                if (gap <= 0) continue;
                return gap / Math.Max(1, Math.Abs(b.Vx));
            }
            return -1;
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
                if (book.FarShot != null && roll < 35) return StartPlan(b, me, InputPlan.Parse(book.FarShot, toward), cooldown + 10);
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
}
