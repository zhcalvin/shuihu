using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Game.Flow
{
    public enum GameMode
    {
        /// <summary>CPU vs CPU behind the title menu.</summary>
        Attract,
        Versus,
        Challenge,
        Training,
    }

    /// <summary>Everything the fight controller needs to start a match. P2 is always the CPU.</summary>
    public sealed record FightSetup(GameMode Mode, string P1, string P2, int CpuLevel, MatchConfig Config, bool P1IsCpu = false, string Stage = StageIds.Liangshan)
    {
        public bool IsTraining => Mode == GameMode.Training;

        public static FightSetup Attract(string p1, string p2, string stage = StageIds.Liangshan) =>
            new FightSetup(GameMode.Attract, p1, p2, 5, MatchConfig.Default with { IntroFrames = 60 }, P1IsCpu: true, Stage: stage);

        public static FightSetup Training(string p1, string p2, string stage = StageIds.Liangshan) =>
            new FightSetup(GameMode.Training, p1, p2, 3, MatchConfig.Training, Stage: stage);

        public static FightSetup Versus(string p1, string p2, int cpuLevel, string stage = StageIds.Liangshan) =>
            new FightSetup(GameMode.Versus, p1, p2, cpuLevel, MatchConfig.Default, Stage: stage);

        public static FightSetup Default => Training(CharacterIds.WuSong, CharacterIds.LinChong);
    }
}
