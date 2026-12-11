using System;

namespace Shuihu.Core.AI
{
    /// <summary>Difficulty choices shown to the player; each maps to a CPU level.</summary>
    public enum AiDifficulty { Easy, Normal, Hard, Master }

    /// <summary>
    /// How one CPU level plays. Percentages are chances per opportunity; reaction is the pause (in
    /// frames) between its own decisions. Higher levels block and anti-air more, think faster, turn
    /// hits into full combos, punish the player's recovery and spend meter on supers.
    /// </summary>
    public sealed record CpuProfile(
        int Level,
        int BlockPercent,
        int AntiAirPercent,
        int ReactionMin,
        int ReactionMax,
        int ComboPercent,
        int PunishPercent,
        int SuperPercent);

    public static class CpuProfiles
    {
        public const int MaxLevel = 8;

        private static readonly CpuProfile[] Levels =
        {
            new CpuProfile(1, BlockPercent: 5, AntiAirPercent: 5, ReactionMin: 30, ReactionMax: 52, ComboPercent: 0, PunishPercent: 0, SuperPercent: 0),
            new CpuProfile(2, BlockPercent: 15, AntiAirPercent: 15, ReactionMin: 24, ReactionMax: 44, ComboPercent: 20, PunishPercent: 0, SuperPercent: 5),
            new CpuProfile(3, BlockPercent: 30, AntiAirPercent: 30, ReactionMin: 18, ReactionMax: 36, ComboPercent: 45, PunishPercent: 10, SuperPercent: 10),
            new CpuProfile(4, BlockPercent: 45, AntiAirPercent: 45, ReactionMin: 14, ReactionMax: 30, ComboPercent: 65, PunishPercent: 25, SuperPercent: 10),
            new CpuProfile(5, BlockPercent: 60, AntiAirPercent: 60, ReactionMin: 10, ReactionMax: 24, ComboPercent: 80, PunishPercent: 45, SuperPercent: 15),
            new CpuProfile(6, BlockPercent: 72, AntiAirPercent: 70, ReactionMin: 8, ReactionMax: 19, ComboPercent: 90, PunishPercent: 60, SuperPercent: 20),
            new CpuProfile(7, BlockPercent: 82, AntiAirPercent: 80, ReactionMin: 6, ReactionMax: 15, ComboPercent: 95, PunishPercent: 75, SuperPercent: 25),
            new CpuProfile(8, BlockPercent: 90, AntiAirPercent: 90, ReactionMin: 4, ReactionMax: 11, ComboPercent: 100, PunishPercent: 90, SuperPercent: 30),
        };

        public static CpuProfile For(int level)
        {
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level), $"CPU level must be 1..{MaxLevel}");
            return Levels[level - 1];
        }

        public static int LevelOf(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy: return 1;
                case AiDifficulty.Normal: return 3;
                case AiDifficulty.Hard: return 5;
                case AiDifficulty.Master: return 7;
                default: throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }
    }
}
