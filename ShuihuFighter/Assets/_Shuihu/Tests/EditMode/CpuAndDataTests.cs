using System;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class CpuTests
    {
        private static int CountHits(MatchState start, CpuBrain p1Brain, CpuBrain p2Brain, int frames, Func<int, Buttons> p1Script = null)
        {
            var s = start;
            var b1 = p1Brain;
            var b2 = p2Brain;
            int hits = 0;
            for (int i = 0; i < frames; i++)
            {
                Buttons in1 = Buttons.None;
                if (p1Script != null) in1 = p1Script(i);
                else if (b1 != null)
                {
                    var d = CpuController.Think(b1, s, 0);
                    b1 = d.Brain;
                    in1 = d.Input;
                }
                var d2 = CpuController.Think(b2, s, 1);
                b2 = d2.Brain;
                s = FightSimulator.Step(s, in1, d2.Input);
                foreach (var e in s.Events)
                {
                    if (e.Type == FightEventType.Hit && e.Player == 0) hits++;
                }
            }
            return hits;
        }

        [Test]
        public void CpuFighter_LandsHitsOnIdleDummy([Values(CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing)] string character)
        {
            var s = TestDriver.Create(character, CharacterIds.LuZhishen, MatchConfig.Training, -200, 200);
            int hits = CountHits(s, CpuBrain.Create(CpuMode.Fighter, 3, 42), CpuBrain.Create(CpuMode.Idle, 1, 7), 1200);
            Assert.That(hits, Is.GreaterThan(3));
        }

        [Test]
        public void BlockDummy_BlocksEveryLowAndMid()
        {
            var s = TestDriver.Create(config: MatchConfig.Training);
            // Alternate 5L and 2L every 30 frames.
            int hits = CountHits(s, null, CpuBrain.Create(CpuMode.BlockAll, 1, 9), 300,
                i => i % 30 == 0 ? Buttons.Light : i % 30 == 15 ? Buttons.Down | Buttons.Light : (i % 30 > 15 ? Buttons.Down : Buttons.None));
            Assert.That(hits, Is.EqualTo(0));
        }

        [Test]
        public void CpuIsDeterministicForSameSeed()
        {
            var s = TestDriver.Create(config: MatchConfig.Training, p1XCm: -150, p2XCm: 150);
            int a = CountHits(s, CpuBrain.Create(CpuMode.Fighter, 4, 99), CpuBrain.Create(CpuMode.Fighter, 4, 100), 900);
            int b = CountHits(s, CpuBrain.Create(CpuMode.Fighter, 4, 99), CpuBrain.Create(CpuMode.Fighter, 4, 100), 900);
            Assert.That(a, Is.EqualTo(b));
        }

        [Test]
        public void CpuVsCpu_FullMatchCompletes([Values(1, 5)] int difficulty)
        {
            var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            var b1 = CpuBrain.Create(CpuMode.Fighter, difficulty, 11);
            var b2 = CpuBrain.Create(CpuMode.Fighter, difficulty, 22);
            int hits = 0, blocks = 0, supers = 0;
            int maxFrames = (MatchConfig.Default.RoundSeconds * 60 + 400) * 3;
            for (int i = 0; i < maxFrames && s.Phase != MatchPhase.MatchOver; i++)
            {
                var d1 = CpuController.Think(b1, s, 0);
                var d2 = CpuController.Think(b2, s, 1);
                b1 = d1.Brain;
                b2 = d2.Brain;
                s = FightSimulator.Step(s, d1.Input, d2.Input);
                foreach (var e in s.Events)
                {
                    if (e.Type == FightEventType.Hit) hits++;
                    if (e.Type == FightEventType.Block) blocks++;
                    if (e.Type == FightEventType.SuperFreeze) supers++;
                }
            }
            TestContext.WriteLine($"difficulty {difficulty}: frames={s.Frame} rounds={s.Round} score={s.P1Wins}-{s.P2Wins} hits={hits} blocks={blocks} supers={supers}");
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.MatchOver));
            Assert.That(hits, Is.GreaterThan(10));
        }

        [Test]
        public void Brain_RejectsInvalidDifficulty()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CpuBrain.Create(CpuMode.Fighter, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CpuBrain.Create(CpuMode.Fighter, CpuProfiles.MaxLevel + 1, 1));
        }

        [Test]
        public void InputPlan_ParsesTokensAndRejectsGarbage()
        {
            var plan = InputPlan.Parse("5L 5*3 2 3 6L", 1);
            Assert.That(plan.Count, Is.EqualTo(7));
            Assert.That(plan[0], Is.EqualTo(Buttons.Light));
            Assert.That(plan[6], Is.EqualTo(Buttons.Right | Buttons.Light));
            Assert.That(InputPlan.Parse("6", -1)[0], Is.EqualTo(Buttons.Left));
            Assert.Throws<FormatException>(() => InputPlan.Parse("0X", 1));
        }
    }

    [TestFixture]
    public class DataTests
    {
        [Test]
        public void AllCharactersPassValidation()
        {
            foreach (var def in CharacterRegistry.All)
            {
                var errors = MoveValidator.Validate(def);
                Assert.That(errors, Is.Empty, def.Id + ": " + string.Join("; ", errors));
            }
        }

        [Test]
        public void ValidatorCatchesBrokenMoves()
        {
            var wu = CharacterRegistry.Get(CharacterIds.WuSong);
            var broken = wu.Move("wusong.5L") with { TotalFrames = 2 };
            var moves = new System.Collections.Generic.Dictionary<string, MoveData>();
            foreach (var kv in wu.Moves) moves[kv.Key] = kv.Value;
            moves["wusong.5L"] = broken;
            var bad = wu with { Moves = moves };
            Assert.That(MoveValidator.Validate(bad), Is.Not.Empty);
        }

        [Test]
        public void RegistryRejectsUnknownIds()
        {
            Assert.Throws<ArgumentException>(() => CharacterRegistry.Get("songjiang"));
            Assert.Throws<ArgumentException>(() => CharacterRegistry.Get(CharacterIds.WuSong).Move("nope"));
        }
    }
}
