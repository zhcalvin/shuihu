using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class RoundTests
    {
        private static MatchState KoP2(MatchState s)
        {
            var weak = s with { P2 = s.P2 with { Health = 100 } };
            return TestDriver.RunUntilEvent(TestDriver.Step(weak, In.L), FightEventType.KO);
        }

        [Test]
        public void IntroCountsDownThenFightStarts()
        {
            var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.Intro));
            var started = TestDriver.RunUntilEvent(s, FightEventType.Fight, 300);
            Assert.That(started.Phase, Is.EqualTo(MatchPhase.Fight));

            var ignored = TestDriver.Run(s, 10, In.Fwd);
            Assert.That(ignored.P1.X, Is.EqualTo(s.P1.X), "input is ignored during the intro");
        }

        [Test]
        public void KO_EndsRoundAndAwardsWin()
        {
            var s = KoP2(TestDriver.Create());
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.RoundOver));
            Assert.That(s.P1Wins, Is.EqualTo(1));
            Assert.That(s.P2.Health, Is.EqualTo(0));
            Assert.That(s.Hitstop, Is.GreaterThanOrEqualTo(CombatTuning.KoHitstop));
        }

        [Test]
        public void NextRound_ResetsHealthAndPositionsButKeepsMeter()
        {
            var s = KoP2(TestDriver.Create());
            int meter = s.P1.Meter;
            s = TestDriver.RunUntil(s, st => st.Round == 2, 600);
            Assert.That(s.P2.Health, Is.EqualTo(TestDriver.MaxHealth(CharacterIds.LuZhishen)));
            Assert.That(s.P1.X, Is.EqualTo(-s.Config.StartDistance / 2));
            Assert.That(s.P1.Meter, Is.EqualTo(meter));
        }

        [Test]
        public void MatchEnds_AfterSecondRoundWin()
        {
            var s = TestDriver.Create();
            s = KoP2(s with { P1Wins = 1 });
            s = TestDriver.RunUntilEvent(s, FightEventType.MatchEnd, 600);
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.MatchOver));
            Assert.That(s.Winner, Is.EqualTo(0));
        }

        [Test]
        public void TimeOver_HigherHealthPercentWins()
        {
            var s = TestDriver.Create();
            s = s with { TimerFrames = 2, P1 = s.P1 with { Health = 1000 } };
            s = TestDriver.RunUntilEvent(s, FightEventType.TimeOver, 10);
            Assert.That(s.P2Wins, Is.EqualTo(1));
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.RoundOver));
        }

        [Test]
        public void Training_NeverKOsAndRefillsHealthAfterCombo()
        {
            var s = TestDriver.Create(config: MatchConfig.Training);
            // Mid-combo (not neutral) so the training refill doesn't kick in before the hit.
            s = s with { P2 = s.P2 with { Health = 1, Action = FighterAction.Hitstun, StunFrames = 30 } };
            s = TestDriver.RunUntilEvent(TestDriver.Step(s, In.L), FightEventType.Hit);
            Assert.That(s.P2.Health, Is.EqualTo(1));
            Assert.That(s.Phase, Is.EqualTo(MatchPhase.Fight));

            s = TestDriver.Run(s, 60);
            Assert.That(s.P2.Health, Is.EqualTo(TestDriver.MaxHealth(CharacterIds.LuZhishen)));
            Assert.That(s.P1.Meter, Is.EqualTo(CombatTuning.MaxMeter));
        }

        [Test]
        public void Factory_RejectsUnknownCharacter()
        {
            Assert.Throws<System.ArgumentException>(() =>
                MatchFactory.Create("unknown", CharacterIds.LuZhishen, MatchConfig.Default));
        }
    }
}
