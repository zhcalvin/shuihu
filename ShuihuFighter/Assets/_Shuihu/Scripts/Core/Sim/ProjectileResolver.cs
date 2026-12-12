using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Sim
{
    public sealed record ProjectileResolution(
        IReadOnlyList<ProjectileState> Projectiles, FighterState P1, FighterState P2, int Hitstop, IReadOnlyList<FightEvent> Events);

    /// <summary>
    /// What missiles touch this frame. Opposing missiles that meet destroy each other; a missile that
    /// reaches the other fighter hits or is blocked like a strike and is gone. Invincible, knocked
    /// down or fully juggled fighters let it fly on.
    /// </summary>
    public static class ProjectileResolver
    {
        public static ProjectileResolution Resolve(
            IReadOnlyList<ProjectileState> bolts, FighterState p1, FighterState p2, MatchConfig config)
        {
            if (bolts == null) throw new ArgumentNullException(nameof(bolts));
            if (bolts.Count == 0) return new ProjectileResolution(bolts, p1, p2, 0, Array.Empty<FightEvent>());

            var events = new List<FightEvent>();
            var flying = Clash(bolts, p1, p2, events);
            var remaining = new List<ProjectileState>(flying.Count);
            var a = p1;
            var b = p2;
            int hitstop = 0;
            foreach (var bolt in flying)
            {
                var owner = bolt.Owner == 0 ? a : b;
                var target = bolt.Owner == 0 ? b : a;
                var hit = HitResolver.StrikeWithProjectile(owner, target, bolt, owner.Def.Move(bolt.MoveId), config);
                if (hit == null)
                {
                    remaining.Add(bolt);
                    continue;
                }
                a = bolt.Owner == 0 ? hit.Attacker : hit.Defender;
                b = bolt.Owner == 0 ? hit.Defender : hit.Attacker;
                hitstop = Math.Max(hitstop, hit.Hitstop);
                events.Add(hit.Event);
            }
            return new ProjectileResolution(remaining, a, b, hitstop, events);
        }

        private static List<ProjectileState> Clash(
            IReadOnlyList<ProjectileState> bolts, FighterState p1, FighterState p2, List<FightEvent> events)
        {
            var gone = new bool[bolts.Count];
            for (int i = 0; i < bolts.Count; i++)
            {
                for (int j = i + 1; j < bolts.Count && !gone[i]; j++)
                {
                    if (gone[j] || bolts[i].Owner == bolts[j].Owner) continue;
                    var bi = ProjectileFlight.Hitbox(bolts[i], ProjectileFlight.SpecOf(bolts[i], p1, p2));
                    var bj = ProjectileFlight.Hitbox(bolts[j], ProjectileFlight.SpecOf(bolts[j], p1, p2));
                    if (!bi.Overlaps(bj)) continue;
                    gone[i] = gone[j] = true;
                    var spot = bi.Intersect(bj);
                    events.Add(new FightEvent(FightEventType.Clash, bolts[i].Owner, spot.CenterX, spot.CenterY, HitStrength.Medium));
                }
            }
            var flying = new List<ProjectileState>(bolts.Count);
            for (int i = 0; i < bolts.Count; i++)
            {
                if (!gone[i]) flying.Add(bolts[i]);
            }
            return flying;
        }
    }
}
