using System;
using System.Collections.Generic;

namespace Shuihu.Core.Data
{
    /// <summary>
    /// The command list (出招表): one classic (non-assisted) command per move, grouped as
    /// normals → command normals → follow-ups → specials → supers, in the character's own order.
    /// </summary>
    public static class MoveList
    {
        public static IReadOnlyList<CommandSpec> For(CharacterDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));

            var buckets = new List<CommandSpec>[5];
            for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<CommandSpec>();
            var seen = new HashSet<string>();

            foreach (var c in def.Commands)
            {
                if (c.Assisted || !seen.Add(c.MoveId)) continue;
                buckets[GroupOf(c, def)].Add(c);
            }

            var list = new List<CommandSpec>();
            foreach (var b in buckets)
            {
                // Commands are listed strongest-first for matching; show them lightest-first.
                for (int i = b.Count - 1; i >= 0; i--) list.Add(b[i]);
            }
            return list;
        }

        /// <summary>0 normals, 1 command normals, 2 follow-ups, 3 specials, 4 supers.</summary>
        public static int GroupOf(CommandSpec c, CharacterDef def)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (def == null) throw new ArgumentNullException(nameof(def));
            var move = def.Move(c.MoveId);
            if (move.Kind == MoveKind.Super) return 4;
            if (move.Kind == MoveKind.Special) return 3;
            if (c.IsFollowUp) return 2;
            return move.IsCommandNormal ? 1 : 0;
        }
    }
}
