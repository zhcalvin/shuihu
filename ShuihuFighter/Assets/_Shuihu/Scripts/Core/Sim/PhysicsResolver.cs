using System;

namespace Shuihu.Core.Sim
{
    /// <summary>
    /// Resolves body interaction between both fighters after they moved: hit pushback slides
    /// (transferred to the attacker in the corner), stage walls, camera separation limit and pushboxes.
    /// </summary>
    public static class PhysicsResolver
    {
        public static (FighterState A, FighterState B) Resolve(
            FighterState prevA, FighterState prevB, FighterState a, FighterState b, MatchConfig config)
        {
            var (a1, b1) = ApplyPushback(a, b, config);
            var (b2, a2) = ApplyPushback(b1, a1, config);
            var a3 = ClampToStage(a2, config);
            var b3 = ClampToStage(b2, config);
            var (a4, b4) = LimitSeparation(prevA, prevB, a3, b3, config);
            return SeparateBodies(a4, b4, config);
        }

        internal static int WallLimit(FighterState f, MatchConfig config) =>
            config.StageHalfWidth - FighterRules.PushHalfWidth(f.Def);

        private static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

        private static FighterState ClampToStage(FighterState f, MatchConfig config)
        {
            int limit = WallLimit(f, config);
            int x = Clamp(f.X, -limit, limit);
            return x == f.X ? f : f with { X = x };
        }

        private static (FighterState Pushed, FighterState Other) ApplyPushback(FighterState f, FighterState other, MatchConfig config)
        {
            if (f.PushVelocity == 0) return (f, other);
            int limit = WallLimit(f, config);
            int target = f.X + f.PushVelocity;
            int clamped = Clamp(target, -limit, limit);
            int overflow = target - clamped;
            int decayed = f.PushVelocity * CombatTuning.PushbackDecayPercent / 100;
            if (Math.Abs(decayed) < CombatTuning.MinPushVelocity) decayed = 0;
            var pushed = f with { X = clamped, PushVelocity = decayed };
            return overflow == 0 ? (pushed, other) : (pushed, other with { X = other.X - overflow });
        }

        /// <summary>Undo whichever fighter moved away; if neither did (pushback), pull both in.</summary>
        private static (FighterState, FighterState) LimitSeparation(
            FighterState prevA, FighterState prevB, FighterState a, FighterState b, MatchConfig config)
        {
            int excess = Math.Abs(a.X - b.X) - config.MaxSeparation;
            if (excess <= 0) return (a, b);

            int awaySign = a.X < b.X ? -1 : 1; // direction pointing from b to a
            int fixA = Clamp((a.X - prevA.X) * awaySign, 0, excess);
            excess -= fixA;
            int fixB = Clamp((b.X - prevB.X) * -awaySign, 0, excess);
            excess -= fixB;
            int half = excess / 2;
            int ax = a.X - awaySign * (fixA + half);
            int bx = b.X + awaySign * (fixB + excess - half);
            return (a with { X = ax }, b with { X = bx });
        }

        private static (FighterState, FighterState) SeparateBodies(FighterState a, FighterState b, MatchConfig config)
        {
            var pa = FighterRules.Pushbox(a);
            var pb = FighterRules.Pushbox(b);
            if (!pa.Overlaps(pb)) return (a, b);

            int overlap = Math.Min(pa.Right, pb.Right) - Math.Max(pa.Left, pb.Left);
            bool aLeft = a.X < b.X || (a.X == b.X && a.Facing > 0);
            int sideA = aLeft ? -1 : 1;
            int half = overlap / 2;

            int limitA = WallLimit(a, config);
            int limitB = WallLimit(b, config);
            int ax = a.X + sideA * half;
            int bx = b.X - sideA * (overlap - half);

            int clampedA = Clamp(ax, -limitA, limitA);
            bx += clampedA - ax;
            int clampedB = Clamp(bx, -limitB, limitB);
            int finalA = Clamp(clampedA + (clampedB - bx), -limitA, limitA);
            return (a with { X = finalA }, b with { X = clampedB });
        }
    }
}
