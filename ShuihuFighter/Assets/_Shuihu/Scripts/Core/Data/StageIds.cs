using System.Collections.Generic;

namespace Shuihu.Core.Data
{
    /// <summary>
    /// The fight stages. The simulation is the same everywhere (stage width comes from the match
    /// config); a stage is scenery and music, built by the game layer from its id.
    /// </summary>
    public static class StageIds
    {
        /// <summary>水泊梁山: the lakeside dock below the fortress at sunset.</summary>
        public const string Liangshan = "liangshan";

        /// <summary>景阳冈: the moonlit ridge where 武松 killed the tiger.</summary>
        public const string Jingyang = "jingyang";

        public static readonly IReadOnlyList<string> All = new[] { Liangshan, Jingyang };

        /// <summary>Position in <see cref="All"/>; unknown ids count as the first stage.</summary>
        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i] == id) return i;
            }
            return 0;
        }

        /// <summary>The stage <paramref name="delta"/> steps along the list, wrapping (◀ ▶ selector).</summary>
        public static string Cycle(string id, int delta) => ForRound(IndexOf(id) + delta);

        /// <summary>Stage for the n-th fight of a series (challenge stages, attract demo): alternates.</summary>
        public static string ForRound(int round)
        {
            int n = All.Count;
            return All[((round % n) + n) % n];
        }
    }
}
