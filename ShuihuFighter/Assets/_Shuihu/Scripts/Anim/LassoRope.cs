using System;
using Shuihu.Core;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Anim
{
    /// <summary>Where the rope of a lasso throw is this frame, in simulation units.</summary>
    public readonly struct RopeState
    {
        /// <summary>0 = coiled in the hand, 1 = fully out (at the tip, or on the caught victim).</summary>
        public readonly float Extension;
        public readonly int TipX;
        public readonly int TipY;
        public readonly bool Caught;

        public RopeState(float extension, int tipX, int tipY, bool caught)
        {
            Extension = extension;
            TipX = tipX;
            TipY = tipY;
            Caught = caught;
        }

        public bool Visible => Extension > 0f;
    }

    /// <summary>
    /// The 红锦套索 rope: any throw that reaches past arm's length is drawn as a rope. It flies out
    /// during startup, is fully out while active, stays wrapped around a caught victim until they
    /// land, and otherwise winds back in after a miss.
    /// </summary>
    public static class LassoRope
    {
        /// <summary>Throws reaching further than this are lassos; shorter ones are hand grabs.</summary>
        public static readonly int ArmReach = Units.Cm(120);
        public const int RetractFrames = 16;
        /// <summary>Height above the victim's feet the noose holds (around the chest).</summary>
        public static readonly int NooseHeight = Units.Cm(110);

        public static RopeState For(FighterState thrower, FighterState victim)
        {
            if (thrower == null) throw new ArgumentNullException(nameof(thrower));
            if (victim == null) throw new ArgumentNullException(nameof(victim));
            if (thrower.Action != FighterAction.Attack) return default;
            var move = FighterRules.CurrentMove(thrower);
            if (move == null || !move.IsThrow || move.Hits.Count == 0) return default;
            var w = move.Hits[0];
            if (w.Box.X + w.Box.W <= ArmReach) return default;

            bool caught = (thrower.HitGroupsMask & (1 << w.Group)) != 0;
            if (caught)
            {
                return victim.Action == FighterAction.Launched
                    ? new RopeState(1f, victim.X, victim.Y + NooseHeight, true)
                    : default;
            }

            int tipX = thrower.X + (w.Box.X + w.Box.W) * thrower.Facing;
            int tipY = thrower.Y + w.Box.Y + w.Box.H / 2;
            int frame = thrower.ActionFrame;
            float extension = frame < w.StartFrame ? (float)frame / w.StartFrame
                : frame <= w.EndFrame ? 1f
                : 1f - (float)(frame - w.EndFrame) / RetractFrames;
            return extension > 0f ? new RopeState(Math.Min(1f, extension), tipX, tipY, false) : default;
        }
    }
}
