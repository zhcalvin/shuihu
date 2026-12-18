using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Sim
{
    public sealed record FighterStepResult(FighterState State, IReadOnlyList<FightEvent> Events, int SuperFreeze);

    /// <summary>
    /// Advances one fighter by one frame: timers → facing → decision (moves, walking, jumping) → motion.
    /// Interaction with the opponent (pushboxes, hits) happens afterwards in PhysicsResolver / HitResolver.
    /// </summary>
    public static class FighterLogic
    {
        private sealed record Decision(FighterState State, int SuperFreeze);

        public static FighterStepResult Advance(FighterState self, FighterState opponent, int frame)
        {
            var def = self.Def;
            var events = new List<FightEvent>();
            var progressed = Progress(self, def, events);
            var faced = FaceOpponent(progressed, opponent);
            var decision = Decide(faced, def, frame, events);
            var moved = ApplyMotion(decision.State, def, events);
            return new FighterStepResult(moved, events, decision.SuperFreeze);
        }

        // ---- 1. Timers and automatic transitions ------------------------------------------

        private static FighterState Progress(FighterState f, CharacterDef def, List<FightEvent> events)
        {
            switch (f.Action)
            {
                case FighterAction.Attack:
                {
                    int next = f.ActionFrame + 1;
                    if (next <= def.Move(f.MoveId).TotalFrames) return f with { ActionFrame = next };
                    return f.Airborne
                        ? ClearMove(f) with { Action = FighterAction.Jump, ActionFrame = 1, AirAttackUsed = true }
                        : ToNeutral(f);
                }
                case FighterAction.Hitstun:
                case FighterAction.Blockstun:
                case FighterAction.Landing:
                    return f.StunFrames > 0
                        ? f with { StunFrames = f.StunFrames - 1, ActionFrame = f.ActionFrame + 1 }
                        : ToNeutral(f);
                case FighterAction.Knockdown:
                    if (f.Health <= 0 || f.StunFrames > 0)
                    {
                        return f with { StunFrames = f.Health <= 0 ? f.StunFrames : f.StunFrames - 1, ActionFrame = f.ActionFrame + 1 };
                    }
                    return ToNeutral(f);
                case FighterAction.Dash:
                    return f.ActionFrame < def.DashFrames ? f with { ActionFrame = f.ActionFrame + 1 } : ToNeutral(f);
                case FighterAction.BackDash:
                    return f.ActionFrame < def.BackDashFrames ? f with { ActionFrame = f.ActionFrame + 1 } : ToNeutral(f);
                case FighterAction.JumpSquat:
                {
                    int next = f.ActionFrame + 1;
                    if (next <= def.JumpSquatFrames) return f with { ActionFrame = next };
                    events.Add(new FightEvent(FightEventType.Jump, f.Player, f.X, f.Y));
                    return f with
                    {
                        Action = FighterAction.Jump,
                        ActionFrame = 1,
                        Airborne = true,
                        Vy = def.JumpVelocityY,
                        Vx = f.JumpDir * def.JumpVelocityX * f.Facing,
                        AirAttackUsed = false,
                    };
                }
                default:
                    return f with { ActionFrame = f.ActionFrame + 1 };
            }
        }

        private static FighterState ClearMove(FighterState f) =>
            f with { MoveId = null, HitGroupsMask = 0, MoveContact = false, MoveHitConfirmed = false, DamagePercent = 100 };

        private static FighterState ToNeutral(FighterState f) =>
            ClearMove(f) with
            {
                Action = FighterAction.Idle,
                ActionFrame = 1,
                StunFrames = 0,
                Crouching = false,
                ComboHits = 0,
                ComboDamage = 0,
                JuggleCount = 0,
                HardKnockdown = false,
                PendingGroundBounce = false,
                PendingWallBounce = false,
            };

        // ---- 2. Facing ---------------------------------------------------------------------

        private static FighterState FaceOpponent(FighterState f, FighterState opponent)
        {
            if (f.Airborne || !(FighterRules.IsGroundNeutral(f) || f.Action == FighterAction.JumpSquat)) return f;
            int desired = opponent.X > f.X ? 1 : opponent.X < f.X ? -1 : f.Facing;
            return desired == f.Facing ? f : f with { Facing = desired };
        }

        // ---- 3. Decisions --------------------------------------------------------------------

        private static Decision Decide(FighterState f, CharacterDef def, int frame, List<FightEvent> events)
        {
            if (FighterRules.IsGroundNeutral(f))
            {
                var match = FindCommand(f, def, frame, CommandContext.Ground, null);
                if (match != null) return StartMove(f, def, match, events);
                int dash = DashDetector.Detect(f.Inputs, f.Facing);
                return new Decision(dash != 0 ? StartDash(f, dash) : ChooseMovement(f), 0);
            }

            if (f.Action == FighterAction.Dash)
            {
                // Running attacks: a forward dash can be cancelled into any ground command.
                var match = FindCommand(f, def, frame, CommandContext.Ground, null);
                return match != null ? StartMove(f, def, match, events) : new Decision(f, 0);
            }

            if (f.Action == FighterAction.Jump && !f.AirAttackUsed)
            {
                var match = FindCommand(f, def, frame, CommandContext.Air, null);
                return match != null ? StartMove(f, def, match, events) : new Decision(f, 0);
            }

            if (f.Action == FighterAction.Attack && !f.Airborne && CanMerge(f, def, frame))
            {
                var merged = FindMerge(f, def, frame);
                if (merged != null) return StartMove(f, def, merged, events);
            }

            if (f.Action == FighterAction.Attack && !f.Airborne && CanCancel(f, def))
            {
                var current = def.Move(f.MoveId);
                var match = FindCommand(f, def, frame, CommandContext.Ground, current);
                if (match != null) return StartMove(f, def, match, events);
            }

            return new Decision(f, 0);
        }

        /// <summary>
        /// A move started by 绝 or 重 alone may still become a 绝+重 command while the other button
        /// joins within <see cref="CommandMatcher.ComboTolerance"/> frames and the move has done nothing
        /// yet. Decisions run before hits, so a move whose first hit is on frame ComboTolerance + 1 is safe.
        /// </summary>
        private static bool CanMerge(FighterState f, CharacterDef def, int frame)
        {
            if (f.MoveContact || def.Move(f.MoveId).Kind == MoveKind.Super) return false;
            int age = frame - f.LastConsumedPressFrame;
            if (age < 1 || age > CommandMatcher.ComboTolerance) return false;
            // Exactly one of the two: a move that 绝+重 started together is already the merged command.
            return f.Inputs.WasPressed(age, Buttons.Special) != f.Inputs.WasPressed(age, Buttons.Heavy);
        }

        private static CommandMatch FindMerge(FighterState f, CharacterDef def, int frame)
        {
            var match = CommandMatcher.Find(def.Commands, f.Inputs, f.Facing, frame, f.LastConsumedPressFrame - 1, c =>
                c.Context == CommandContext.Ground && c.Combo == ButtonCombo.SpecialHeavy && c.MoveId != f.MoveId &&
                f.Meter >= def.Move(c.MoveId).MeterCost);
            // The joining press must be new; the first press alone never re-matches.
            return match != null && match.PressFrame > f.LastConsumedPressFrame ? match : null;
        }

        private static CommandMatch FindCommand(FighterState f, CharacterDef def, int frame, CommandContext context, MoveData cancelFrom)
        {
            return CommandMatcher.Find(def.Commands, f.Inputs, f.Facing, frame, f.LastConsumedPressFrame, c =>
            {
                if (c.Context != context) return false;
                var target = def.Move(c.MoveId);
                if (f.Meter < target.MeterCost) return false;
                if (c.IsFollowUp) return cancelFrom != null && cancelFrom.Id == c.After;
                return cancelFrom == null || CancelAllows(cancelFrom, target);
            });
        }

        private static bool CanCancel(FighterState f, CharacterDef def)
        {
            if (!f.MoveContact) return false;
            var move = def.Move(f.MoveId);
            return (move.CancelOnContact != CancelFlags.None || def.HasFollowUp(move.Id)) &&
                   f.ActionFrame <= move.LastActiveFrame + CombatTuning.CancelLeewayFrames;
        }

        private static bool CancelAllows(MoveData from, MoveData to)
        {
            switch (to.Kind)
            {
                case MoveKind.Super: return (from.CancelOnContact & CancelFlags.Super) != 0;
                case MoveKind.Special: return (from.CancelOnContact & CancelFlags.Special) != 0;
                default:
                    return (from.CancelOnContact & CancelFlags.Chain) != 0 && from.IsLightNormal &&
                           !to.IsCommandNormal && to.Posture != Posture.Airborne;
            }
        }

        private static Decision StartMove(FighterState f, CharacterDef def, CommandMatch match, List<FightEvent> events)
        {
            var move = def.Move(match.Command.MoveId);
            var started = ClearMove(f) with
            {
                Action = FighterAction.Attack,
                ActionFrame = 1,
                MoveId = move.Id,
                Meter = f.Meter - move.MeterCost,
                LastConsumedPressFrame = match.PressFrame,
                AirAttackUsed = f.AirAttackUsed || f.Airborne,
                Vx = f.Airborne ? f.Vx : 0,
                Crouching = move.Posture == Posture.Crouching,
            };
            events.Add(new FightEvent(FightEventType.MoveStart, f.Player, f.X, f.Y, move.PrimaryStrength, MoveId: move.Id));
            if (move.Kind != MoveKind.Super) return new Decision(started, 0);

            events.Add(new FightEvent(FightEventType.SuperFreeze, f.Player, f.X, f.Y, HitStrength.Super,
                MoveId: move.Id, Value: move.SuperFreezeFrames));
            return new Decision(started, move.SuperFreezeFrames);
        }

        private static FighterState StartDash(FighterState f, int direction) =>
            f with
            {
                Action = direction > 0 ? FighterAction.Dash : FighterAction.BackDash,
                ActionFrame = 1,
                Crouching = false,
            };

        private static FighterState ChooseMovement(FighterState f)
        {
            int dir = Numpad.FromButtons(f.Inputs.Latest, f.Facing);
            if (Numpad.IsUp(dir))
            {
                int jumpDir = dir == 9 ? 1 : dir == 7 ? -1 : 0;
                return f with { Action = FighterAction.JumpSquat, ActionFrame = 1, JumpDir = jumpDir };
            }
            var next = Numpad.IsDown(dir) ? FighterAction.Crouch
                : dir == 6 ? FighterAction.WalkForward
                : dir == 4 ? FighterAction.WalkBack
                : FighterAction.Idle;
            return next == f.Action ? f : f with { Action = next, ActionFrame = 1 };
        }

        // ---- 4. Motion -----------------------------------------------------------------------

        private static FighterState ApplyMotion(FighterState f, CharacterDef def, List<FightEvent> events)
        {
            var g = f.Airborne ? f : ApplyGroundMotion(f, def);
            if (!g.Airborne) return g;

            int x = g.X + g.Vx;
            int y = g.Y + g.Vy;
            int vy = g.Vy - def.Gravity;
            if (y > 0) return g with { X = x, Y = y, Vy = vy };
            if (g.Action == FighterAction.Launched && g.PendingGroundBounce) return GroundBounce(g, x, events);
            return Land(g with { X = x, Y = 0, Vx = 0, Vy = 0, Airborne = false }, def, events);
        }

        private static FighterState ApplyGroundMotion(FighterState f, CharacterDef def)
        {
            switch (f.Action)
            {
                case FighterAction.WalkForward:
                    return f with { X = f.X + def.WalkForwardSpeed * f.Facing };
                case FighterAction.WalkBack:
                    return f with { X = f.X - def.WalkBackSpeed * f.Facing };
                case FighterAction.Dash:
                    return f with { X = f.X + DashVelocity(def.DashSpeed, f.ActionFrame, def.DashFrames) * f.Facing };
                case FighterAction.BackDash:
                {
                    int travel = def.BackDashFrames - def.BackDashRecoveryFrames;
                    int v = f.ActionFrame <= travel ? DashVelocity(def.BackDashSpeed, f.ActionFrame, travel) : 0;
                    return f with { X = f.X - v * f.Facing };
                }
                case FighterAction.Attack:
                {
                    var move = def.Move(f.MoveId);
                    var stepped = f with { X = f.X + move.StepVelocityAt(f.ActionFrame) * f.Facing };
                    var launch = move.Launch;
                    return launch != null && launch.Frame == f.ActionFrame
                        ? stepped with { Airborne = true, Vx = launch.Vx * f.Facing, Vy = launch.Vy }
                        : stepped;
                }
                default:
                    return f;
            }
        }

        /// <summary>Full speed for the first two thirds, then slowing to a stop.</summary>
        private static int DashVelocity(int speed, int frame, int total)
        {
            int fullUntil = total * 2 / 3;
            if (frame <= fullUntil) return speed;
            int left = total - frame + 1;
            int tail = total - fullUntil;
            return tail <= 0 ? 0 : speed * left / (tail + 1);
        }

        private static FighterState GroundBounce(FighterState f, int x, List<FightEvent> events)
        {
            events.Add(new FightEvent(FightEventType.GroundBounce, f.Player, x, 0, HitStrength.Heavy));
            return f with
            {
                X = x,
                Y = 0,
                Vx = f.Vx * CombatTuning.GroundBounceKeepVxPercent / 100,
                Vy = CombatTuning.GroundBounceVy,
                PendingGroundBounce = false,
            };
        }

        private static FighterState Land(FighterState f, CharacterDef def, List<FightEvent> events)
        {
            switch (f.Action)
            {
                case FighterAction.Launched:
                    events.Add(new FightEvent(FightEventType.KnockdownLand, f.Player, f.X, f.Y,
                        f.HardKnockdown ? HitStrength.Heavy : HitStrength.Light));
                    return f with
                    {
                        Action = FighterAction.Knockdown,
                        ActionFrame = 1,
                        StunFrames = f.HardKnockdown ? CombatTuning.HardKnockdownFrames : CombatTuning.SoftKnockdownFrames,
                        HardKnockdown = false,
                        PendingWallBounce = false,
                    };
                case FighterAction.Attack:
                {
                    int recovery = def.Move(f.MoveId).LandingRecovery;
                    events.Add(new FightEvent(FightEventType.Land, f.Player, f.X, f.Y));
                    return ClearMove(f) with { Action = FighterAction.Landing, ActionFrame = 1, StunFrames = recovery };
                }
                case FighterAction.Jump:
                    events.Add(new FightEvent(FightEventType.Land, f.Player, f.X, f.Y));
                    return f with { Action = FighterAction.Landing, ActionFrame = 1, StunFrames = CombatTuning.JumpLandingFrames };
                default:
                    return ToNeutral(f);
            }
        }
    }
}
