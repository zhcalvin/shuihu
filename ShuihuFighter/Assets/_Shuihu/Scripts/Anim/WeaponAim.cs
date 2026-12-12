using System;
using System.Collections.Generic;
using Shuihu.Core;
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
        /// <summary>A shooter keeps the arm out this many frames after the missile leaves.</summary>
        public const int ShotHoldFrames = 8;

        private static readonly Dictionary<ProjectileSpec, HitWindow[]> LaunchWindows = new Dictionary<ProjectileSpec, HitWindow[]>();

        public static WeaponAimResult For(FighterState f)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            var move = FighterRules.CurrentMove(f);
            if (move == null) return default;
            var windows = move.Hits.Count > 0 ? move.Hits : move.Projectile != null ? LaunchWindow(move.Projectile) : null;
            if (windows == null) return default;

            HitWindow best = null;
            int bestDistance = int.MaxValue;
            foreach (var w in windows)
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

        /// <summary>Where the shooting hand is held: just behind and around the height the missile leaves at.</summary>
        private static HitWindow[] LaunchWindow(ProjectileSpec spec)
        {
            lock (LaunchWindows)
            {
                if (LaunchWindows.TryGetValue(spec, out var cached)) return cached;
                var box = new BoxSpec(spec.OffsetX - Units.Cm(40), spec.OffsetY - Units.Cm(8), Units.Cm(20), Units.Cm(14));
                var windows = new[] { new HitWindow(spec.SpawnFrame, spec.SpawnFrame + ShotHoldFrames, box, spec.Props) };
                LaunchWindows[spec] = windows;
                return windows;
            }
        }
    }
}
