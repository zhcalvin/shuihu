using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Modes
{
    /// <summary>What the screen is showing, as far as music is concerned.</summary>
    public enum MusicScene
    {
        /// <summary>Title, select and challenge cards (the attract demo behind the title included).</summary>
        Menu,
        /// <summary>A played fight, and its result screens.</summary>
        Fight,
    }

    /// <summary>A track to play (a Resources/Music clip name), or silence when <see cref="Track"/> is null.</summary>
    public sealed record MusicCue(string Track, bool Loop)
    {
        public static readonly MusicCue Silence = new MusicCue(null, false);
    }

    /// <summary>
    /// Which music plays when: the title theme 聚义 in the menus, each stage's own battle theme through
    /// every round of a fight, the 凯旋 fanfare once when you win the match, silence when you lose.
    /// </summary>
    public static class Soundtrack
    {
        public const string MenuTheme = "juyi";
        public const string VictoryTheme = "victory";

        public static string BattleTheme(string stageId) => stageId == StageIds.Jingyang ? "jingyang" : "titian";

        /// <param name="winner">The match winner: 0 = you (P1), 1 = the CPU, or a draw / no winner yet.</param>
        public static MusicCue For(MusicScene scene, string stageId, MatchPhase phase, int winner)
        {
            if (scene == MusicScene.Menu) return new MusicCue(MenuTheme, Loop: true);
            if (phase != MatchPhase.MatchOver) return new MusicCue(BattleTheme(stageId), Loop: true);
            return winner == 0 ? new MusicCue(VictoryTheme, Loop: false) : MusicCue.Silence;
        }
    }
}
