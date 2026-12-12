using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>Dashes, chain routes, command normals and follow-up (target combo) moves.</summary>
    public class ComboSystemTests
    {
        private static int LuMax => TestDriver.MaxHealth(CharacterIds.LuZhishen);

        private static MatchState Far() => TestDriver.Create(p1XCm: -200, p2XCm: 200);

        // ---- Dashes ---------------------------------------------------------------------------

        [Test]
        public void DashDetector_DoubleTapForward()
        {
            var h = History(In.Fwd, In.N, In.N, In.Fwd);
            Assert.That(DashDetector.Detect(h, 1), Is.EqualTo(1));
        }

        [Test]
        public void DashDetector_DoubleTapBack()
        {
            var h = History(In.Back, In.N, In.Back);
            Assert.That(DashDetector.Detect(h, 1), Is.EqualTo(-1));
        }

        [Test]
        public void DashDetector_HeldForward_IsNotADash()
        {
            var h = History(In.Fwd, In.Fwd, In.Fwd, In.Fwd);
            Assert.That(DashDetector.Detect(h, 1), Is.EqualTo(0));
        }

        [Test]
        public void DashDetector_TapsTooFarApart_IsNotADash()
        {
            var frames = new Buttons[DashDetector.Window + 3];
            frames[0] = In.Fwd;
            frames[frames.Length - 1] = In.Fwd;
            Assert.That(DashDetector.Detect(History(frames), 1), Is.EqualTo(0));
        }

        [Test]
        public void DashDetector_RespectsFacing()
        {
            // Facing left, pressing Left twice is a forward dash.
            var h = History(In.Back, In.N, In.Back);
            Assert.That(DashDetector.Detect(h, -1), Is.EqualTo(1));
        }

        [Test]
        public void ForwardDash_CoversMoreGroundThanWalking()
        {
            var dash = TestDriver.Feed(Far(), In.N, In.Fwd, In.N, In.Fwd);
            Assert.That(dash.P1.Action, Is.EqualTo(FighterAction.Dash));
            dash = TestDriver.Run(dash, 12);

            var walk = TestDriver.Run(Far(), 15, In.Fwd);
            Assert.That(dash.P1.X, Is.GreaterThan(walk.P1.X));
        }

        [Test]
        public void ForwardDash_EndsInNeutral()
        {
            var s = TestDriver.Feed(Far(), In.N, In.Fwd, In.N, In.Fwd);
            s = TestDriver.Run(s, CharacterRegistry.Get(CharacterIds.WuSong).DashFrames + 1);
            Assert.That(FighterRules.IsGroundNeutral(s.P1), Is.True);
        }

        [Test]
        public void ForwardDash_CanBeCancelledIntoAnAttack()
        {
            var s = TestDriver.Feed(Far(), In.N, In.Fwd, In.N, In.Fwd, In.N, In.N, In.L);
            Assert.That(s.P1.Action, Is.EqualTo(FighterAction.Attack));
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5L"));
        }

        [Test]
        public void BackDash_MovesAwayAndIsBrieflyInvulnerable()
        {
            var start = Far();
            var s = TestDriver.Feed(start, In.N, In.Back, In.N, In.Back);
            Assert.That(s.P1.Action, Is.EqualTo(FighterAction.BackDash));
            Assert.That(FighterRules.IsInvulnerable(s.P1), Is.True);

            s = TestDriver.Run(s, CharacterRegistry.Get(CharacterIds.WuSong).BackDashFrames + 1);
            Assert.That(s.P1.X, Is.LessThan(start.P1.X));
            Assert.That(FighterRules.IsInvulnerable(s.P1), Is.False);
        }

        // ---- Chains, command normals and follow-ups -------------------------------------------

        [Test]
        public void LightChainsIntoHeavyOnHit()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.Down | In.L), FightEventType.Hit);
            s = TestDriver.Step(s, In.H);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 60);

            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5H"));
            Assert.That(s.P2.ComboHits, Is.EqualTo(2));
        }

        [Test]
        public void HeavyDoesNotChainIntoLight()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.H), FightEventType.Hit);
            s = TestDriver.Run(TestDriver.Step(s, In.L), 3);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5H"));
        }

        [Test]
        public void LightDoesNotChainIntoCommandNormal()
        {
            var s = TestDriver.RunUntilEvent(TestDriver.Step(TestDriver.Create(), In.L), FightEventType.Hit);
            s = TestDriver.Run(TestDriver.Step(s, In.Fwd | In.H), 3, In.Fwd);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5L"));
        }

        [TestCase(CharacterIds.WuSong, "wusong.6H")]
        [TestCase(CharacterIds.LuZhishen, "luzhishen.6H")]
        public void ForwardHeavy_IsAnOverheadCommandNormal(string character, string moveId)
        {
            var s = TestDriver.Create(p1: character, p2: CharacterIds.WuSong);
            s = TestDriver.Step(s, In.Fwd | In.H);
            Assert.That(s.P1.MoveId, Is.EqualTo(moveId));

            var move = CharacterRegistry.Get(character).Move(moveId);
            Assert.That(move.IsCommandNormal, Is.True);
            Assert.That(move.Hits[0].Props.Level, Is.EqualTo(HitLevel.Overhead));
        }

        [Test]
        public void Overhead_BeatsCrouchBlock()
        {
            // P2 faces left, so holding Down+Right is its crouch block.
            const Buttons crouchBlock = Buttons.Down | Buttons.Right;
            var s = TestDriver.Step(TestDriver.Create(), In.Fwd | In.H, crouchBlock);
            s = TestDriver.RunUntil(s, st => TestDriver.HasEvent(st, FightEventType.Hit) || TestDriver.HasEvent(st, FightEventType.Block),
                60, In.N, crouchBlock);
            Assert.That(TestDriver.HasEvent(s, FightEventType.Hit), Is.True);
        }

        [TestCase(CharacterIds.WuSong, "wusong.5H", "wusong.5HH")]
        [TestCase(CharacterIds.LuZhishen, "luzhishen.5H", "luzhishen.5HH")]
        public void FollowUp_ComesOutAfterParentConnects(string character, string parent, string followUp)
        {
            var s = TestDriver.Create(p1: character, p2: CharacterIds.WuSong);
            s = TestDriver.RunUntilEvent(TestDriver.Step(s, In.H), FightEventType.Hit);
            Assert.That(s.P1.MoveId, Is.EqualTo(parent));

            s = TestDriver.Step(s, In.H);
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 60);
            Assert.That(s.P1.MoveId, Is.EqualTo(followUp));
            Assert.That(s.P2.ComboHits, Is.EqualTo(2));
        }

        [Test]
        public void FollowUp_DoesNotComeOutOnWhiff()
        {
            var s = TestDriver.Feed(Far(), In.N, In.H);
            s = TestDriver.Run(TestDriver.Step(TestDriver.Run(s, 9), In.H), 3);
            Assert.That(s.P1.MoveId, Is.Not.EqualTo("wusong.5HH"));
        }

        [Test]
        public void FollowUp_IsNotAvailableFromNeutral()
        {
            var s = TestDriver.Step(TestDriver.Create(), In.H);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.5H"));
        }

        [Test]
        public void WuSong_SpinKick_IsAQuarterCircleBackSpecial()
        {
            var s = TestDriver.Feed(TestDriver.Create(), In.N, In.Down, In.DownBack, In.Back | In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.214L"));
            s = TestDriver.RunUntilEvent(s, FightEventType.Hit, 60);
            Assert.That(s.P2.Health, Is.LessThan(LuMax));
        }

        [Test]
        public void Validator_RejectsFollowUpWithUnknownParent()
        {
            var def = CharacterRegistry.Get(CharacterIds.WuSong);
            var broken = def with
            {
                Commands = new[] { new CommandSpec("wusong.5HH", Motion.None, ButtonCombo.Heavy, After: "wusong.nope") },
            };
            Assert.That(MoveValidator.Validate(broken), Has.Some.Contains("follow-up"));
        }

        [Test]
        public void Validator_AcceptsShippedCharacters()
        {
            foreach (var id in new[] { CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing })
            {
                Assert.That(MoveValidator.Validate(CharacterRegistry.Get(id)), Is.Empty, id);
            }
        }

        [Test]
        public void MoveList_ListsEachMoveOnceWithItsClassicInput()
        {
            var list = MoveList.For(CharacterRegistry.Get(CharacterIds.WuSong));
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var c in list)
            {
                Assert.That(c.Assisted, Is.False, c.MoveId);
                Assert.That(ids.Add(c.MoveId), Is.True, "duplicate " + c.MoveId);
            }
            Assert.That(ids, Has.Member("wusong.5HH"));
            Assert.That(ids, Has.Member("wusong.super"));
            Assert.That(list[0].MoveId, Is.EqualTo("wusong.5L"), "normals first");
            Assert.That(list[list.Count - 1].MoveId, Is.EqualTo("wusong.super"), "supers last");
        }

        private static InputHistory History(params Buttons[] newestFirst)
        {
            var h = InputHistory.Empty;
            for (int i = newestFirst.Length - 1; i >= 0; i--) h = h.Push(newestFirst[i], false);
            return h;
        }
    }
}
