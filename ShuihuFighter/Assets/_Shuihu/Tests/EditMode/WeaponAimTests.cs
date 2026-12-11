using NUnit.Framework;
using Shuihu.Anim;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>Mocap weapon moves steer the blade onto the hitbox around the active frames.</summary>
    public class WeaponAimTests
    {
        private static FighterState Lin(string moveId, int frame) => new FighterState
        {
            CharacterId = CharacterIds.LinChong, Action = FighterAction.Attack, MoveId = moveId, ActionFrame = frame,
        };

        private static MoveData Move(string id) => CharacterRegistry.Get(CharacterIds.LinChong).Move(id);

        [Test]
        public void FullyAimedOnActiveFrames()
        {
            var m = Move("linchong.2H");
            for (int frame = m.FirstActiveFrame; frame <= m.LastActiveFrame; frame++)
            {
                var aim = WeaponAim.For(Lin(m.Id, frame));
                Assert.That(aim.Weight, Is.EqualTo(1f), "frame " + frame);
                Assert.That(aim.Window, Is.SameAs(m.Hits[0]));
            }
        }

        [Test]
        public void RampsInDuringStartupAndOutDuringRecovery()
        {
            var m = Move("linchong.5H");
            Assert.That(WeaponAim.For(Lin(m.Id, 1)).Weight, Is.LessThan(0.5f));
            Assert.That(WeaponAim.For(Lin(m.Id, m.FirstActiveFrame - 2)).Weight, Is.GreaterThan(0.5f).And.LessThan(1f));
            Assert.That(WeaponAim.For(Lin(m.Id, m.LastActiveFrame + 2)).Weight, Is.GreaterThan(0.5f).And.LessThan(1f));
            Assert.That(WeaponAim.For(Lin(m.Id, m.TotalFrames)).Weight, Is.EqualTo(0f));
        }

        [Test]
        public void MultiHitMove_AimsAtTheNearestWindow()
        {
            var m = Move("linchong.super");
            var last = m.Hits[m.Hits.Count - 1];
            Assert.That(WeaponAim.For(Lin(m.Id, last.StartFrame)).Window, Is.SameAs(last));
            Assert.That(WeaponAim.For(Lin(m.Id, m.Hits[0].StartFrame)).Window, Is.SameAs(m.Hits[0]));
        }

        [Test]
        public void NotAttacking_NoAim()
        {
            var idle = new FighterState { CharacterId = CharacterIds.LinChong, Action = FighterAction.Idle };
            Assert.That(WeaponAim.For(idle).Weight, Is.EqualTo(0f));
            Assert.That(WeaponAim.For(idle).Window, Is.Null);
        }
    }
}
