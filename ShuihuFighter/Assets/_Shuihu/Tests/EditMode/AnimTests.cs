using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shuihu.Anim;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class TwoBoneIkTests
    {
        private const float Eps = 1e-3f;

        private static Vec2 End(Vec2 root, float upper, float lowerRel, float l1, float l2) =>
            root + Vec2.FromDown(upper) * l1 + Vec2.FromDown(upper + lowerRel) * l2;

        [Test]
        public void ReachesTargetWithinRange()
        {
            var root = new Vec2(0f, 0f);
            var target = new Vec2(0.3f, -0.4f);
            var (upper, lower) = TwoBoneIk.Solve(root, target, 0.45f, 0.45f, +1);
            var end = End(root, upper, lower, 0.45f, 0.45f);
            Assert.That((end - target).Length, Is.LessThan(Eps));
        }

        [Test]
        public void KneeBendsForwardAndElbowBendsDown()
        {
            var (thigh, _) = TwoBoneIk.Solve(Vec2.Zero, new Vec2(0f, -0.7f), 0.45f, 0.45f, +1);
            Assert.That(Vec2.FromDown(thigh).X, Is.GreaterThan(0f), "knee should point forward");

            var (upperArm, _) = TwoBoneIk.Solve(Vec2.Zero, new Vec2(0.45f, 0f), 0.3f, 0.3f, -1);
            Assert.That(Vec2.FromDown(upperArm).Y, Is.LessThan(0f), "elbow should hang below the reach line");
        }

        [Test]
        public void OutOfReach_StretchesStraightTowardTarget()
        {
            var (upper, lower) = TwoBoneIk.Solve(Vec2.Zero, new Vec2(2f, 0f), 0.45f, 0.45f, +1);
            Assert.That(upper, Is.EqualTo(90f).Within(Eps));
            Assert.That(lower, Is.EqualTo(0f).Within(Eps));
        }

        [Test]
        public void TargetOnRoot_DoesNotProduceNaN()
        {
            var (upper, lower) = TwoBoneIk.Solve(Vec2.Zero, Vec2.Zero, 0.3f, 0.3f, -1);
            Assert.That(float.IsNaN(upper) || float.IsNaN(lower), Is.False);
        }

        [Test]
        public void RejectsNonPositiveLengths()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TwoBoneIk.Solve(Vec2.Zero, Vec2.Zero, 0f, 0.3f, 1));
        }
    }

    [TestFixture]
    public class PoseTests
    {
        private static IEnumerable<string> Characters()
        {
            foreach (var def in CharacterRegistry.All) yield return def.Id;
        }

        [Test]
        public void Blend_EndpointsMatchInputs()
        {
            var a = JointPose.Zero.With(Joint.Spine, 10f).With(Joint.PelvisY, 0.9f);
            var b = JointPose.Zero.With(Joint.Spine, 30f).With(Joint.PelvisY, 0.5f);
            Assert.That(JointPose.Blend(a, b, 0f)[Joint.Spine], Is.EqualTo(10f));
            Assert.That(JointPose.Blend(a, b, 1f)[Joint.Spine], Is.EqualTo(30f));
            Assert.That(JointPose.Blend(a, b, 0.5f)[Joint.PelvisY], Is.EqualTo(0.7f).Within(1e-5f));
        }

        [Test]
        public void With_ReturnsNewPoseAndLeavesOriginalUntouched()
        {
            var a = JointPose.Zero;
            var b = a.With(Joint.Head, 12f);
            Assert.That(a[Joint.Head], Is.EqualTo(0f));
            Assert.That(b[Joint.Head], Is.EqualTo(12f));
        }

        [Test]
        public void GroundedStance_PlantsBothFeet([ValueSource(nameof(Characters))] string id)
        {
            var profile = AnimProfiles.For(id);
            var bones = Skeleton.Forward(PoseResolver.Resolve(PoseLibrary.Stance(0), profile.Dims), profile.Dims);
            Assert.That(bones[(int)Bone.LeadShin].End.Y, Is.EqualTo(PoseLibrary.AnkleHeight).Within(0.01f));
            Assert.That(bones[(int)Bone.RearShin].End.Y, Is.EqualTo(PoseLibrary.AnkleHeight).Within(0.01f));
        }

        [Test]
        public void HandBehindShoulder_KeepsElbowLow([Values(0.2f, -0.1f)] float handX)
        {
            var dims = new SkeletonDims();
            var spec = PoseLibrary.Stance(0) with { LeadArm = LimbGoal.Reach(handX, 1.1f) };
            var bones = Skeleton.Forward(PoseResolver.Resolve(spec, dims), dims);
            var upperArm = bones[(int)Bone.LeadUpperArm];
            Assert.That(upperArm.End.Y, Is.LessThan(upperArm.Start.Y), "elbow must stay below the shoulder");
        }

        [Test]
        public void Knockdown_LiesFlat([ValueSource(nameof(Characters))] string id)
        {
            var profile = AnimProfiles.For(id);
            var f = new FighterState { CharacterId = id, Action = FighterAction.Knockdown, StunFrames = 40 };
            var bones = Skeleton.Forward(PoseSampler.Sample(f, profile), profile.Dims);
            Assert.That(bones[(int)Bone.Head].Start.Y, Is.LessThan(0.5f));
        }

        [Test]
        public void EveryMoveHasAnAnimationMapping([ValueSource(nameof(Characters))] string id)
        {
            var profile = AnimProfiles.For(id);
            foreach (var moveId in CharacterRegistry.Get(id).Moves.Keys)
            {
                Assert.That(profile.Moves.ContainsKey(moveId), Is.True, moveId + " has no MoveAnim");
            }
        }

        [Test]
        public void UnknownCharacter_Throws()
        {
            Assert.Throws<ArgumentException>(() => AnimProfiles.For("songjiang"));
        }

        /// <summary>"What you see is what hits": on every active frame the striking limb is at the hitbox.</summary>
        [Test]
        public void ActiveFrames_PutEffectorOnHitbox([ValueSource(nameof(Characters))] string id)
        {
            var profile = AnimProfiles.For(id);
            foreach (var move in CharacterRegistry.Get(id).Moves.Values)
            {
                foreach (var w in move.Hits)
                {
                    for (int frame = w.StartFrame; frame <= w.EndFrame; frame++)
                    {
                        var f = AttackState(id, move, frame);
                        var bones = Skeleton.Forward(PoseSampler.Sample(f, profile), profile.Dims);
                        var tip = Skeleton.EffectorPoint(bones, profile.Moves[move.Id].Effector);
                        float gap = DistanceToBox(tip, w.Box);
                        Assert.That(gap, Is.LessThan(0.15f), $"{move.Id} frame {frame}: effector {tip} is {gap:F2} m from its hitbox");
                    }
                }
            }
        }

        [Test]
        public void LastFrameOfMove_IsBackToNeutral([ValueSource(nameof(Characters))] string id)
        {
            var profile = AnimProfiles.For(id);
            foreach (var move in CharacterRegistry.Get(id).Moves.Values)
            {
                if (move.Posture == Posture.Airborne) continue;
                var f = AttackState(id, move, move.TotalFrames);
                var neutral = new FighterState
                {
                    CharacterId = id,
                    Action = move.Posture == Posture.Crouching ? FighterAction.Crouch : FighterAction.Idle,
                    Crouching = move.Posture == Posture.Crouching,
                };
                var a = PoseSampler.Sample(f, profile);
                var b = PoseSampler.Sample(neutral, profile);
                Assert.That(Math.Abs(a[Joint.Spine] - b[Joint.Spine]), Is.LessThan(6f), move.Id);
                Assert.That(Math.Abs(a[Joint.PelvisY] - b[Joint.PelvisY]), Is.LessThan(0.06f), move.Id);
            }
        }

        [Test]
        public void FullCpuMatch_EveryFrameProducesFinitePose()
        {
            var s = MatchFactory.Create(CharacterIds.WuSong, CharacterIds.LuZhishen, MatchConfig.Default);
            var b1 = CpuBrain.Create(CpuMode.Fighter, 5, 3);
            var b2 = CpuBrain.Create(CpuMode.Fighter, 5, 4);
            var profiles = new[] { AnimProfiles.For(s.P1.CharacterId), AnimProfiles.For(s.P2.CharacterId) };
            for (int i = 0; i < 4000 && s.Phase != MatchPhase.MatchOver; i++)
            {
                var d1 = CpuController.Think(b1, s, 0);
                var d2 = CpuController.Think(b2, s, 1);
                b1 = d1.Brain;
                b2 = d2.Brain;
                s = FightSimulator.Step(s, d1.Input, d2.Input);
                for (int p = 0; p < 2; p++)
                {
                    var pose = PoseSampler.Sample(s.Fighter(p), profiles[p]);
                    Assert.That(pose.IsFinite, Is.True, $"frame {s.Frame} P{p + 1} {s.Fighter(p).Action}");
                    foreach (var bone in Skeleton.Forward(pose, profiles[p].Dims))
                    {
                        Assert.That(bone.Start.IsFinite && bone.End.IsFinite, Is.True);
                    }
                }
            }
        }

        private static FighterState AttackState(string id, MoveData move, int frame) => new FighterState
        {
            CharacterId = id,
            Action = FighterAction.Attack,
            MoveId = move.Id,
            ActionFrame = frame,
            Airborne = move.Posture == Posture.Airborne,
            Crouching = move.Posture == Posture.Crouching,
            Y = move.Posture == Posture.Airborne ? Units.Cm(120) : 0,
        };

        private static float DistanceToBox(Vec2 p, BoxSpec box)
        {
            float x0 = box.X / (float)Units.PerMeter, x1 = (box.X + box.W) / (float)Units.PerMeter;
            float y0 = box.Y / (float)Units.PerMeter, y1 = (box.Y + box.H) / (float)Units.PerMeter;
            float dx = Math.Max(Math.Max(x0 - p.X, 0f), p.X - x1);
            float dy = Math.Max(Math.Max(y0 - p.Y, 0f), p.Y - y1);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
