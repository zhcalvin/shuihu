using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>林冲: spear spacing character — reach, 回马枪 feint and the invincible rising spear.</summary>
    public class LinChongTests
    {
        private static CharacterDef Lin => CharacterRegistry.Get(CharacterIds.LinChong);

        private static MatchState Lin1(int p1XCm = -80, int p2XCm = 80) =>
            TestDriver.Create(CharacterIds.LinChong, CharacterIds.WuSong, MatchConfig.Training, p1XCm, p2XCm);

        [Test]
        public void LevelThrust_IsTheLongestStandingNormal()
        {
            int Reach(MoveData m) => m.Hits[0].Box.X + m.Hits[0].Box.W;
            int lin = Reach(Lin.Move("linchong.5H"));
            foreach (var def in CharacterRegistry.All)
            {
                if (def.Id == CharacterIds.LinChong) continue;
                foreach (var id in new[] { "5L", "5H" })
                {
                    Assert.That(lin, Is.GreaterThan(Reach(def.Move(def.Id + "." + id))), def.Id + "." + id);
                }
            }
        }

        [Test]
        public void LevelThrust_HitsFromOutsideWuSongsRange()
        {
            // 190 cm apart: inside 中平枪's reach, outside Wu Song's 崩拳.
            var s = TestDriver.Step(Lin1(-95, 95), In.H);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 40);
            Assert.That(s.P1.MoveId, Is.EqualTo("linchong.5H"));
            Assert.That(s.P2.Health, Is.LessThan(TestDriver.MaxHealth(CharacterIds.WuSong)));
        }

        [Test]
        public void TurningSpear_StepsBackThenThrustsForward()
        {
            var start = Lin1();
            var s = TestDriver.Feed(start, In.N, In.Down, In.DownBack, In.Back | In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("linchong.214L"));

            s = TestDriver.Run(s, 6);
            int retreated = s.P1.X;
            Assert.That(retreated, Is.LessThan(start.P1.X), "steps back first");

            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 30);
            Assert.That(s.P1.X, Is.GreaterThan(retreated), "then lunges forward");
            Assert.That(s.P2.Health, Is.LessThan(TestDriver.MaxHealth(CharacterIds.WuSong)));
        }

        [Test]
        public void TurningSpearHeavy_IsInvulnerableWhileRetreating()
        {
            var light = Lin.Move("linchong.214L");
            var heavy = Lin.Move("linchong.214H");
            Assert.That(light.Invulnerable, Is.Null);
            Assert.That(heavy.Invulnerable, Is.Not.Null);
            Assert.That(heavy.Invulnerable.Start, Is.LessThan(heavy.FirstActiveFrame));
        }

        [TestCase("linchong.623L")]
        [TestCase("linchong.623H")]
        public void RisingSpear_IsInvincibleOnStartup(string moveId)
        {
            var move = Lin.Move(moveId);
            Assert.That(move.Invulnerable.Start, Is.EqualTo(1));
            Assert.That(move.Invulnerable.End, Is.GreaterThanOrEqualTo(move.FirstActiveFrame));
        }

        [Test]
        public void SerpentLunge_CombosFromSpearJab()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(Lin1(-60, 60), In.L), FightEventType.Hit, 30);
            s = TestDriver.Feed(s, In.N, In.Down, In.DownFwd, In.Fwd | In.L);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 40);
            Assert.That(s.P1.MoveId, Is.EqualTo("linchong.236L"));
            Assert.That(s.P2.ComboHits, Is.EqualTo(2));
        }
    }
}
