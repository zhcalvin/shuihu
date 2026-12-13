using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class CombatTests
    {
        private static readonly int LuMax = TestDriver.MaxHealth(CharacterIds.LuZhishen);
        private static readonly int WuMax = TestDriver.MaxHealth(CharacterIds.WuSong);

        // Lu faces left (toward P1), so "back" for him is Right.
        private const Buttons LuStandBlock = Buttons.Right;
        private const Buttons LuCrouchBlock = Buttons.Right | Buttons.Down;

        [Test]
        public void StandingLight_HitsExactlyOnItsStartupFrame()
        {
            var s = TestDriver.Feed(TestDriver.Create(), In.N, In.L, In.N, In.N);
            Assert.That(s.P2.Health, Is.EqualTo(LuMax), "startup 4: no hit on frame 3");

            s = TestDriver.Step(s);
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - 300));
            Assert.That(s.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(s.Hitstop, Is.GreaterThan(0));
            var hit = TestDriver.FindEvent(s, FightEventType.Hit);
            Assert.That(hit.Player, Is.EqualTo(0));
            Assert.That(hit.Combo, Is.EqualTo(1));
        }

        [Test]
        public void StandingLight_FrameAdvantageMatchesData()
        {
            var onHit = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L), FightEventType.Hit);
            Assert.That(TestDriver.FrameAdvantage(onHit, 0), Is.EqualTo(4));

            var onBlock = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L, LuStandBlock),
                FightEventType.Block, p2Hold: LuStandBlock);
            Assert.That(TestDriver.FrameAdvantage(onBlock, 0, LuStandBlock), Is.EqualTo(2));
        }

        [Test]
        public void HitstopFreezesBothFighters()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L), FightEventType.Hit);
            var frozen = TestDriver.Step(s, In.Fwd, In.Fwd);
            Assert.That(frozen.P1.X, Is.EqualTo(s.P1.X));
            Assert.That(frozen.P1.ActionFrame, Is.EqualTo(s.P1.ActionFrame));
            Assert.That(frozen.P2.StunFrames, Is.EqualTo(s.P2.StunFrames));
            Assert.That(frozen.Hitstop, Is.EqualTo(s.Hitstop - 1));
        }

        [Test]
        public void StandingBlock_StopsMidButNotLow()
        {
            var mid = TestDriver.Feed(TestDriver.Create(), LuStandBlock, In.L, In.N, In.N, In.N);
            Assert.That(TestDriver.HasEvent(mid, FightEventType.Block), Is.True);
            Assert.That(mid.P2.Health, Is.EqualTo(LuMax));

            var low = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.Down | In.L, LuStandBlock),
                FightEventType.Hit, p2Hold: LuStandBlock);
            Assert.That(low.P2.Health, Is.EqualTo(LuMax - 250));
        }

        [Test]
        public void CrouchBlock_StopsLow()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.Down | In.L, LuCrouchBlock),
                FightEventType.Block, p2Hold: LuCrouchBlock);
            Assert.That(s.P2.Action, Is.EqualTo(FighterAction.Blockstun));
            Assert.That(s.P2.Crouching, Is.True);
        }

        [TestCase(LuCrouchBlock, FightEventType.Hit)]
        [TestCase(LuStandBlock, FightEventType.Block)]
        public void JumpAttack_IsOverhead(Buttons luHold, FightEventType expected)
        {
            var s = TestDriver.Create(p1XCm: -60, p2XCm: 40);
            s = s with { P1 = s.P1 with { Airborne = true, Action = FighterAction.Jump, Y = Units.Cm(60), Vy = 0, Vx = 0 } };
            s = TestDriver.Run(s, 1, Buttons.None, luHold); // let Lu settle into his guard posture
            var result = TestDriver.RunUntil(TestDriver.Step(s, In.H, luHold),
                st => TestDriver.HasEvent(st, FightEventType.Hit) || TestDriver.HasEvent(st, FightEventType.Block),
                60, Buttons.None, luHold);
            Assert.That(TestDriver.HasEvent(result, expected), Is.True);
        }

        [Test]
        public void LightCancelsIntoSpecialOnHit()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L), FightEventType.Hit);
            s = TestDriver.Feed(s, In.N, In.Down, In.DownFwd, In.Fwd | In.L);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 60);

            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.236L"));
            Assert.That(s.P2.ComboHits, Is.EqualTo(2));
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - 300 - 900));
        }

        [Test]
        public void NoCancelOnWhiff()
        {
            var s = TestDriver.Create(p1XCm: -200, p2XCm: 200);
            s = TestDriver.Feed(s, In.N, In.L, In.N, In.N, In.Down, In.DownFwd, In.Fwd | In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5L"));
            s = TestDriver.Run(s, 12);
            Assert.That(s.P1.MoveId, Is.Not.EqualTo("wusong.236L"));
        }

        [Test]
        public void ComboScaling_ReducesThirdHit()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L), FightEventType.Hit);
            s = TestDriver.RunUntilEvent(TestDriver.Step(s, In.L), FightEventType.Hit, 60);
            s = TestDriver.Feed(s, In.N, In.Down, In.DownFwd, In.Fwd | In.L);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 60);

            Assert.That(s.P2.ComboHits, Is.EqualTo(3));
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - (300 + 300 + 900 * 80 / 100)));
        }

        [Test]
        public void CounterHit_DuringStartupDealsBonusDamage()
        {
            var s = TestDriver.Create();
            var p1 = new[] { In.N, In.N, In.N, In.N, In.L, In.N, In.N, In.N };
            var p2 = new[] { In.H, In.N, In.N, In.N, In.N, In.N, In.N, In.N };
            for (int i = 0; i < p1.Length; i++) s = TestDriver.Step(s, p1[i], p2[i]);

            var hit = TestDriver.FindEvent(s, FightEventType.Hit);
            Assert.That(hit, Is.Not.Null);
            Assert.That(hit.Counter, Is.True);
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - 300 * 120 / 100));
        }

        [Test]
        public void Super_RequiresMeter()
        {
            var s = TestDriver.Feed(TestDriver.Create(), In.N, TestDriver.SuperInputs(CharacterIds.WuSong));
            // No meter: a special from inside the motion comes out instead (as in KOF / SF).
            Assert.That(s.P1.MoveId, Is.Not.EqualTo("wusong.super"));
            Assert.That(s.P1.MoveId, Does.StartWith("wusong.").And.EndWith("H"));
        }

        [Test]
        public void Super_SpendsMeterFreezesAndHitsFiveTimes()
        {
            var s = TestDriver.Create();
            s = s with { P1 = s.P1 with { Meter = CombatTuning.MeterPerBar } };
            s = TestDriver.Feed(s, In.N, TestDriver.SuperInputs(CharacterIds.WuSong));

            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.super"));
            Assert.That(s.P1.Meter, Is.EqualTo(0));
            Assert.That(s.SuperFreeze, Is.GreaterThan(0));
            Assert.That(TestDriver.HasEvent(s, FightEventType.SuperFreeze), Is.True);

            s = TestDriver.RunUntil(s, st => st.P2.Action == FighterAction.Launched, 200);
            Assert.That(s.P2.ComboHits, Is.EqualTo(5));
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - (300 + 300 + 240 + 210 + 1400 * 60 / 100)));
        }

        [Test]
        public void AssistedSpecial_DealsReducedDamage()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.S), FightEventType.Hit);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.236L"));
            Assert.That(s.P2.Health, Is.EqualTo(LuMax - 900 * 80 / 100));
        }

        [Test]
        public void DragonPunch_IsInvulnerableDuringStartup()
        {
            var s = TestDriver.Create();
            var p1 = new[] { In.N, In.N, In.N, In.N, In.N, In.N, In.N, In.Fwd, In.Down, In.DownFwd | In.L };
            var p2 = new[] { In.H };
            for (int i = 0; i < p1.Length; i++) s = TestDriver.Step(s, p1[i], i < p2.Length ? p2[i] : In.N);
            s = TestDriver.Run(s, 30);

            Assert.That(s.P1.Health, Is.EqualTo(WuMax), "Lu's 5H must whiff through the DP");
            Assert.That(s.P2.Health, Is.LessThan(LuMax));
        }

        [Test]
        public void CommandGrab_BeatsBlockButWhiffsOnAirborne()
        {
            // Wu (P2) faces left, so crouch-guard is Down+Right (standing guard would walk him out of range).
            const Buttons wuGuard = Buttons.Down | Buttons.Right;
            var blocked = TestDriver.Create(CharacterIds.LuZhishen, CharacterIds.WuSong);
            blocked = TestDriver.Feed(blocked, wuGuard, In.Down, In.DownBack, In.Back | In.L);
            blocked = TestDriver.RunUntilEvent(blocked, FightEventType.Throw, 30, Buttons.None, wuGuard);
            Assert.That(blocked.P2.Health, Is.EqualTo(WuMax - 1800));
            Assert.That(blocked.P2.Action, Is.EqualTo(FighterAction.Launched));

            var jumping = TestDriver.Create(CharacterIds.LuZhishen, CharacterIds.WuSong);
            jumping = TestDriver.Step(jumping, In.N, In.Up);
            jumping = TestDriver.Feed(jumping, In.N, In.N, In.N, In.N, In.Down, In.DownBack, In.Back | In.L);
            var events = TestDriver.CollectEvents(jumping, 40, out var end);
            Assert.That(events.Exists(e => e.Type == FightEventType.Throw), Is.False);
            Assert.That(end.P2.Health, Is.EqualTo(WuMax));
        }

        [Test]
        public void Corner_PushbackMovesAttackerInstead()
        {
            var lu = CharacterRegistry.Get(CharacterIds.LuZhishen);
            int wallCm = (TestDriver.FightConfig.StageHalfWidth - lu.GroundPushbox.W / 2) / Units.PerCm;
            var s = TestDriver.Create(p1XCm: wallCm - 80, p2XCm: wallCm);
            int wuStart = s.P1.X;
            s = TestDriver.RunUntilEvent(TestDriver.Step(s, In.L), FightEventType.Hit);
            s = TestDriver.Run(s, 20);
            Assert.That(s.P2.X, Is.EqualTo(Units.Cm(wallCm)));
            Assert.That(s.P1.X, Is.LessThan(wuStart));
        }

        [Test]
        public void Sweep_CausesHardKnockdown()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.Down | In.H), FightEventType.Hit);
            Assert.That(s.P2.Action, Is.EqualTo(FighterAction.Launched));
            s = TestDriver.RunUntilEvent(s, FightEventType.KnockdownLand, 120);
            Assert.That(s.P2.Action, Is.EqualTo(FighterAction.Knockdown));
            Assert.That(FighterRules.Hurtboxes(s.P2).Count, Is.EqualTo(0), "knocked-down fighters can't be hit");
        }
    }
}
