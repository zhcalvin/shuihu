using System.Collections.Generic;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class DeterminismTests
    {
        private static List<(Buttons, Buttons)> RandomInputs(uint seed, int frames)
        {
            var list = new List<(Buttons, Buttons)>(frames);
            uint rng = seed;
            Buttons a = Buttons.None, b = Buttons.None;
            for (int i = 0; i < frames; i++)
            {
                // Change inputs every few frames so motions and holds actually happen.
                if (i % 3 == 0)
                {
                    rng = DeterministicRandom.Next(rng);
                    a = (Buttons)(rng & 0x7F);
                    rng = DeterministicRandom.Next(rng);
                    b = (Buttons)(rng & 0x7F);
                }
                list.Add((a, b));
            }
            return list;
        }

        private static MatchState Play(MatchState s, List<(Buttons, Buttons)> inputs, int from, int to)
        {
            var current = s;
            for (int i = from; i < to; i++) current = FightSimulator.Step(current, inputs[i].Item1, inputs[i].Item2);
            return current;
        }

        [Test]
        public void SameInputs_ProduceIdenticalChecksums()
        {
            var inputs = RandomInputs(12345, 4000);
            var start = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            var a = Play(start, inputs, 0, inputs.Count);
            var b = Play(start, inputs, 0, inputs.Count);
            Assert.That(StateChecksum.Compute(a), Is.EqualTo(StateChecksum.Compute(b)));
            Assert.That(a.Frame, Is.EqualTo(4000));
        }

        [Test]
        public void DifferentInputs_ProduceDifferentChecksums()
        {
            var start = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            var a = Play(start, RandomInputs(1, 600), 0, 600);
            var b = Play(start, RandomInputs(2, 600), 0, 600);
            Assert.That(StateChecksum.Compute(a), Is.Not.EqualTo(StateChecksum.Compute(b)));
        }

        [Test]
        public void RollbackResimulation_MatchesStraightRun()
        {
            // Rollback netcode: keep a snapshot, simulate with a wrong prediction,
            // then rewind to the snapshot and replay with the real inputs.
            var inputs = RandomInputs(777, 900);
            var start = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            var straight = Play(start, inputs, 0, 900);

            var snapshot = Play(start, inputs, 0, 450);
            var predicted = snapshot;
            for (int i = 0; i < 8; i++) predicted = FightSimulator.Step(predicted, inputs[450 + i].Item1, Buttons.None);
            Assert.That(predicted.Frame, Is.EqualTo(458));

            var corrected = Play(snapshot, inputs, 450, 900);
            Assert.That(StateChecksum.Compute(corrected), Is.EqualTo(StateChecksum.Compute(straight)));
        }
    }
}
