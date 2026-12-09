using System;
using System.Collections.Generic;

namespace Shuihu.Core.Data
{
    /// <summary>Terse constructors for authoring frame data in code (Phase 1; ScriptableObjects later).</summary>
    public static class MoveFactory
    {
        /// <summary>Single-hit move: startup / active / recovery in the usual frame-data notation.</summary>
        public static MoveData Strike(
            string id,
            MoveKind kind,
            Posture posture,
            int startup,
            int active,
            int recovery,
            BoxSpec box,
            HitProperties props,
            CancelFlags cancel = CancelFlags.None)
        {
            if (startup < 1 || active < 1 || recovery < 0)
                throw new ArgumentOutOfRangeException(nameof(startup), $"{id}: invalid frame data");

            int lastActive = startup + active - 1;
            return new MoveData
            {
                Id = id,
                Kind = kind,
                Posture = posture,
                TotalFrames = lastActive + recovery,
                Hits = new[] { new HitWindow(startup, lastActive, box, props) },
                CancelOnContact = cancel,
                HurtExtension = WhiffHurtbox(box),
                HurtExtensionFrames = new FrameRange(startup, lastActive + recovery / 2),
            };
        }

        /// <summary>Multi-hit or custom move; hit windows are supplied explicitly.</summary>
        public static MoveData MultiHit(
            string id,
            MoveKind kind,
            Posture posture,
            int totalFrames,
            IReadOnlyList<HitWindow> hits,
            CancelFlags cancel = CancelFlags.None)
        {
            return new MoveData
            {
                Id = id,
                Kind = kind,
                Posture = posture,
                TotalFrames = totalFrames,
                Hits = hits,
                CancelOnContact = cancel,
            };
        }

        /// <summary>The attacking limb is slightly shorter than the hitbox, so spacing wins exist.</summary>
        private static BoxSpec WhiffHurtbox(BoxSpec hitbox) =>
            hitbox.WithWidth(Math.Max(0, hitbox.W - Units.Cm(10)));

        public static IReadOnlyDictionary<string, MoveData> Index(params MoveData[] moves)
        {
            var dict = new Dictionary<string, MoveData>();
            foreach (var m in moves)
            {
                if (dict.ContainsKey(m.Id)) throw new ArgumentException($"Duplicate move id '{m.Id}'");
                dict[m.Id] = m;
            }
            return dict;
        }
    }
}
