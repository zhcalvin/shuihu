using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class MovementTests
    {
        [Test]
        public void WalkForward_MovesExactlyWalkSpeedPerFrame()
        {
            var wu = CharacterRegistry.Get(CharacterIds.WuSong);
            var s = TestDriver.Create(p1XCm: -200, p2XCm: 200);
            var after = TestDriver.Run(s, 10, In.Fwd);
            Assert.That(after.P1.X - s.P1.X, Is.EqualTo(10 * wu.WalkForwardSpeed));
            Assert.That(after.P1.Action, Is.EqualTo(FighterAction.WalkForward));
        }

        [Test]
        public void WalkBack_IsBlockedByMaxSeparation()
        {
            var s = TestDriver.Create(p1XCm: -100, p2XCm: 150);
            var after = TestDriver.Run(s, 600, In.Back);
            Assert.That(after.P2.X - after.P1.X, Is.EqualTo(s.Config.MaxSeparation));
            Assert.That(after.P2.X, Is.EqualTo(s.P2.X), "idle opponent must not be dragged");
        }

        [Test]
        public void Walls_ClampFighterInsideStage()
        {
            var wu = CharacterRegistry.Get(CharacterIds.WuSong);
            var s = TestDriver.Create(p1XCm: -500, p2XCm: -400);
            var after = TestDriver.Run(s, 600, In.Back);
            Assert.That(after.P1.X, Is.EqualTo(-(s.Config.StageHalfWidth - wu.GroundPushbox.W / 2)));
        }

        [Test]
        public void Pushboxes_PreventOverlapAndPushOpponent()
        {
            var wu = CharacterRegistry.Get(CharacterIds.WuSong);
            var lu = CharacterRegistry.Get(CharacterIds.LuZhishen);
            var s = TestDriver.Create(p1XCm: -100, p2XCm: 100);
            var after = TestDriver.Run(s, 200, In.Fwd);
            int minGap = wu.GroundPushbox.W / 2 + lu.GroundPushbox.W / 2;
            Assert.That(after.P2.X - after.P1.X, Is.GreaterThanOrEqualTo(minGap));
            Assert.That(after.P2.X, Is.GreaterThan(s.P2.X), "walking into the opponent pushes them");
        }

        [Test]
        public void Jump_RisesAboveOneMeterAndLandsBackToNeutral()
        {
            var s = TestDriver.Create(p1XCm: -200, p2XCm: 200);
            int maxY = 0;
            bool jumped = false;
            bool landed = false;
            var current = TestDriver.Step(s, In.Up);
            for (int i = 0; i < 90; i++)
            {
                current = TestDriver.Step(current);
                if (current.P1.Y > maxY) maxY = current.P1.Y;
                jumped |= TestDriver.HasEvent(current, FightEventType.Jump);
                landed |= TestDriver.HasEvent(current, FightEventType.Land);
            }
            Assert.That(jumped && landed, Is.True);
            Assert.That(maxY, Is.GreaterThan(Units.Cm(100)));
            Assert.That(current.P1.Y, Is.EqualTo(0));
            Assert.That(FighterRules.IsGroundNeutral(current.P1), Is.True);
        }

        [Test]
        public void ForwardJump_CrossesOverOpponentAndFacingFlipsAfterLanding()
        {
            var s = TestDriver.Create(p1XCm: -60, p2XCm: 60);
            var upForward = In.Up | In.Fwd;
            var current = TestDriver.Step(s, upForward);
            current = TestDriver.Run(current, 90);
            Assert.That(current.P1.X, Is.GreaterThan(current.P2.X), "Wu should land behind Lu");
            Assert.That(current.P1.Facing, Is.EqualTo(-1));
            Assert.That(current.P2.Facing, Is.EqualTo(1));
        }

        [Test]
        public void Crouch_IsHeldWhileDownIsHeld()
        {
            var s = TestDriver.Create();
            var after = TestDriver.Run(s, 5, In.Down);
            Assert.That(after.P1.Action, Is.EqualTo(FighterAction.Crouch));
            Assert.That(after.P1.X, Is.EqualTo(s.P1.X));
        }
    }
}
