using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>燕青 as the CPU: shoots the 川弩 from afar and catches jump-ins with 倒栽葱.</summary>
    public class YanQingCpuTests
    {
        [Test]
        public void ShootsFromAcrossTheScreen()
        {
            var s = TestDriver.Create(CharacterIds.YanQing, CharacterIds.WuSong, MatchConfig.Training, -250, 250);
            var brain = CpuBrain.Create(CpuMode.Fighter, 5, 11);
            int bolts = 0;
            for (int i = 0; i < 600; i++)
            {
                var d = CpuController.Think(brain, s, 0);
                brain = d.Brain;
                s = FightSimulator.Step(s, d.Input, Buttons.None);
                foreach (var p in s.Projectiles)
                {
                    if (p.Owner == 0 && p.Age == 0) bolts++;
                }
            }
            Assert.That(bolts, Is.GreaterThan(0));
        }

        [Test]
        public void MasterCpu_CatchesAJumpIn([Values(1u, 2u, 3u)] uint seed, [Values(-110, -160)] int jumpFromCm)
        {
            // 武松 (P1, scripted) jumps in at the CPU from mid range; the CPU stands still otherwise.
            var s = TestDriver.Create(CharacterIds.WuSong, CharacterIds.YanQing, MatchConfig.Training, jumpFromCm, 90);
            var brain = CpuBrain.Create(CpuMode.Fighter, CpuProfiles.MaxLevel, seed) with { Cooldown = 300 };
            FightEvent caught = null;
            for (int i = 0; i < 90 && caught == null; i++)
            {
                var d = CpuController.Think(brain, s, 1);
                brain = d.Brain;
                s = FightSimulator.Step(s, i == 0 ? Buttons.Up | Buttons.Right : Buttons.None, d.Input);
                caught = TestDriver.FindEvent(s, FightEventType.Throw);
            }
            Assert.That(caught?.MoveId, Is.EqualTo("yanqing.623L"), $"seed {seed}, jump from {jumpFromCm} cm");
            Assert.That(caught.Player, Is.EqualTo(1));
        }
    }
}
