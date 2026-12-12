using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// Missiles (燕青's 川弩 bolt): fired on a set frame of the move, they fly on their own and hit
    /// or are blocked once, like any strike.
    /// </summary>
    public class ProjectileTests
    {
        private static CharacterDef Yan => CharacterRegistry.Get(CharacterIds.YanQing);
        private static int WuMax => TestDriver.MaxHealth(CharacterIds.WuSong);

        private static MatchState Duel(int p1XCm, int p2XCm, MatchConfig config = null) =>
            TestDriver.Create(CharacterIds.YanQing, CharacterIds.WuSong, config ?? MatchConfig.Training, p1XCm, p2XCm);

        private static MatchState Shoot(MatchState s, Buttons button, Buttons p2Hold = Buttons.None) =>
            TestDriver.Feed(s, p2Hold, In.Down, In.DownFwd, In.Fwd | button);

        private static ProjectileSpec Bolt(string id) => Yan.Move(id).Projectile;

        private static MatchState WithBolt(MatchState s, ProjectileState bolt) =>
            s with { Projectiles = new[] { bolt } };

        [Test]
        public void Crossbow_FiresOneBoltOnItsSpawnFrame()
        {
            var spec = Bolt("yanqing.236L");
            var s = Shoot(Duel(-250, 250), In.L);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.236L"));
            s = TestDriver.RunUntil(s, x => x.P1.ActionFrame == spec.SpawnFrame - 1, 30);
            Assert.That(s.Projectiles, Is.Empty);

            s = TestDriver.Step(s);
            Assert.That(s.Projectiles.Count, Is.EqualTo(1));
            var bolt = s.Projectiles[0];
            Assert.That(bolt.Owner, Is.EqualTo(0));
            Assert.That(bolt.MoveId, Is.EqualTo("yanqing.236L"));
            Assert.That(bolt.X, Is.EqualTo(s.P1.X + spec.OffsetX));
            Assert.That(bolt.Y, Is.EqualTo(s.P1.Y + spec.OffsetY));
            Assert.That(bolt.Vx, Is.EqualTo(spec.Vx), "flies toward the opponent");
            var shot = TestDriver.FindEvent(s, FightEventType.Shot);
            Assert.That(shot?.Player, Is.EqualTo(0), "the shot is announced (crossbow sound)");
            Assert.That(shot.MoveId, Is.EqualTo("yanqing.236L"));

            var next = TestDriver.Step(s);
            Assert.That(next.Projectiles.Count, Is.EqualTo(1), "one bolt per shot");
            Assert.That(next.Projectiles[0].X, Is.EqualTo(bolt.X + spec.Vx));
        }

        [Test]
        public void HeavyBolt_FliesFaster()
        {
            Assert.That(Bolt("yanqing.236H").Vx, Is.GreaterThan(Bolt("yanqing.236L").Vx));
        }

        [Test]
        public void Bolt_CrossesTheScreenAndHits_GivingTheShooterMeter()
        {
            var s = Shoot(Duel(-250, 250, TestDriver.FightConfig), In.H);
            var hit = TestDriver.RunUntilEvent(s, FightEventType.Hit, 90);
            var e = TestDriver.FindEvent(hit, FightEventType.Hit);
            Assert.That(e.Player, Is.EqualTo(0));
            Assert.That(e.MoveId, Is.EqualTo("yanqing.236H"));
            Assert.That(hit.P2.Action, Is.EqualTo(FighterAction.Hitstun));
            Assert.That(hit.P2.Health, Is.EqualTo(WuMax - Bolt("yanqing.236H").Props.Damage));
            Assert.That(hit.P1.Meter, Is.GreaterThan(0));
            Assert.That(hit.Projectiles, Is.Empty, "a bolt hits once and is gone");
        }

        [Test]
        public void Bolt_IsBlockedStandingOrCrouching_WithChip()
        {
            foreach (var guard in new[] { Buttons.Right, Buttons.Right | Buttons.Down })
            {
                var s = Shoot(Duel(-150, 150), In.L, guard);
                var blocked = TestDriver.RunUntilEvent(s, FightEventType.Block, 90, p2Hold: guard);
                Assert.That(blocked.P2.Action, Is.EqualTo(FighterAction.Blockstun), guard.ToString());
                Assert.That(blocked.P2.Health, Is.LessThan(WuMax).And.GreaterThan(WuMax - 200), "chip damage");
                Assert.That(blocked.Projectiles, Is.Empty);
            }
        }

        [Test]
        public void Bolt_HitsACrouchingOpponent()
        {
            var s = Shoot(Duel(-150, 150), In.L, Buttons.Down);
            var hit = TestDriver.RunUntilEvent(s, FightEventType.Hit, 90, p2Hold: Buttons.Down);
            Assert.That(hit.P2.Crouching, Is.True);
        }

        [Test]
        public void ShooterHitDuringStartup_NeverFires()
        {
            var s = Duel(-40, 40);
            s = TestDriver.Step(s, In.Down);
            s = TestDriver.Step(s, In.DownFwd);
            s = TestDriver.Step(s, In.Fwd | In.L, Buttons.Light);
            Assert.That(s.P1.MoveId, Is.EqualTo("yanqing.236L"));
            for (int i = 0; i < 40; i++)
            {
                s = TestDriver.Step(s);
                Assert.That(s.Projectiles, Is.Empty, "frame " + i);
            }
        }

        [Test]
        public void BoltsFromBothSides_CancelOut()
        {
            var s = TestDriver.Create(CharacterIds.YanQing, CharacterIds.YanQing, MatchConfig.Training, -200, 200);
            // P2 faces left: its 236 is down, down-left, left.
            s = TestDriver.Step(s, In.Down, Buttons.Down);
            s = TestDriver.Step(s, In.DownFwd, Buttons.Down | Buttons.Left);
            s = TestDriver.Step(s, In.Fwd | In.L, Buttons.Left | Buttons.Light);
            var events = TestDriver.CollectEvents(s, 80, out var end);
            Assert.That(events.Exists(e => e.Type == FightEventType.Clash), Is.True);
            Assert.That(events.Exists(e => e.Type == FightEventType.Hit || e.Type == FightEventType.Block), Is.False);
            Assert.That(end.Projectiles, Is.Empty);
        }

        [Test]
        public void Bolt_ExpiresAfterItsLifetime()
        {
            var spec = Bolt("yanqing.236L");
            // Behind Wu Song, flying away from everyone.
            var s = WithBolt(Duel(-100, 100), new ProjectileState(0, "yanqing.236L", Units.Cm(200), Units.Cm(110), spec.Vx, spec.Lifetime - 2));
            s = TestDriver.Step(s);
            Assert.That(s.Projectiles.Count, Is.EqualTo(1));
            s = TestDriver.Step(s);
            Assert.That(s.Projectiles, Is.Empty);
        }

        [Test]
        public void Bolt_LeavingTheStageIsGone()
        {
            int edge = MatchConfig.Training.StageHalfWidth;
            var s = WithBolt(Duel(-100, 100), new ProjectileState(0, "yanqing.236H", edge - 10, Units.Cm(110), Bolt("yanqing.236H").Vx, 0));
            Assert.That(TestDriver.Step(s).Projectiles, Is.Empty);
        }

        [Test]
        public void NextRound_ClearsTheAir()
        {
            var s = WithBolt(Duel(-100, 100), new ProjectileState(0, "yanqing.236L", 0, 0, 100, 0));
            Assert.That(MatchFactory.NextRound(s).Projectiles, Is.Empty);
        }

        [Test]
        public void Checksum_SeesBolts()
        {
            var s = Duel(-100, 100);
            var flying = WithBolt(s, new ProjectileState(0, "yanqing.236L", 0, 0, 100, 0));
            Assert.That(StateChecksum.Compute(flying), Is.Not.EqualTo(StateChecksum.Compute(s)));
            var later = WithBolt(s, new ProjectileState(0, "yanqing.236L", 100, 0, 100, 1));
            Assert.That(StateChecksum.Compute(later), Is.Not.EqualTo(StateChecksum.Compute(flying)));
        }

        [Test]
        public void ShotMove_CountsAsActiveOnItsSpawnFrame()
        {
            var move = Yan.Move("yanqing.236L");
            Assert.That(move.Hits, Is.Empty, "the crossbow itself strikes nothing");
            Assert.That(move.FirstActiveFrame, Is.EqualTo(move.Projectile.SpawnFrame));
            Assert.That(move.LastActiveFrame, Is.EqualTo(move.Projectile.SpawnFrame));
        }
    }
}
