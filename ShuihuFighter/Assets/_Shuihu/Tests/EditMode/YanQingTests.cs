using System;
using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// 燕青 (浪子): the 相扑 wrestler who threw 擎天柱任原 off the stage at 泰安 — a running spin
    /// throw, an anti-air throw, a throw super — plus the 川弩 crossbow he never missed with.
    /// </summary>
    public class YanQingTests
    {
        private static CharacterDef Yan => CharacterRegistry.Get(CharacterIds.YanQing);

        private static MatchState Yan1(int p1XCm, int p2XCm) =>
            TestDriver.Create(CharacterIds.YanQing, CharacterIds.WuSong, MatchConfig.Training, p1XCm, p2XCm);

        private static MatchState Spin(MatchState s, Buttons button, Buttons p2Hold = Buttons.None) =>
            TestDriver.Feed(s, p2Hold, In.N, In.N, In.Back | TestDriver.Special(button));

        private static MatchState Upend(MatchState s, Buttons button, Buttons p2Hold = Buttons.None) =>
            TestDriver.Feed(s, p2Hold, In.Fwd, In.N, In.Fwd | TestDriver.Special(button));

        private static int RunDistance(MoveData m)
        {
            int d = 0;
            for (int f = 1; f <= m.TotalFrames; f++) d += m.StepVelocityAt(f);
            return d;
        }

        private const Buttons CrouchGuard = Buttons.Down | Buttons.Right;

        [Test]
        public void PigeonSpin_HeavyRunsFurther()
        {
            var light = Yan.Move("yanqing.214L");
            var heavy = Yan.Move("yanqing.214H");
            Assert.That(light.IsThrow && heavy.IsThrow, Is.True);
            Assert.That(RunDistance(light), Is.GreaterThan(Units.Cm(60)));
            Assert.That(RunDistance(heavy), Is.GreaterThan(RunDistance(light)));
        }

        [Test]
        public void PigeonSpin_RunsInAndThrowsAGuardingOpponent()
        {
            // 170 cm apart: well outside any standing grab.
            var s = Spin(Yan1(-85, 85), In.H, CrouchGuard);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.214H"));
            var thrown = TestDriver.RunUntilEvent(s, FightEventType.Throw, 40, p2Hold: CrouchGuard);
            Assert.That(TestDriver.FindEvent(thrown, FightEventType.Throw).MoveId, Is.EqualTo("yanqing.214H"));
            Assert.That(thrown.P2.Action, Is.EqualTo(FighterAction.Launched));
        }

        [Test]
        public void PigeonSpin_MissesAJumper()
        {
            var s = Yan1(-60, 60);
            s = TestDriver.Step(s, In.N, Buttons.Up);
            s = TestDriver.Step(s, In.N, Buttons.Up);
            s = TestDriver.Step(s, In.Back | In.S, Buttons.Up);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.214L"));
            var events = TestDriver.CollectEvents(s, 20, out _);
            Assert.That(events.Exists(e => e.Type == FightEventType.Throw), Is.False);
        }

        [Test]
        public void Upend_CatchesAJumperAndTossesThemBehind()
        {
            var s = Yan1(-80, 80);
            // 武松 jumps in at 燕青.
            s = TestDriver.Step(s, Buttons.None, Buttons.Up | Buttons.Left);
            s = TestDriver.RunUntil(s, x => x.P2.Airborne && x.P2.Vy < 0 && x.P2.X - x.P1.X < Units.Cm(110), 60);
            s = Upend(s, In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.623L"));
            var caught = TestDriver.RunUntilEvent(s, FightEventType.Throw, 20);
            Assert.That(TestDriver.FindEvent(caught, FightEventType.Throw).MoveId, Is.EqualTo("yanqing.623L"));
            var landed = TestDriver.RunUntil(caught, x => x.P2.Action == FighterAction.Knockdown, 120);
            Assert.That(landed.P2.X, Is.LessThan(landed.P1.X), "thrown over his shoulder to the other side");
        }

        [Test]
        public void Upend_IgnoresGroundedOpponents()
        {
            var s = Upend(Yan1(-40, 40), In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.623L"));
            var events = TestDriver.CollectEvents(s, 30, out _);
            Assert.That(events.Exists(e => e.Type == FightEventType.Throw || e.Type == FightEventType.Hit), Is.False);
        }

        [Test]
        public void Upend_ShrugsOffAJumpAttackDuringStartup()
        {
            var move = Yan.Move("yanqing.623H");
            Assert.That(move.CatchesAirborne && move.IsThrow, Is.True);
            Assert.That(move.Invulnerable.Start, Is.EqualTo(1));
            Assert.That(move.Invulnerable.End, Is.GreaterThanOrEqualTo(move.FirstActiveFrame));
        }

        [Test]
        public void Super_IsAnInvincibleThrowThatOutdamagesEverything()
        {
            var super = Yan.Move("yanqing.super");
            Assert.That(super.IsThrow, Is.True);
            Assert.That(super.Invulnerable.Start, Is.EqualTo(1));
            int best = 0;
            foreach (var m in Yan.Moves.Values)
            {
                if (m.Kind == MoveKind.Super) continue;
                foreach (var h in m.Hits) best = Math.Max(best, h.Props.Damage);
            }
            Assert.That(super.Hits[0].Props.Damage, Is.GreaterThan(best * 3 / 2));

            var s = TestDriver.Feed(Yan1(-60, 60), CrouchGuard, TestDriver.SuperInputs(CharacterIds.YanQing));
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.super"));
            var thrown = TestDriver.RunUntilEvent(s, FightEventType.Throw, 120, p2Hold: CrouchGuard);
            Assert.That(TestDriver.FindEvent(thrown, FightEventType.Throw).MoveId, Is.EqualTo("yanqing.super"));
        }

        [Test]
        public void ThrowsReachNoFurtherThanAnArm_NoRope()
        {
            // Only 扈三娘's lasso draws a rope; his throws are all hands-on.
            foreach (var id in new[] { "yanqing.214L", "yanqing.214H", "yanqing.623L", "yanqing.623H", "yanqing.super" })
            {
                var w = Yan.Move(id).Hits[0];
                Assert.That(w.Box.X + w.Box.W, Is.LessThanOrEqualTo(Shuihu.Anim.LassoRope.ArmReach), id);
            }
        }
    }
}
