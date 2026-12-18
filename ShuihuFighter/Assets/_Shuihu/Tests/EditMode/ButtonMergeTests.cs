using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// 绝+重 rarely lands on one frame, least of all on a touch screen. When the other button joins
    /// within a few frames, the move that the first press started becomes the 绝+重 command.
    /// </summary>
    [TestFixture]
    public class ButtonMergeTests
    {
        private static MatchState Apart() => TestDriver.Create(p1XCm: -250, p2XCm: 250);

        private static MatchState WithRage(MatchState s) => s with { P1 = s.P1 with { Meter = CombatTuning.MeterPerBar } };

        [Test]
        public void SpecialThenHeavy_BecomesTheHeavySpecial()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.S, In.S, In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.236H"));
        }

        [Test]
        public void HeavyThenSpecial_BecomesTheHeavySpecial()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.H, In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.236H"));
        }

        [Test]
        public void ForwardHeavyThenSpecial_BecomesTheForwardHeavySpecial()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.Fwd | In.H, In.Fwd | In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.623H"));
        }

        [Test]
        public void HeavyTooLate_LeavesTheLightSpecial()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.S, In.S, In.S, In.S, In.S, In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.236L"));
        }

        [Test]
        public void DownSpecialThenHeavy_WithRage_IsTheSuper()
        {
            var s = TestDriver.Feed(WithRage(Apart()), In.N, In.N, In.Down | In.S, In.Down | In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.super"));
            Assert.That(TestDriver.HasEvent(s, FightEventType.SuperFreeze), Is.True);
            Assert.That(s.P1.Meter, Is.EqualTo(0));
        }

        [Test]
        public void ALightAttack_IsNotUpgraded()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.L, In.L | In.SH);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5L"));
        }

        [Test]
        public void SuperKey_ThrowsTheSuperInOnePress()
        {
            var s = TestDriver.Feed(WithRage(Apart()), In.N, In.N, In.P);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.super"));
        }

        [Test]
        public void SuperKey_WithoutRage_DoesNothing()
        {
            var s = TestDriver.Feed(Apart(), In.N, In.N, In.P, In.P);
            Assert.That(s.P1.Action, Is.Not.EqualTo(FighterAction.Attack));
        }

        [Test]
        public void SingleButtonMoves_StayHarmlessUntilTheMergeWindowCloses()
        {
            foreach (var def in CharacterRegistry.All)
            {
                foreach (var c in def.Commands)
                {
                    if (c.Context != CommandContext.Ground || (c.Combo != ButtonCombo.Special && c.Combo != ButtonCombo.Heavy)) continue;
                    var move = def.Move(c.MoveId);
                    int firstEffect = move.ContactCount > 0 ? move.ContactFrame(0) : move.TotalFrames;
                    if (move.Launch != null) firstEffect = System.Math.Min(firstEffect, move.Launch.Frame);
                    // A merge decides before that frame's hits, launch or bolt, so frame ComboTolerance + 1 is safe.
                    Assert.That(firstEffect, Is.GreaterThan(CommandMatcher.ComboTolerance), c.MoveId);
                }
            }
        }
    }
}
