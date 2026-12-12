using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Modes
{
    /// <summary>One stage of the gauntlet: who Wu Song faces, how smart it is, how hard it hits.</summary>
    public sealed record ChallengeStage(int Number, string OpponentId, int AiLevel, int CpuDamagePercent);

    /// <summary>How a stage went, read from the final match state by the game layer.</summary>
    public sealed record StageOutcome(bool Won, int HealthLeft, int SecondsLeft, int MaxCombo, int DamageTaken);

    public sealed record StageResult(ChallengeStage Stage, StageOutcome Outcome, int Score, int HealthAfterRecovery);

    /// <summary>Where a stage's score came from (for the results screen). Total = (sum of parts) × multiplier.</summary>
    public sealed record ScoreBreakdown(int Win, int Health, int Time, int Combo, int Perfect, int MultiplierPercent, int Total);

    /// <summary>Immutable state of a challenge run.</summary>
    public sealed record ChallengeRun
    {
        public int Stage { get; init; } = 1;
        public int PlayerHealth { get; init; }
        public int TotalScore { get; init; }
        public IReadOnlyList<StageResult> Results { get; init; } = Array.Empty<StageResult>();
        public bool Over { get; init; }
        /// <summary>All stages won.</summary>
        public bool Cleared { get; init; }

        public int StagesCleared
        {
            get
            {
                int n = 0;
                foreach (var r in Results) n += r.Outcome.Won ? 1 : 0;
                return n;
            }
        }
    }

    /// <summary>
    /// 十八碗 (the eighteen bowls Wu Song drank before Jingyang Ridge): Wu Song fights one-round stages
    /// in a row. Each stage the CPU is smarter and hits harder. Wounds carry over: he recovers part of
    /// his health between stages, less if he barely survived, all of it after a perfect stage. A lost
    /// stage ends the run.
    /// </summary>
    public static class ChallengeRules
    {
        public const int StageCount = 18;
        public const string PlayerId = CharacterIds.WuSong;
        public const int RoundSeconds = 60;
        public const int DamageStepPercent = 6;

        private const int WinBase = 1000;
        private const int HealthBonus = 2000;
        private const int SecondBonus = 10;
        private const int ComboBonus = 50;
        private const int PerfectBonus = 3000;
        private const int StageMultiplierStepPercent = 10;
        private const int RecoverPercent = 35;
        private const int WoundedRecoverPercent = 15;
        /// <summary>Ending a stage below this share of health counts as near-fatal (重伤).</summary>
        private const int WoundedBelowPercent = 25;

        private static readonly string[] Rotation = { CharacterIds.LinChong, CharacterIds.HuSanniang, CharacterIds.YanQing, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.WuSong };

        private static int PlayerMax => CharacterRegistry.Get(PlayerId).MaxHealth;

        public static ChallengeRun Start() => new ChallengeRun { Stage = 1, PlayerHealth = PlayerMax };

        public static ChallengeStage StageFor(int number)
        {
            if (number < 1 || number > StageCount) throw new ArgumentOutOfRangeException(nameof(number), $"Stage must be 1..{StageCount}");
            // Rotation 林冲 → 扈三娘 → 燕青 → 鲁智深 → 李逵 → 武松·影; the last bowl is always Wu Song's own shadow.
            string opponent = number == StageCount ? CharacterIds.WuSong : Rotation[(number - 1) % Rotation.Length];
            // Levels 1..8 spread over the stages, rounding up so the first steps come early.
            int span = StageCount - 1;
            int level = 1 + ((number - 1) * (AI.CpuProfiles.MaxLevel - 1) + span / 2) / span;
            return new ChallengeStage(number, opponent, level, 100 + DamageStepPercent * (number - 1));
        }

        /// <summary>One round, shorter clock, Wu Song's carried-over health, the stage's CPU damage.</summary>
        public static MatchConfig ConfigFor(ChallengeRun run)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            var stage = StageFor(run.Stage);
            return MatchConfig.Default with
            {
                RoundsToWin = 1,
                RoundSeconds = RoundSeconds,
                P1StartHealth = run.PlayerHealth,
                P2DamagePercent = stage.CpuDamagePercent,
            };
        }

        public static int Score(int stage, StageOutcome o) => Breakdown(stage, o).Total;

        public static ScoreBreakdown Breakdown(int stage, StageOutcome o)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            int multiplier = 100 + StageMultiplierStepPercent * (stage - 1);
            if (!o.Won) return new ScoreBreakdown(0, 0, 0, 0, 0, multiplier, 0);
            int health = (int)((long)HealthBonus * Math.Max(0, o.HealthLeft) / PlayerMax);
            int time = SecondBonus * Math.Max(0, o.SecondsLeft);
            int combo = ComboBonus * Math.Max(0, o.MaxCombo);
            int perfect = o.DamageTaken <= 0 ? PerfectBonus : 0;
            long raw = WinBase + health + time + combo + perfect;
            return new ScoreBreakdown(WinBase, health, time, combo, perfect, multiplier, (int)(raw * multiplier / 100));
        }

        /// <summary>True when the stage ended below the near-fatal threshold (smaller recovery).</summary>
        public static bool WasWounded(StageOutcome o) =>
            o != null && o.DamageTaken > 0 && (long)o.HealthLeft * 100 < (long)PlayerMax * WoundedBelowPercent;

        /// <summary>Health going into the next stage.</summary>
        public static int Recover(StageOutcome o)
        {
            int max = PlayerMax;
            if (o.DamageTaken <= 0) return max;
            int heal = max * (WasWounded(o) ? WoundedRecoverPercent : RecoverPercent) / 100;
            return Math.Min(max, o.HealthLeft + heal);
        }

        public static ChallengeRun Advance(ChallengeRun run, StageOutcome outcome)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (run.Over) throw new InvalidOperationException("The challenge run is already over");

            var stage = StageFor(run.Stage);
            int score = Score(run.Stage, outcome);
            int health = outcome.Won ? Recover(outcome) : 0;
            var results = new List<StageResult>(run.Results) { new StageResult(stage, outcome, score, health) };
            bool cleared = outcome.Won && run.Stage == StageCount;
            return run with
            {
                Stage = outcome.Won && !cleared ? run.Stage + 1 : run.Stage,
                PlayerHealth = health,
                TotalScore = run.TotalScore + score,
                Results = results,
                Over = !outcome.Won || cleared,
                Cleared = cleared,
            };
        }
    }
}
