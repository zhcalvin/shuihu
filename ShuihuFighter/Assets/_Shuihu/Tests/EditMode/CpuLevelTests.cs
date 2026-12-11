using System;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>Player-facing difficulties map to genuinely different CPUs (levels 1..8).</summary>
    public class CpuLevelTests
    {
        [Test]
        public void Profiles_GetStrictlyStrongerWithLevel()
        {
            for (int level = 2; level <= CpuProfiles.MaxLevel; level++)
            {
                var weaker = CpuProfiles.For(level - 1);
                var stronger = CpuProfiles.For(level);
                Assert.That(stronger.BlockPercent, Is.GreaterThan(weaker.BlockPercent), "block " + level);
                Assert.That(stronger.AntiAirPercent, Is.GreaterThan(weaker.AntiAirPercent), "anti-air " + level);
                Assert.That(stronger.ReactionMax, Is.LessThan(weaker.ReactionMax), "reaction " + level);
                Assert.That(stronger.ComboPercent, Is.GreaterThanOrEqualTo(weaker.ComboPercent), "combo " + level);
                Assert.That(stronger.PunishPercent, Is.GreaterThanOrEqualTo(weaker.PunishPercent), "punish " + level);
            }
        }

        [Test]
        public void Easy_NeverCombos_Master_AlwaysDoes()
        {
            Assert.That(CpuProfiles.For(1).ComboPercent, Is.EqualTo(0));
            Assert.That(CpuProfiles.For(1).PunishPercent, Is.EqualTo(0));
            Assert.That(CpuProfiles.For(CpuProfiles.MaxLevel).ComboPercent, Is.EqualTo(100));
        }

        [TestCase(AiDifficulty.Easy, 1)]
        [TestCase(AiDifficulty.Normal, 3)]
        [TestCase(AiDifficulty.Hard, 5)]
        [TestCase(AiDifficulty.Master, 7)]
        public void Difficulty_MapsToLevel(AiDifficulty difficulty, int level)
        {
            Assert.That(CpuProfiles.LevelOf(difficulty), Is.EqualTo(level));
        }

        [Test]
        public void Brain_RejectsOutOfRangeLevels()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CpuBrain.Create(CpuMode.Fighter, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CpuBrain.Create(CpuMode.Fighter, CpuProfiles.MaxLevel + 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CpuProfiles.For(0));
        }

        [Test]
        public void EasyCpu_OnlyThrowsSingleHits()
        {
            int best = LongestCombo(1, seed: 5, frames: 1500);
            Assert.That(best, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void MasterCpu_ConvertsHitsIntoCombos()
        {
            int best = LongestCombo(CpuProfiles.MaxLevel, seed: 5, frames: 1500);
            Assert.That(best, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void MasterBeatsEasyMostOfTheTime()
        {
            int masterWins = 0;
            const int matches = 6;
            for (int i = 0; i < matches; i++)
            {
                var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.WuSong, MatchConfig.Default with { IntroFrames = 0 });
                var easy = CpuBrain.Create(CpuMode.Fighter, 1, (uint)(100 + i));
                var master = CpuBrain.Create(CpuMode.Fighter, CpuProfiles.MaxLevel, (uint)(200 + i));
                for (int frame = 0; frame < 60 * 60 * 8 && s.Phase != MatchPhase.MatchOver; frame++)
                {
                    var a = CpuController.Think(easy, s, 0);
                    var b = CpuController.Think(master, s, 1);
                    easy = a.Brain;
                    master = b.Brain;
                    s = FightSimulator.Step(s, a.Input, b.Input);
                }
                if (s.Winner == 1) masterWins++;
            }
            Assert.That(masterWins, Is.GreaterThanOrEqualTo(5), $"master won {masterWins}/{matches}");
        }

        /// <summary>CPU (P1) vs an idle dummy: the longest combo it lands.</summary>
        private static int LongestCombo(int level, uint seed, int frames)
        {
            var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LinChong, MatchConfig.Training);
            var cpu = CpuBrain.Create(CpuMode.Fighter, level, seed);
            int best = 0;
            for (int i = 0; i < frames; i++)
            {
                var d = CpuController.Think(cpu, s, 0);
                cpu = d.Brain;
                s = FightSimulator.Step(s, d.Input, Buttons.None);
                best = Math.Max(best, s.P2.ComboHits);
            }
            return best;
        }
    }
}
