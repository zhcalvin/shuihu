using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Sim
{
    /// <summary>
    /// 踢飞: a fighter launched by a wall-bounce hit rebounds once when it reaches the stage wall or
    /// the screen edge (the camera's separation limit), flying back toward the attacker for a juggle.
    /// Runs after <see cref="PhysicsResolver"/>, which has already stopped the fighter there.
    /// </summary>
    public static class BounceRules
    {
        public static FighterState WallBounce(FighterState f, FighterState opponent, MatchConfig config, List<FightEvent> events)
        {
            if (f.Action != FighterAction.Launched || !f.PendingWallBounce || !f.Airborne || f.Vx == 0) return f;

            int dir = Math.Sign(f.Vx);
            bool atWall = Math.Abs(f.X) >= PhysicsResolver.WallLimit(f, config) && Math.Sign(f.X) == dir;
            bool awayFromOpponent = Math.Sign(f.X - opponent.X) == dir;
            bool atScreenEdge = awayFromOpponent && Math.Abs(f.X - opponent.X) >= config.MaxSeparation;
            if (!atWall && !atScreenEdge) return f;

            events.Add(new FightEvent(FightEventType.WallBounce, f.Player, f.X, f.Y, HitStrength.Heavy));
            return f with
            {
                Vx = -f.Vx * CombatTuning.WallBounceKeepVxPercent / 100,
                Vy = Math.Max(f.Vy, CombatTuning.WallBounceVy),
                PendingWallBounce = false,
            };
        }
    }
}
