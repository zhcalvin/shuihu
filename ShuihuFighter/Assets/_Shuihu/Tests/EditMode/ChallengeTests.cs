using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Modes;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>十八碗 challenge: Wu Song's gauntlet of escalating stages, scoring and recovery.</summary>
    public class ChallengeTests
    {
        private static int WuMax => CharacterRegistry.Get(CharacterIds.WuSong).MaxHealth;

        private static StageOutcome Win(int health, int seconds = 30, int combo = 3) =>
            new StageOutcome(Won: true, HealthLeft: health, SecondsLeft: seconds, MaxCombo: combo, DamageTaken: WuMax - health);

        [Test]
        public void Start_FullHealthStageOne()
        {
            var run = ChallengeRules.Start();
            Assert.That(run.Stage, Is.EqualTo(1));
            Assert.That(run.PlayerHealth, Is.EqualTo(WuMax));
            Assert.That(run.TotalScore, Is.EqualTo(0));
            Assert.That(run.Over, Is.False);
        }

        [Test]
        public void Stages_GetHarderAndHitHarder()
        {
            for (int n = 2; n <= ChallengeRules.StageCount; n++)
            {
                var prev = ChallengeRules.StageFor(n - 1);
                var cur = ChallengeRules.StageFor(n);
                Assert.That(cur.AiLevel, Is.GreaterThanOrEqualTo(prev.AiLevel), "level " + n);
                Assert.That(cur.CpuDamagePercent, Is.GreaterThan(prev.CpuDamagePercent), "damage " + n);
            }
            Assert.That(ChallengeRules.StageFor(1).AiLevel, Is.EqualTo(1));
            Assert.That(ChallengeRules.StageFor(ChallengeRules.StageCount).AiLevel, Is.EqualTo(8));
            Assert.That(ChallengeRules.StageFor(1).CpuDamagePercent, Is.EqualTo(100));
        }

        [Test]
        public void Stage_OutOfRange_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ChallengeRules.StageFor(0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ChallengeRules.StageFor(ChallengeRules.StageCount + 1));
        }

        [Test]
        public void Config_CarriesHealthAndCpuDamage()
        {
            var run = ChallengeRules.Start() with { Stage = 5, PlayerHealth = 4321 };
            var config = ChallengeRules.ConfigFor(run);
            Assert.That(config.RoundsToWin, Is.EqualTo(1));
            Assert.That(config.P1StartHealth, Is.EqualTo(4321));
            Assert.That(config.P2DamagePercent, Is.EqualTo(ChallengeRules.StageFor(5).CpuDamagePercent));
            Assert.That(config.P1DamagePercent, Is.EqualTo(100));
        }

        [Test]
        public void Score_RewardsHealthTimeComboAndLaterStages()
        {
            int baseScore = ChallengeRules.Score(1, Win(5000));
            Assert.That(ChallengeRules.Score(1, Win(8000)), Is.GreaterThan(baseScore), "health");
            Assert.That(ChallengeRules.Score(1, Win(5000, seconds: 50)), Is.GreaterThan(baseScore), "time");
            Assert.That(ChallengeRules.Score(1, Win(5000, combo: 8)), Is.GreaterThan(baseScore), "combo");
            Assert.That(ChallengeRules.Score(10, Win(5000)), Is.GreaterThan(baseScore), "stage multiplier");
            Assert.That(ChallengeRules.Score(1, new StageOutcome(false, 0, 0, 5, WuMax)), Is.EqualTo(0), "a lost stage scores nothing");
        }

        [Test]
        public void PerfectStage_BonusAndFullRecovery()
        {
            var perfect = new StageOutcome(true, WuMax, 40, 4, DamageTaken: 0);
            Assert.That(ChallengeRules.Score(1, perfect), Is.GreaterThan(ChallengeRules.Score(1, Win(WuMax - 1, 40, 4))));
            var next = ChallengeRules.Advance(ChallengeRules.Start(), perfect);
            Assert.That(next.PlayerHealth, Is.EqualTo(WuMax));
        }

        [Test]
        public void Recovery_PartialAndSmallerWhenBadlyHurt()
        {
            var healthy = ChallengeRules.Advance(ChallengeRules.Start(), Win(6000));
            var wounded = ChallengeRules.Advance(ChallengeRules.Start(), Win(1500));
            int healedHealthy = healthy.PlayerHealth - 6000;
            int healedWounded = wounded.PlayerHealth - 1500;
            Assert.That(healedHealthy, Is.GreaterThan(0));
            Assert.That(healthy.PlayerHealth, Is.LessThan(WuMax), "not a full heal");
            Assert.That(healedWounded, Is.GreaterThan(0));
            Assert.That(healedWounded, Is.LessThan(healedHealthy), "a near-fatal stage heals less");
        }

        [Test]
        public void Recovery_NeverExceedsMax()
        {
            var next = ChallengeRules.Advance(ChallengeRules.Start(), Win(WuMax - 10));
            Assert.That(next.PlayerHealth, Is.EqualTo(WuMax));
        }

        [Test]
        public void Advance_AccumulatesScoreAndHistory()
        {
            var run = ChallengeRules.Advance(ChallengeRules.Start(), Win(7000));
            run = ChallengeRules.Advance(run, Win(6000));
            Assert.That(run.Stage, Is.EqualTo(3));
            Assert.That(run.Results.Count, Is.EqualTo(2));
            Assert.That(run.TotalScore, Is.EqualTo(run.Results[0].Score + run.Results[1].Score));
            Assert.That(run.StagesCleared, Is.EqualTo(2));
        }

        [Test]
        public void Loss_EndsTheRun()
        {
            var run = ChallengeRules.Advance(ChallengeRules.Start(), Win(7000));
            run = ChallengeRules.Advance(run, new StageOutcome(false, 0, 12, 2, WuMax));
            Assert.That(run.Over, Is.True);
            Assert.That(run.Cleared, Is.False);
            Assert.That(run.StagesCleared, Is.EqualTo(1));
            Assert.Throws<System.InvalidOperationException>(() => ChallengeRules.Advance(run, Win(5000)));
        }

        [Test]
        public void ClearingTheLastStage_WinsTheChallenge()
        {
            var run = ChallengeRules.Start() with { Stage = ChallengeRules.StageCount };
            run = ChallengeRules.Advance(run, Win(3000));
            Assert.That(run.Over, Is.True);
            Assert.That(run.Cleared, Is.True);
        }

        [Test]
        public void CpuDamagePercent_ScalesDamageDealt()
        {
            int Damage(int percent)
            {
                var config = MatchConfig.Training with { P2DamagePercent = percent };
                var s = TestDriver.Create(CharacterIds.WuSong, CharacterIds.WuSong, config, -40, 40);
                s = TestDriver.Step(s, Buttons.None, Buttons.Light);
                s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 30);
                return TestDriver.FindEvent(s, FightEventType.Hit).Damage;
            }
            Assert.That(Damage(150), Is.EqualTo(Damage(100) * 3 / 2));
        }

        [Test]
        public void StartHealth_IsUsedForTheMatch()
        {
            var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LinChong, MatchConfig.Default with { P1StartHealth = 3000 });
            Assert.That(s.P1.Health, Is.EqualTo(3000));
            Assert.That(s.P2.Health, Is.EqualTo(CharacterRegistry.Get(CharacterIds.LinChong).MaxHealth));
        }
    }
}

