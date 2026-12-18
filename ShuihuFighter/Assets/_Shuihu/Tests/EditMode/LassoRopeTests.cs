using NUnit.Framework;
using Shuihu.Anim;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>The 红锦套索 rope drawn for long-range throws: flies out, catches, or winds back in.</summary>
    public class LassoRopeTests
    {
        private static MatchState Start(string p1, int p1XCm, int p2XCm) =>
            TestDriver.Create(p1, CharacterIds.WuSong, MatchConfig.Training, p1XCm, p2XCm);

        // 扈三娘's lasso is ←+绝; 鲁智深's 倒拔垂杨柳 is →+绝.
        private static MatchState Cast(MatchState s, Buttons button, Buttons direction = In.Back) =>
            TestDriver.Feed(s, In.N, In.N, In.N, direction | TestDriver.Special(button));

        private static int FirstActive(MatchState s) => FighterRules.CurrentMove(s.P1).Hits[0].StartFrame;

        [Test]
        public void ShortGrabsAndStrikes_HaveNoRope()
        {
            var grab = Cast(Start(CharacterIds.LuZhishen, -40, 40), In.L, In.Fwd);
            Assert.That(grab.P1.MoveId, Is.EqualTo("luzhishen.214L"));
            Assert.That(LassoRope.For(grab.P1, grab.P2).Visible, Is.False);

            var jab = TestDriver.Step(Start(CharacterIds.HuSanniang, -40, 40), In.L);
            Assert.That(LassoRope.For(jab.P1, jab.P2).Visible, Is.False);

            var idle = Start(CharacterIds.HuSanniang, -40, 40);
            Assert.That(LassoRope.For(idle.P1, idle.P2).Visible, Is.False);
        }

        [Test]
        public void Rope_FliesOutDuringStartup_FullyOutWhenActive()
        {
            // Far apart, so the cast whiffs and we see the whole flight.
            var s = Cast(Start(CharacterIds.HuSanniang, -200, 200), In.H);
            float last = LassoRope.For(s.P1, s.P2).Extension;
            Assert.That(last, Is.GreaterThan(0f));
            int active = FirstActive(s);
            while (s.P1.ActionFrame < active)
            {
                s = TestDriver.Step(s);
                float now = LassoRope.For(s.P1, s.P2).Extension;
                Assert.That(now, Is.GreaterThanOrEqualTo(last), "frame " + s.P1.ActionFrame);
                last = now;
            }
            var rope = LassoRope.For(s.P1, s.P2);
            Assert.That(rope.Extension, Is.EqualTo(1f));
            Assert.That(rope.Caught, Is.False);
            int reach = s.P1.X + FighterRules.CurrentMove(s.P1).Hits[0].Box.X + FighterRules.CurrentMove(s.P1).Hits[0].Box.W;
            Assert.That(rope.TipX, Is.EqualTo(reach), "points at the far end of the throw box");
        }

        [Test]
        public void WhiffedRope_WindsBackIn()
        {
            var s = Cast(Start(CharacterIds.HuSanniang, -200, 200), In.L);
            s = TestDriver.RunUntil(s, x => x.P1.ActionFrame > FirstActive(x) + 3, 40);
            float retracting = LassoRope.For(s.P1, s.P2).Extension;
            Assert.That(retracting, Is.LessThan(1f).And.GreaterThan(0f));
            s = TestDriver.Run(s, LassoRope.RetractFrames);
            Assert.That(LassoRope.For(s.P1, s.P2).Visible, Is.False);
        }

        [Test]
        public void CaughtRope_StaysOnTheVictimWhileTheyFly()
        {
            var s = Cast(Start(CharacterIds.HuSanniang, -110, 110), In.H);
            s = TestDriver.RunUntilEvent(s, FightEventType.Throw, 40);
            s = TestDriver.Run(s, 5);
            var rope = LassoRope.For(s.P1, s.P2);
            Assert.That(rope.Caught, Is.True);
            Assert.That(rope.Extension, Is.EqualTo(1f));
            Assert.That(rope.TipX, Is.EqualTo(s.P2.X));
            Assert.That(rope.TipY, Is.GreaterThan(s.P2.Y));

            s = TestDriver.RunUntil(s, x => x.P2.Action != FighterAction.Launched, 120);
            Assert.That(LassoRope.For(s.P1, s.P2).Caught, Is.False, "lets go once they hit the ground");
        }
    }
}
