using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Sim
{
    public sealed record HitResolution(FighterState P1, FighterState P2, int Hitstop, IReadOnlyList<FightEvent> Events);

    /// <summary>
    /// Detects hitbox/hurtbox contact for both fighters against the same pre-hit state, then
    /// applies both results, so simultaneous hits trade fairly.
    /// </summary>
    public static class HitResolver
    {
        private enum ContactKind { Hit, Block, Throw }

        /// <summary>
        /// One connection. SourceX is where the blow comes from (the attacker, or the missile) for the
        /// guard direction; Dir is the way it pushes (+1 = right). Ranged contacts come from a
        /// missile: the shooter only gains meter, its move is untouched.
        /// </summary>
        private sealed record Contact(ContactKind Kind, HitWindow Window, MoveData Move, bool Counter, int X, int Y,
            int SourceX, int Dir, int DamagePercent, bool Ranged = false);

        internal sealed record Applied(FighterState Attacker, FighterState Defender, int Hitstop, FightEvent Event);

        public static HitResolution Resolve(FighterState p1, FighterState p2, MatchConfig config)
        {
            var c1 = FindContact(p1, p2);
            var c2 = FindContact(p2, p1);
            var a = p1;
            var b = p2;
            int hitstop = 0;
            var events = new List<FightEvent>(2);

            if (c1 != null)
            {
                var r = Apply(a, b, c1, config);
                a = r.Attacker;
                b = r.Defender;
                hitstop = Math.Max(hitstop, r.Hitstop);
                events.Add(r.Event);
            }
            if (c2 != null)
            {
                var r = Apply(b, a, c2, config);
                b = r.Attacker;
                a = r.Defender;
                hitstop = Math.Max(hitstop, r.Hitstop);
                events.Add(r.Event);
            }
            return new HitResolution(a, b, hitstop, events);
        }

        // ---- Detection -------------------------------------------------------------------------

        private static Contact FindContact(FighterState attacker, FighterState defender)
        {
            var move = FighterRules.CurrentMove(attacker);
            if (move == null) return null;

            foreach (var w in move.Hits)
            {
                if (attacker.ActionFrame < w.StartFrame || attacker.ActionFrame > w.EndFrame) continue;
                if ((attacker.HitGroupsMask & (1 << w.Group)) != 0) continue;
                var hitbox = Box.Place(w.Box, attacker.X, attacker.Y, attacker.Facing);

                if (move.IsThrow)
                {
                    bool catchable = move.CatchesAirborne ? FighterRules.CanBeAirThrown(defender) : FighterRules.CanBeThrown(defender);
                    if (!catchable) continue;
                    var body = FighterRules.Pushbox(defender);
                    if (!hitbox.Overlaps(body)) continue;
                    var spot = hitbox.Intersect(body);
                    return new Contact(ContactKind.Throw, w, move, false, spot.CenterX, spot.CenterY,
                        attacker.X, attacker.Facing, attacker.DamagePercent);
                }

                var strike = Strike(defender, hitbox, w, move, attacker.X, attacker.Facing, attacker.DamagePercent, false);
                if (strike != null) return strike;
            }
            return null;
        }

        /// <summary>A strike's hitbox against the defender's hurtboxes: hit, block, or nothing.</summary>
        private static Contact Strike(FighterState defender, Box hitbox, HitWindow w, MoveData move, int sourceX, int dir,
            int damagePercent, bool ranged)
        {
            if (!FighterRules.CanBeStruck(defender)) return null;
            foreach (var hurt in FighterRules.Hurtboxes(defender))
            {
                if (!hitbox.Overlaps(hurt)) continue;
                var spot = hitbox.Intersect(hurt);
                bool blocked = IsBlocking(defender, sourceX, w.Props.Level);
                bool counter = !blocked && FighterRules.IsInCounterHitState(defender);
                return new Contact(blocked ? ContactKind.Block : ContactKind.Hit, w, move, counter, spot.CenterX, spot.CenterY,
                    sourceX, dir, damagePercent, ranged);
            }
            return null;
        }

        /// <summary>
        /// A missile against the defender: the hit or block applied (owner gains meter), or null when
        /// it touches nothing that can be struck.
        /// </summary>
        internal static Applied StrikeWithProjectile(FighterState owner, FighterState defender, ProjectileState bolt,
            MoveData move, MatchConfig config)
        {
            var spec = move.Projectile;
            var hitbox = Box.Place(spec.Box, bolt.X, bolt.Y, bolt.Facing);
            var window = new HitWindow(spec.SpawnFrame, spec.SpawnFrame, spec.Box, spec.Props);
            // Guard against where it comes from, even if it is already level with the defender.
            int sourceX = defender.X - bolt.Facing;
            var c = Strike(defender, hitbox, window, move, sourceX, bolt.Facing, bolt.DamagePercent, true);
            return c == null ? null : Apply(owner, defender, c, config);
        }

        /// <summary>Guard direction is "away from the attacker", which is what makes cross-ups work.</summary>
        private static int GuardDirection(FighterState defender, int sourceX)
        {
            int towardAttacker = sourceX > defender.X ? 1 : sourceX < defender.X ? -1 : defender.Facing;
            return Numpad.FromButtons(defender.Inputs.Latest, towardAttacker);
        }

        private static bool IsBlocking(FighterState defender, int sourceX, HitLevel level)
        {
            if (defender.Airborne) return false;
            if (!FighterRules.IsGroundNeutral(defender) && defender.Action != FighterAction.Blockstun) return false;
            int dir = GuardDirection(defender, sourceX);
            switch (level)
            {
                case HitLevel.Low: return dir == 1;
                case HitLevel.Overhead: return dir == 4;
                default: return dir == 1 || dir == 4;
            }
        }

        // ---- Application ---------------------------------------------------------------------

        private static Applied Apply(FighterState attacker, FighterState defender, Contact c, MatchConfig config)
        {
            switch (c.Kind)
            {
                case ContactKind.Block: return ApplyBlock(attacker, defender, c, config);
                case ContactKind.Throw: return ApplyThrow(attacker, defender, c, config);
                default: return ApplyHit(attacker, defender, c, config);
            }
        }

        private static int HealthAfter(int health, int damage, bool cannotKo) =>
            Math.Max(cannotKo ? Math.Min(1, health) : 0, health - damage);

        private static int AddMeter(int meter, int amount) => Math.Min(CombatTuning.MaxMeter, meter + amount);

        /// <summary>Attacker bookkeeping, skipped if the attacker was itself just hit (trade).</summary>
        private static FighterState MarkContact(FighterState attacker, Contact c, bool hit, int meterGain)
        {
            if (c.Ranged) return attacker with { Meter = AddMeter(attacker.Meter, c.Move.Kind == MoveKind.Super ? 0 : meterGain) };
            if (attacker.Action != FighterAction.Attack || attacker.MoveId != c.Move.Id) return attacker;
            return attacker with
            {
                MoveContact = true,
                MoveHitConfirmed = attacker.MoveHitConfirmed || hit,
                HitGroupsMask = attacker.HitGroupsMask | (1 << c.Window.Group),
                Meter = AddMeter(attacker.Meter, c.Move.Kind == MoveKind.Super ? 0 : meterGain),
            };
        }

        private static int ScaledDamage(FighterState attacker, FighterState defender, Contact c, MatchConfig config)
        {
            int scale = CombatTuning.ComboScalePercent(defender.ComboHits, c.Move.Kind);
            int dmg = c.Window.Props.Damage * c.DamagePercent / 100 * scale / 100;
            dmg = dmg * config.DamagePercentOf(attacker.Player) / 100;
            return c.Counter ? dmg * CombatTuning.CounterDamagePercent / 100 : dmg;
        }

        private static FighterState Struck(FighterState defender, int damage, int meterGain, MatchConfig config) =>
            defender with
            {
                Health = HealthAfter(defender.Health, damage, config.IsTraining),
                Meter = AddMeter(defender.Meter, meterGain / 4),
                ComboHits = defender.ComboHits + 1,
                ComboDamage = defender.ComboDamage + damage,
                MoveId = null,
                HitGroupsMask = 0,
                MoveContact = false,
                MoveHitConfirmed = false,
                ActionFrame = 1,
            };

        private static Applied ApplyHit(FighterState attacker, FighterState defender, Contact c, MatchConfig config)
        {
            var p = c.Window.Props;
            int damage = ScaledDamage(attacker, defender, c, config);
            var struck = Struck(defender, damage, p.MeterGain, config);
            bool launch = defender.Airborne || p.Knockdown || p.LaunchVy > 0 || p.GroundBounce || p.WallBounce;

            var hurt = launch
                ? struck with
                {
                    Action = FighterAction.Launched,
                    Airborne = true,
                    Vx = (p.LaunchVx != 0 ? p.LaunchVx : CombatTuning.DefaultJuggleVx) * c.Dir,
                    Vy = LaunchVy(p),
                    HardKnockdown = p.Knockdown,
                    PendingGroundBounce = p.GroundBounce,
                    PendingWallBounce = p.WallBounce,
                    JuggleCount = defender.JuggleCount + 1,
                    PushVelocity = 0,
                    StunFrames = 0,
                }
                : struck with
                {
                    Action = FighterAction.Hitstun,
                    StunFrames = p.Hitstun + (c.Counter ? CombatTuning.CounterHitstunBonus : 0),
                    Crouching = FighterRules.PostureOf(defender) == Posture.Crouching,
                    PushVelocity = p.Pushback * c.Dir,
                    Vx = 0,
                    Vy = 0,
                };

            int hitstop = CombatTuning.HitstopFor(p.Strength) + (c.Counter ? CombatTuning.CounterHitstopBonus : 0);
            var evt = new FightEvent(FightEventType.Hit, attacker.Player, c.X, c.Y, p.Strength, c.Counter, damage,
                hurt.ComboHits, c.Move.Id);
            return new Applied(MarkContact(attacker, c, true, p.MeterGain), hurt, hitstop, evt);
        }

        private static int LaunchVy(HitProperties p)
        {
            if (p.LaunchVy != 0) return p.LaunchVy;
            return p.GroundBounce ? CombatTuning.SlamVy : CombatTuning.DefaultJuggleVy;
        }

        private static Applied ApplyBlock(FighterState attacker, FighterState defender, Contact c, MatchConfig config)
        {
            var p = c.Window.Props;
            var guarded = defender with
            {
                Action = FighterAction.Blockstun,
                ActionFrame = 1,
                StunFrames = p.Blockstun,
                Crouching = GuardDirection(defender, c.SourceX) == 1,
                PushVelocity = p.Pushback * CombatTuning.BlockPushbackPercent / 100 * c.Dir,
                Health = HealthAfter(defender.Health, p.ChipDamage * config.DamagePercentOf(attacker.Player) / 100, true),
                Meter = AddMeter(defender.Meter, p.MeterGain / 4),
            };
            int hitstop = Math.Max(CombatTuning.MinHitstop, CombatTuning.HitstopFor(p.Strength) - CombatTuning.BlockHitstopReduction);
            var evt = new FightEvent(FightEventType.Block, attacker.Player, c.X, c.Y, p.Strength, Damage: p.ChipDamage, MoveId: c.Move.Id);
            return new Applied(MarkContact(attacker, c, false, p.MeterGain / 2), guarded, hitstop, evt);
        }

        private static Applied ApplyThrow(FighterState attacker, FighterState defender, Contact c, MatchConfig config)
        {
            var p = c.Window.Props;
            int damage = ScaledDamage(attacker, defender, c, config);
            var thrown = Struck(defender, damage, p.MeterGain, config) with
            {
                Action = FighterAction.Launched,
                Airborne = true,
                Vx = p.LaunchVx * c.Dir,
                Vy = Math.Max(p.LaunchVy, CombatTuning.DefaultJuggleVy),
                HardKnockdown = true,
                JuggleCount = CombatTuning.MaxJuggle,
                PushVelocity = 0,
                StunFrames = 0,
            };
            var evt = new FightEvent(FightEventType.Throw, attacker.Player, c.X, c.Y, p.Strength, Damage: damage,
                Combo: thrown.ComboHits, MoveId: c.Move.Id);
            return new Applied(MarkContact(attacker, c, true, p.MeterGain), thrown, CombatTuning.ThrowHitstop, evt);
        }
    }
}
