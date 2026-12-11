using System;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Anim
{
    public readonly struct WeaponAimResult
    {
        public readonly HitWindow Window;
        public readonly float Weight;

        public WeaponAimResult(HitWindow window, float weight)
        {
            Window = window;
            Weight = weight;
        }
    }

    /// <summary>
    /// For mocap weapon moves: which hit window the blade should point at and how strongly. Fully on
    /// target during active frames, easing in over the last startup frames and out during recovery,
    /// so the borrowed clip's swing still reads but the blade always lands in the hitbox.
    /// </summary>
    public static class WeaponAim
    {
        public const int RampFrames = 6;

        public static WeaponAimResult For(FighterState f)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            var move = FighterRules.CurrentMove(f);
            if (move == null || move.Hits.Count == 0) return default;

            HitWindow best = null;
            int bestDistance = int.MaxValue;
            foreach (var w in move.Hits)
            {
                int d = f.ActionFrame < w.StartFrame ? w.StartFrame - f.ActionFrame
                    : f.ActionFrame > w.EndFrame ? f.ActionFrame - w.EndFrame
                    : 0;
                if (d < bestDistance)
                {
                    best = w;
                    bestDistance = d;
                }
            }
            float weight = Math.Clamp(1f - bestDistance / (float)RampFrames, 0f, 1f);
            return new WeaponAimResult(best, weight * weight * (3f - 2f * weight));
        }
    }
}
