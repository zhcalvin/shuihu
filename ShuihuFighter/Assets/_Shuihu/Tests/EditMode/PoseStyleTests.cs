using System;
using NUnit.Framework;
using Shuihu.Anim;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// 架势: poses must read as confident and expansive — upright chest, wide base, a living idle
    /// bounce, and strikes that pull the other hand back (大开大合) instead of hunching forward.
    /// </summary>
    public class PoseStyleTests
    {
        private static readonly string[] Characters = { CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen, CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing };

        private static BoneSegment[] Bones(FighterState f)
        {
            var profile = AnimProfiles.For(f.CharacterId);
            return Skeleton.Forward(PoseSampler.Sample(f, profile), profile.Dims);
        }

        private static FighterState Idle(string id, int frame) =>
            new FighterState { CharacterId = id, Action = FighterAction.Idle, ActionFrame = frame };

        private static FighterState Attacking(string id, string moveId)
        {
            var move = CharacterRegistry.Get(id).Move(moveId);
            return new FighterState { CharacterId = id, Action = FighterAction.Attack, MoveId = moveId, ActionFrame = move.FirstActiveFrame };
        }

        [Test]
        public void Stance_ChestUpAndWideBase([ValueSource(nameof(Characters))] string id)
        {
            var bones = Bones(Idle(id, 1));
            var torso = bones[(int)Bone.Torso];
            float lean = MathF.Atan2(torso.End.X - torso.Start.X, torso.End.Y - torso.Start.Y) * 180f / MathF.PI;
            Assert.That(lean, Is.LessThanOrEqualTo(4f), "torso must not hunch forward");

            float feet = bones[(int)Bone.LeadShin].End.X - bones[(int)Bone.RearShin].End.X;
            Assert.That(feet, Is.GreaterThanOrEqualTo(0.6f), "feet at least 60 cm apart");
        }

        [Test]
        public void Idle_BouncesRhythmicallyFromTheLegs()
        {
            float min = float.MaxValue, max = float.MinValue;
            var profile = AnimProfiles.For(CharacterIds.WuSong);
            for (int frame = 1; frame <= PoseLibrary.IdlePeriodFrames; frame++)
            {
                float y = PoseSampler.Sample(Idle(CharacterIds.WuSong, frame), profile)[Joint.PelvisY];
                min = Math.Min(min, y);
                max = Math.Max(max, y);
            }
            Assert.That(max - min, Is.GreaterThan(0.025f), "visible bounce");

            float a = PoseSampler.Sample(Idle(CharacterIds.WuSong, 7), profile)[Joint.PelvisY];
            float b = PoseSampler.Sample(Idle(CharacterIds.WuSong, 7 + PoseLibrary.IdlePeriodFrames), profile)[Joint.PelvisY];
            Assert.That(b, Is.EqualTo(a).Within(1e-4f), "loops with a fixed rhythm");

            var bones = Bones(Idle(CharacterIds.WuSong, 1));
            Assert.That(bones[(int)Bone.LeadShin].End.Y, Is.EqualTo(PoseLibrary.AnkleHeight).Within(0.01f), "feet stay planted");
        }

        [Test]
        public void UnarmedGuard_FistsUpAtChinHeight()
        {
            var bones = Bones(Idle(CharacterIds.WuSong, 1));
            var shoulder = bones[(int)Bone.LeadUpperArm].Start;
            Assert.That(bones[(int)Bone.LeadForearm].End.Y, Is.GreaterThan(shoulder.Y), "lead fist above the shoulder");
            Assert.That(bones[(int)Bone.LeadForearm].End.X, Is.GreaterThan(shoulder.X + 0.3f), "lead fist held out front");
        }

        [Test]
        public void ArmedGuard_LevelsTheSpearWithBothHands()
        {
            var bones = Bones(Idle(CharacterIds.LinChong, 1));
            var spear = bones[(int)Bone.Weapon];
            float angle = MathF.Atan2(spear.End.Y - spear.Start.Y, spear.End.X - spear.Start.X) * 180f / MathF.PI;
            Assert.That(angle, Is.InRange(-5f, 25f), "spear points at the opponent, tip slightly up");

            var rearHand = bones[(int)Bone.RearForearm].End;
            Assert.That(DistanceToSegment(rearHand, spear), Is.LessThan(0.05f), "rear hand grips the shaft");
        }

        [TestCase(CharacterIds.WuSong, "wusong.5L", true)]
        [TestCase(CharacterIds.WuSong, "wusong.236L", true)]
        [TestCase(CharacterIds.WuSong, "wusong.5H", false)]
        public void Punch_PullsTheOtherFistBack(string id, string moveId, bool leadStrikes)
        {
            var bones = Bones(Attacking(id, moveId));
            var shoulder = bones[(int)Bone.LeadUpperArm].Start;
            var other = leadStrikes ? bones[(int)Bone.RearForearm].End : bones[(int)Bone.LeadForearm].End;
            Assert.That(other.X, Is.LessThan(shoulder.X + 0.12f), "the non-striking fist chambers at the body");
        }

        [Test]
        public void Punches_StayUpright()
        {
            foreach (var moveId in new[] { "wusong.5L", "wusong.5H", "wusong.236L" })
            {
                var torso = Bones(Attacking(CharacterIds.WuSong, moveId))[(int)Bone.Torso];
                float lean = MathF.Atan2(torso.End.X - torso.Start.X, torso.End.Y - torso.Start.Y) * 180f / MathF.PI;
                Assert.That(lean, Is.LessThan(16f), moveId + " leans too far forward");
            }
        }

        private static float DistanceToSegment(Vec2 p, BoneSegment s)
        {
            var d = s.End - s.Start;
            float t = Math.Clamp(((p.X - s.Start.X) * d.X + (p.Y - s.Start.Y) * d.Y) / (d.X * d.X + d.Y * d.Y), 0f, 1f);
            return (p - (s.Start + d * t)).Length;
        }
    }
}
