using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Sim
{
    /// <summary>
    /// Missiles on the move: fighters on their move's spawn frame fire one, missiles already in the
    /// air fly on, and spent ones (past their lifetime or off the stage) drop out.
    /// </summary>
    public static class ProjectileFlight
    {
        public static IReadOnlyList<ProjectileState> Advance(
            IReadOnlyList<ProjectileState> flying, FighterState p1, FighterState p2, MatchConfig config)
        {
            if (flying == null) throw new ArgumentNullException(nameof(flying));
            if (config == null) throw new ArgumentNullException(nameof(config));
            var fired1 = Fired(p1);
            var fired2 = Fired(p2);
            if (flying.Count == 0 && fired1 == null && fired2 == null) return flying;

            var next = new List<ProjectileState>(flying.Count + 2);
            foreach (var b in flying)
            {
                var moved = b with { X = b.X + b.Vx, Age = b.Age + 1 };
                bool spent = moved.Age >= SpecOf(moved, p1, p2).Lifetime || Math.Abs(moved.X) > config.StageHalfWidth;
                if (!spent) next.Add(moved);
            }
            if (fired1 != null) next.Add(fired1);
            if (fired2 != null) next.Add(fired2);
            return next;
        }

        /// <summary>The missile this fighter looses this frame, or null.</summary>
        public static ProjectileState Fired(FighterState f)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            var spec = FighterRules.CurrentMove(f)?.Projectile;
            if (spec == null || f.ActionFrame != spec.SpawnFrame) return null;
            return new ProjectileState(f.Player, f.MoveId, f.X + spec.OffsetX * f.Facing, f.Y + spec.OffsetY,
                spec.Vx * f.Facing, 0, f.DamagePercent);
        }

        public static ProjectileSpec SpecOf(ProjectileState b, FighterState p1, FighterState p2) =>
            (b.Owner == 0 ? p1 : p2).Def.Move(b.MoveId).Projectile;

        public static Box Hitbox(ProjectileState b, ProjectileSpec spec) => Box.Place(spec.Box, b.X, b.Y, b.Facing);
    }
}
