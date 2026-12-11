using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>扈三娘: the fastest, frailest fighter — twin sabers up close, the 红锦套索 lasso from afar.</summary>
    public class HuSanniangTests
    {
        private static CharacterDef Hu => CharacterRegistry.Get(CharacterIds.HuSanniang);
        private static int WuMax => TestDriver.MaxHealth(CharacterIds.WuSong);

        private static MatchState Hu1(int p1XCm, int p2XCm) =>
            TestDriver.Create(CharacterIds.HuSanniang, CharacterIds.WuSong, MatchConfig.Training, p1XCm, p2XCm);

        private static int Reach(MoveData m) => m.Hits[0].Box.X + m.Hits[0].Box.W;

        private static MatchState Lasso(MatchState s, Buttons button, Buttons p2Hold = Buttons.None) =>
            TestDriver.Feed(s, p2Hold, In.Down, In.DownBack, In.Back | button);

        [Test]
        public void IsTheFastestAndFrailest()
        {
            foreach (var def in CharacterRegistry.All)
            {
                if (def.Id == CharacterIds.HuSanniang) continue;
                Assert.That(Hu.WalkForwardSpeed, Is.GreaterThan(def.WalkForwardSpeed), def.Id);
                Assert.That(Hu.MaxHealth, Is.LessThan(def.MaxHealth), def.Id);
                Assert.That(Hu.Move("husanniang.5L").Hits[0].StartFrame,
                    Is.LessThanOrEqualTo(def.Move(def.Id + ".5L").Hits[0].StartFrame), def.Id);
            }
        }

        [Test]
        public void Lasso_IsAThrow_LightIsFasterHeavyReachesFurther()
        {
            var light = Hu.Move("husanniang.214L");
            var heavy = Hu.Move("husanniang.214H");
            Assert.That(light.IsThrow && heavy.IsThrow, Is.True);
            Assert.That(light.Hits[0].StartFrame, Is.LessThan(heavy.Hits[0].StartFrame));
            Assert.That(Reach(heavy), Is.GreaterThan(Reach(light)));
            Assert.That(Reach(light), Is.GreaterThan(Units.Cm(150)), "much longer than a normal grab");
        }

        [Test]
        public void Lasso_RopeIsNotPartOfHerBody()
        {
            // Hitting the rope must not hit her: only her body has hurtboxes.
            Assert.That(Hu.Move("husanniang.214L").HurtExtension, Is.Null);
            Assert.That(Hu.Move("husanniang.214H").HurtExtension, Is.Null);
        }

        [Test]
        public void HeavyLasso_CatchesFromAcrossTheScreenAndYanksTowardHer()
        {
            // 220 cm apart: far outside every normal and every other grab.
            var s = Lasso(Hu1(-110, 110), In.H);
            Assert.That(s.P1.MoveId, Is.EqualTo("husanniang.214H"));
            int before = s.P2.X - s.P1.X;

            s = TestDriver.RunUntilEvent(s, FightEventType.Throw, 40);
            Assert.That(s.P2.Health, Is.LessThan(WuMax));
            Assert.That(s.P2.Vx, Is.LessThan(0), "pulled toward her (she faces right)");

            s = TestDriver.RunUntil(s, x => !x.P2.Airborne, 120);
            int after = s.P2.X - s.P1.X;
            Assert.That(after, Is.LessThan(before), "lands closer to her");
            Assert.That(after, Is.GreaterThan(0), "still in front of her: no side switch");
        }

        [Test]
        public void Lasso_BeatsBlockButMissesJumpers()
        {
            const Buttons wuGuard = Buttons.Down | Buttons.Right;
            var blocked = Lasso(Hu1(-80, 80), In.L, wuGuard);
            blocked = TestDriver.RunUntilEvent(blocked, FightEventType.Throw, 30, Buttons.None, wuGuard);
            Assert.That(blocked.P2.Health, Is.LessThan(WuMax));
            Assert.That(blocked.P2.Action, Is.EqualTo(FighterAction.Launched));

            var jumping = TestDriver.Step(Hu1(-80, 80), In.N, In.Up);
            jumping = TestDriver.Feed(jumping, In.N, In.N, In.N, In.N, In.Down, In.DownBack, In.Back | In.L);
            var events = TestDriver.CollectEvents(jumping, 40, out var end);
            Assert.That(events.Exists(e => e.Type == FightEventType.Throw), Is.False);
            Assert.That(end.P2.Health, Is.EqualTo(WuMax));
        }

        [Test]
        public void WhiffedLasso_IsPunishable()
        {
            var heavy = Hu.Move("husanniang.214H");
            Assert.That(heavy.TotalFrames - heavy.Hits[0].EndFrame, Is.GreaterThanOrEqualTo(30));
        }

        [Test]
        public void SparrowhawkFlip_IsInvulnerableOnStartup()
        {
            foreach (var id in new[] { "husanniang.623L", "husanniang.623H" })
            {
                var m = Hu.Move(id);
                Assert.That(m.Invulnerable, Is.Not.Null, id);
                Assert.That(m.Invulnerable.Start, Is.EqualTo(1), id);
                Assert.That(m.Invulnerable.End, Is.GreaterThanOrEqualTo(m.Hits[0].StartFrame), id);
            }
        }
    }
}
