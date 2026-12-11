using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>踢飞 and 弹地: wall bounces off the screen edge / stage wall, ground bounces, flying kicks.</summary>
    public class BounceTests
    {
        private static MatchState Wu(int p1XCm, int p2XCm) =>
            TestDriver.Create(CharacterIds.WuSong, CharacterIds.LinChong, MatchConfig.Training, p1XCm, p2XCm);

        private static MatchState WithPendingBounce(MatchState s, bool ground, bool wall, int vx, int vy) =>
            s with
            {
                P2 = s.P2 with
                {
                    Action = FighterAction.Launched,
                    Airborne = true,
                    Y = Units.Cm(60),
                    Vx = vx,
                    Vy = vy,
                    PendingGroundBounce = ground,
                    PendingWallBounce = wall,
                    JuggleCount = 1,
                },
            };

        [Test]
        public void GroundBounce_PopsBackUpOnceThenKnocksDown()
        {
            var s = WithPendingBounce(Wu(-40, 40), ground: true, wall: false, vx: 200, vy: -300);
            s = TestDriver.RunUntilEvent(s, FightEventType.GroundBounce, 60);

            Assert.That(s.P2.Airborne, Is.True, "bounces instead of landing");
            Assert.That(s.P2.Vy, Is.GreaterThan(0), "travels upward after the bounce");
            Assert.That(s.P2.PendingGroundBounce, Is.False, "only bounces once");

            s = TestDriver.RunUntilEvent(s, FightEventType.KnockdownLand, 120);
            Assert.That(s.P2.Action, Is.EqualTo(FighterAction.Knockdown));
        }

        [Test]
        public void WallBounce_ReversesAtTheStageWall()
        {
            var config = MatchConfig.Training;
            int wallCm = config.StageHalfWidth / Units.PerCm - 60;
            var s = WithPendingBounce(Wu(wallCm - 200, wallCm - 10), ground: false, wall: true, vx: 900, vy: 600);

            s = TestDriver.RunUntilEvent(s, FightEventType.WallBounce, 30);
            Assert.That(s.P2.Vx, Is.LessThan(0), "flies back toward the attacker");
            Assert.That(s.P2.PendingWallBounce, Is.False);
            Assert.That(s.P2.Airborne, Is.True);
        }

        [Test]
        public void WallBounce_AlsoHappensAtTheScreenEdge()
        {
            // Mid-stage: the camera's separation limit acts as the wall.
            var s = WithPendingBounce(Wu(-250, 240), ground: false, wall: true, vx: 900, vy: 600);
            s = TestDriver.RunUntilEvent(s, FightEventType.WallBounce, 30);
            Assert.That(s.P2.Vx, Is.LessThan(0));
        }

        [Test]
        public void WallBouncedFighter_CanBeJuggled()
        {
            var s = WithPendingBounce(Wu(-250, 240), ground: false, wall: true, vx: 900, vy: 600);
            s = TestDriver.RunUntilEvent(s, FightEventType.WallBounce, 30);
            Assert.That(FighterRules.CanBeStruck(s.P2), Is.True);
        }

        [Test]
        public void NoPendingBounce_LandsNormally()
        {
            var s = WithPendingBounce(Wu(-40, 40), ground: false, wall: false, vx: 0, vy: -300);
            var events = TestDriver.CollectEvents(s, 40, out _);
            Assert.That(events.Exists(e => e.Type == FightEventType.GroundBounce), Is.False);
            Assert.That(events.Exists(e => e.Type == FightEventType.KnockdownLand && e.Player == 1), Is.True);
        }

        [Test]
        public void MandarinDuckKick_LeapsAndKicksTheOpponentIntoTheWall()
        {
            // 鸳鸯脚 (214H): Wu Song leaps, the second kick sends the opponent flying into a wall bounce.
            var s = Wu(-80, 80);
            s = TestDriver.Feed(s, In.N, In.Down, In.DownBack, In.Back | In.H);
            Assert.That(s.P1.MoveId, Is.EqualTo("wusong.214H"));

            bool leapt = false;
            bool wallBounce = false;
            for (int i = 0; i < 150 && !wallBounce; i++)
            {
                s = TestDriver.Step(s);
                leapt |= s.P1.Airborne && s.P1.MoveId == "wusong.214H";
                wallBounce |= TestDriver.HasEvent(s, FightEventType.WallBounce);
            }
            Assert.That(leapt, Is.True, "flying kick leaves the ground");
            Assert.That(wallBounce, Is.True, "kicked into a wall bounce");
        }

        [TestCase(CharacterIds.WuSong, "wusong.6H")]
        [TestCase(CharacterIds.LinChong, "linchong.6H")]
        public void OverheadSlam_GroundBouncesForAJuggle(string id, string moveId)
        {
            var props = CharacterRegistry.Get(id).Move(moveId).Hits[0].Props;
            Assert.That(props.GroundBounce, Is.True);
        }

        [Test]
        public void SpearLungeHeavy_WallBounces()
        {
            var props = CharacterRegistry.Get(CharacterIds.LinChong).Move("linchong.236H").Hits[0].Props;
            Assert.That(props.WallBounce, Is.True);
        }

        [Test]
        public void Bounces_ArePartOfTheChecksum()
        {
            var s = Wu(-40, 40);
            var bounced = s with { P2 = s.P2 with { PendingWallBounce = true } };
            Assert.That(StateChecksum.Compute(bounced), Is.Not.EqualTo(StateChecksum.Compute(s)));
        }
    }
}