namespace Shuihu.Core.Tests
{
    public class ChallengeBreakdownTests
    {
        [Test]
        public void Breakdown_AddsUpToTheScore()
        {
            var o = new StageOutcome(true, 6200, 33, 7, 3800);
            for (int stage = 1; stage <= ChallengeRules.StageCount; stage++)
            {
                var b = ChallengeRules.Breakdown(stage, o);
                int raw = b.Win + b.Health + b.Time + b.Combo + b.Perfect;
                Assert.That(b.Total, Is.EqualTo(raw * b.MultiplierPercent / 100));
                Assert.That(b.Total, Is.EqualTo(ChallengeRules.Score(stage, o)));
            }
        }

        [Test]
        public void Wounded_OnlyBelowAQuarterHealth()
        {
            int max = CharacterRegistry.Get(CharacterIds.WuSong).MaxHealth;
            Assert.That(ChallengeRules.WasWounded(new StageOutcome(true, max / 5, 10, 1, max - max / 5)), Is.True);
            Assert.That(ChallengeRules.WasWounded(new StageOutcome(true, max / 2, 10, 1, max / 2)), Is.False);
            Assert.That(ChallengeRules.WasWounded(new StageOutcome(true, max, 10, 1, 0)), Is.False);
        }
    }
}

namespace Shuihu.Core.Tests
{
    public class ChallengeRosterTests
    {
        [Test]
        public void Opponents_RotateThroughTheRosterEndingWithShadowWuSong()
        {
            Assert.That(ChallengeRules.StageFor(1).OpponentId, Is.EqualTo(CharacterIds.LinChong));
            Assert.That(ChallengeRules.StageFor(2).OpponentId, Is.EqualTo(CharacterIds.HuSanniang));
            Assert.That(ChallengeRules.StageFor(3).OpponentId, Is.EqualTo(CharacterIds.YanQing));
            Assert.That(ChallengeRules.StageFor(4).OpponentId, Is.EqualTo(CharacterIds.LuZhishen));
            Assert.That(ChallengeRules.StageFor(5).OpponentId, Is.EqualTo(CharacterIds.LiKui));
            Assert.That(ChallengeRules.StageFor(6).OpponentId, Is.EqualTo(CharacterIds.WuSong));
            Assert.That(ChallengeRules.StageFor(ChallengeRules.StageCount).OpponentId, Is.EqualTo(CharacterIds.WuSong), "the final bowl is Wu Song's own shadow");
        }
    }
}
