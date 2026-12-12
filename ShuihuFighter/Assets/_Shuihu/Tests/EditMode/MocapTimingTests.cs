using System.Collections.Generic;
using NUnit.Framework;
using Shuihu.Anim;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// Mocap clips are stretched onto frame data: the clip's impact moment lands exactly on the
    /// move's first active frame, whatever the clip's own speed. Pure timing, no Unity needed.
    /// </summary>
    public class MocapTimingTests
    {
        private static readonly MocapSet Set = new MocapSet(new Dictionary<string, MocapClip>
        {
            [MocapStates.Idle] = new MocapClip("fight_idle", 2f, Loop: true),
            [MocapStates.Walk] = new MocapClip("walk", 1f, Loop: true),
            [MocapStates.Hit] = new MocapClip("hit", 0.8f),
            [MocapStates.Knockdown] = new MocapClip("knocked_down", 2f, Impacts: new[] { 0.9f }),
            [MocapStates.GetUp] = new MocapClip("get_up", 1.5f),
            ["wusong.5L"] = new MocapClip("jab", 1.0f, Impacts: new[] { 0.30f }),
            ["wusong.214L"] = new MocapClip("spin_kick", 2.0f, Start: 0.2f, End: 1.8f, Impacts: new[] { 0.7f, 1.1f }),
        });

        private static FighterState Attack(string moveId, int frame) =>
            new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.Attack, MoveId = moveId, ActionFrame = frame };

        private static MoveData Move(string id) => CharacterRegistry.Get(CharacterIds.WuSong).Move(id);

        [Test]
        public void Attack_ImpactLandsOnFirstActiveFrame()
        {
            var move = Move("wusong.5L");
            var s = MocapTiming.Sample(Attack(move.Id, move.FirstActiveFrame), Set);
            Assert.That(s.Clip, Is.EqualTo("jab"));
            Assert.That(s.Time, Is.EqualTo(0.30f).Within(1e-4f));
        }

        [Test]
        public void Attack_StartsAtClipStartAndEndsAtClipEnd()
        {
            var move = Move("wusong.214L");
            Assert.That(MocapTiming.Sample(Attack(move.Id, 1), Set).Time, Is.EqualTo(0.2f).Within(1e-4f));
            Assert.That(MocapTiming.Sample(Attack(move.Id, move.TotalFrames), Set).Time, Is.EqualTo(1.8f).Within(1e-4f));
        }

        [Test]
        public void MultiHitMove_EachImpactOnItsHitWindow()
        {
            var move = Move("wusong.214L");
            Assert.That(MocapTiming.Sample(Attack(move.Id, move.Hits[0].StartFrame), Set).Time, Is.EqualTo(0.7f).Within(1e-4f));
            Assert.That(MocapTiming.Sample(Attack(move.Id, move.Hits[1].StartFrame), Set).Time, Is.EqualTo(1.1f).Within(1e-4f));
        }

        [Test]
        public void ShotMove_ArmIsOutWhenTheBoltFlies()
        {
            // 川弩 has no strike of its own: the clip's reach peak is pinned to the frame the bolt leaves.
            var move = CharacterRegistry.Get(CharacterIds.YanQing).Move("yanqing.236L");
            var set = new MocapSet(new Dictionary<string, MocapClip>
            {
                ["yanqing.236L"] = new MocapClip("shoot", 1.0f, Impacts: new[] { 0.4f }),
            });
            var f = new FighterState
            {
                CharacterId = CharacterIds.YanQing, Action = FighterAction.Attack, MoveId = move.Id,
                ActionFrame = move.Projectile.SpawnFrame,
            };
            Assert.That(move.ContactCount, Is.EqualTo(1));
            Assert.That(move.ContactFrame(0), Is.EqualTo(move.Projectile.SpawnFrame));
            Assert.That(MocapTiming.Sample(f, set).Time, Is.EqualTo(0.4f).Within(1e-4f));
        }

        [Test]
        public void Attack_TimeNeverGoesBackwards()
        {
            var move = Move("wusong.214L");
            float last = -1f;
            for (int frame = 1; frame <= move.TotalFrames; frame++)
            {
                float t = MocapTiming.Sample(Attack(move.Id, frame), Set).Time;
                Assert.That(t, Is.GreaterThanOrEqualTo(last), "frame " + frame);
                last = t;
            }
        }

        [Test]
        public void MoveWithoutClip_ReturnsNull()
        {
            Assert.That(MocapTiming.Sample(Attack("wusong.5H", 3), Set), Is.Null);
        }

        [Test]
        public void Idle_LoopsAtRealTimeSpeed()
        {
            var f = new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.Idle, ActionFrame = 61 };
            var s = MocapTiming.Sample(f, Set);
            Assert.That(s.Clip, Is.EqualTo("fight_idle"));
            Assert.That(s.Time, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(MocapTiming.Sample(f with { ActionFrame = 181 }, Set).Time, Is.EqualTo(1f).Within(1e-4f), "wraps after 2 s");
        }

        [Test]
        public void WalkBack_PlaysTheWalkInReverse()
        {
            var fwd = new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.WalkForward, ActionFrame = 16 };
            var back = fwd with { Action = FighterAction.WalkBack };
            float a = MocapTiming.Sample(fwd, Set).Time;
            float b = MocapTiming.Sample(back, Set).Time;
            Assert.That(a + b, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Hitstun_PlaysTheWholeReactionOverTheStun()
        {
            var first = new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.Hitstun, ActionFrame = 1, StunFrames = 19 };
            var last = first with { ActionFrame = 20, StunFrames = 0 };
            Assert.That(MocapTiming.Sample(first, Set).Time, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MocapTiming.Sample(last, Set).Time, Is.EqualTo(0.8f).Within(1e-4f));
        }

        [Test]
        public void Knockdown_FallsThenGetsUpAtTheEnd()
        {
            var down = new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.Knockdown, ActionFrame = 10, StunFrames = 40, Health = 100 };
            Assert.That(MocapTiming.Sample(down, Set).Clip, Is.EqualTo("knocked_down"));

            var rising = down with { ActionFrame = 45, StunFrames = 5 };
            var s = MocapTiming.Sample(rising, Set);
            Assert.That(s.Clip, Is.EqualTo("get_up"));
            Assert.That(s.Time, Is.GreaterThan(0.5f));
        }

        [Test]
        public void KnockedOut_StaysDown()
        {
            var ko = new FighterState { CharacterId = CharacterIds.WuSong, Action = FighterAction.Knockdown, ActionFrame = 300, StunFrames = 2, Health = 0 };
            Assert.That(MocapTiming.Sample(ko, Set).Clip, Is.EqualTo("knocked_down"));
        }

        [Test]
        public void Clip_RejectsBadData()
        {
            Assert.Throws<System.ArgumentException>(() => new MocapClip("x", 0f));
            Assert.Throws<System.ArgumentException>(() => new MocapClip("x", 1f, Impacts: new[] { 1.5f }));
        }
    }
}
