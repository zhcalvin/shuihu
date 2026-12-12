using System.Linq;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>Any CPU guards against an incoming 川弩 bolt it has time to see.</summary>
    public class CpuProjectileTests
    {
        [Test]
        public void MasterCpu_GuardsAgainstABolt([Values(1u, 2u, 3u, 4u)] uint seed)
        {
            var s = TestDriver.Create(CharacterIds.YanQing, CharacterIds.WuSong, MatchConfig.Training, -250, 250);
            // Standing still between decisions, so only the reaction to the bolt is under test.
            var brain = CpuBrain.Create(CpuMode.Fighter, CpuProfiles.MaxLevel, seed) with { Cooldown = 300 };
            s = TestDriver.Feed(s, Buttons.None, In.Down, In.DownFwd, In.Fwd | In.L);
            FightEvent outcome = null;
            for (int i = 0; i < 120 && outcome == null; i++)
            {
                var d = CpuController.Think(brain, s, 1);
                brain = d.Brain;
                s = FightSimulator.Step(s, Buttons.None, d.Input);
                outcome = s.Events.FirstOrDefault(e => e.Player == 0 && (e.Type == FightEventType.Hit || e.Type == FightEventType.Block));
            }
            // 90% guard chance per bolt: every seed here rolls a guard.
            Assert.That(outcome?.Type, Is.EqualTo(FightEventType.Block), "seed " + seed);
        }
    }
}
