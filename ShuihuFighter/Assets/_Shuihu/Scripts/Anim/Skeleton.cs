namespace Shuihu.Anim
{
    public enum Bone
    {
        Torso,
        Head,
        LeadUpperArm,
        LeadForearm,
        RearUpperArm,
        RearForearm,
        LeadThigh,
        LeadShin,
        RearThigh,
        RearShin,
        LeadFoot,
        RearFoot,
        Weapon,
    }

    /// <summary>The part of the body (or weapon) that delivers a strike.</summary>
    public enum Effector
    {
        LeadHand,
        RearHand,
        BothHands,
        LeadFoot,
        RearFoot,
        WeaponTip,
    }

    /// <summary>A bone as a line segment in the fighter's local frame (meters, feet at the origin).</summary>
    public readonly struct BoneSegment
    {
        public readonly Bone Bone;
        public readonly Vec2 Start;
        public readonly Vec2 End;

        public BoneSegment(Bone bone, Vec2 start, Vec2 end)
        {
            Bone = bone;
            Start = start;
            End = end;
        }

        public float Length => (End - Start).Length;
    }

    /// <summary>Forward kinematics: joint angles → bone segments.</summary>
    public static class Skeleton
    {
        public static readonly int BoneCount = System.Enum.GetValues(typeof(Bone)).Length;

        /// <summary>Returns one segment per <see cref="Bone"/>, indexed by <c>(int)Bone</c>.</summary>
        public static BoneSegment[] Forward(JointPose p, SkeletonDims d)
        {
            var pelvis = new Vec2(p[Joint.PelvisX], p[Joint.PelvisY]);
            var spineDir = Vec2.FromDown(180f - p[Joint.Spine]);
            var neck = pelvis + spineDir * d.Spine;
            var shoulder = pelvis + spineDir * (d.Spine - d.ShoulderDrop);
            var head = neck + Vec2.FromDown(180f - p[Joint.Spine] - p[Joint.Head]) * d.Neck;

            var (leadElbow, leadHand) = Chain(shoulder, p[Joint.LeadShoulder], p[Joint.LeadElbow], d.UpperArm, d.Forearm);
            var (rearElbow, rearHand) = Chain(shoulder, p[Joint.RearShoulder], p[Joint.RearElbow], d.UpperArm, d.Forearm);
            var (leadKnee, leadAnkle) = Chain(pelvis, p[Joint.LeadHip], p[Joint.LeadKnee], d.Thigh, d.Shin);
            var (rearKnee, rearAnkle) = Chain(pelvis, p[Joint.RearHip], p[Joint.RearKnee], d.Thigh, d.Shin);
            var leadToe = leadAnkle + Vec2.FromDown(p[Joint.LeadHip] + p[Joint.LeadKnee] + 90f) * d.Foot;
            var rearToe = rearAnkle + Vec2.FromDown(p[Joint.RearHip] + p[Joint.RearKnee] + 90f) * d.Foot;

            var weaponDir = Vec2.FromDown(p[Joint.Weapon]);
            var weaponStart = leadHand - weaponDir * (d.WeaponLength * d.WeaponGrip);
            var weaponEnd = leadHand + weaponDir * (d.WeaponLength * (1f - d.WeaponGrip));

            float root = -p[Joint.Root];
            Vec2 R(Vec2 v) => root == 0f ? v : v.RotateAround(pelvis, root);

            var bones = new BoneSegment[BoneCount];
            bones[(int)Bone.Torso] = new BoneSegment(Bone.Torso, R(pelvis), R(neck));
            bones[(int)Bone.Head] = new BoneSegment(Bone.Head, R(neck), R(head));
            bones[(int)Bone.LeadUpperArm] = new BoneSegment(Bone.LeadUpperArm, R(shoulder), R(leadElbow));
            bones[(int)Bone.LeadForearm] = new BoneSegment(Bone.LeadForearm, R(leadElbow), R(leadHand));
            bones[(int)Bone.RearUpperArm] = new BoneSegment(Bone.RearUpperArm, R(shoulder), R(rearElbow));
            bones[(int)Bone.RearForearm] = new BoneSegment(Bone.RearForearm, R(rearElbow), R(rearHand));
            bones[(int)Bone.LeadThigh] = new BoneSegment(Bone.LeadThigh, R(pelvis), R(leadKnee));
            bones[(int)Bone.LeadShin] = new BoneSegment(Bone.LeadShin, R(leadKnee), R(leadAnkle));
            bones[(int)Bone.RearThigh] = new BoneSegment(Bone.RearThigh, R(pelvis), R(rearKnee));
            bones[(int)Bone.RearShin] = new BoneSegment(Bone.RearShin, R(rearKnee), R(rearAnkle));
            bones[(int)Bone.LeadFoot] = new BoneSegment(Bone.LeadFoot, R(leadAnkle), R(leadToe));
            bones[(int)Bone.RearFoot] = new BoneSegment(Bone.RearFoot, R(rearAnkle), R(rearToe));
            bones[(int)Bone.Weapon] = new BoneSegment(Bone.Weapon, R(weaponStart), R(weaponEnd));
            return bones;
        }

        public static Vec2 EffectorPoint(BoneSegment[] bones, Effector effector)
        {
            switch (effector)
            {
                case Effector.LeadHand: return bones[(int)Bone.LeadForearm].End;
                case Effector.RearHand: return bones[(int)Bone.RearForearm].End;
                case Effector.BothHands:
                    return Vec2.Lerp(bones[(int)Bone.LeadForearm].End, bones[(int)Bone.RearForearm].End, 0.5f);
                case Effector.LeadFoot: return bones[(int)Bone.LeadShin].End;
                case Effector.RearFoot: return bones[(int)Bone.RearShin].End;
                default: return bones[(int)Bone.Weapon].End;
            }
        }

        private static (Vec2 Mid, Vec2 End) Chain(Vec2 root, float upper, float lowerRelative, float l1, float l2)
        {
            var mid = root + Vec2.FromDown(upper) * l1;
            return (mid, mid + Vec2.FromDown(upper + lowerRelative) * l2);
        }
    }
}
