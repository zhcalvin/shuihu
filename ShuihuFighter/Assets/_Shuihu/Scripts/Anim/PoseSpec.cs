namespace Shuihu.Anim
{
    /// <summary>How a limb is posed: explicit angles, or a point for its hand/ankle to reach (IK).</summary>
    public readonly struct LimbGoal
    {
        public readonly bool IsReach;
        public readonly float A; // upper angle, or target X
        public readonly float B; // lower relative angle, or target Y

        private LimbGoal(bool isReach, float a, float b)
        {
            IsReach = isReach;
            A = a;
            B = b;
        }

        public static LimbGoal Angles(float upper, float lowerRelative) => new LimbGoal(false, upper, lowerRelative);

        /// <summary>Target in the fighter's local frame (meters, feet at origin, X forward).</summary>
        public static LimbGoal Reach(float x, float y) => new LimbGoal(true, x, y);

        public static LimbGoal Reach(Vec2 p) => new LimbGoal(true, p.X, p.Y);

        public LimbGoal Offset(float dx, float dy) => IsReach ? Reach(A + dx, B + dy) : this;
    }

    /// <summary>
    /// Authoring form of a pose: body placement plus a goal per limb. Resolved to joint angles by
    /// <see cref="PoseResolver"/>. Reach goals assume Root = 0 (IK runs before the root pitch).
    /// </summary>
    public sealed record PoseSpec
    {
        public float PelvisX { get; init; }
        public float PelvisY { get; init; } = 0.9f;
        public float Root { get; init; }
        public float Spine { get; init; }
        public float Head { get; init; }
        public LimbGoal LeadArm { get; init; } = LimbGoal.Angles(10f, 20f);
        public LimbGoal RearArm { get; init; } = LimbGoal.Angles(-5f, 20f);
        public LimbGoal LeadLeg { get; init; } = LimbGoal.Angles(5f, -5f);
        public LimbGoal RearLeg { get; init; } = LimbGoal.Angles(-5f, -5f);
        public float Weapon { get; init; } = 170f;
    }

    public static class PoseResolver
    {
        private const int KneeBend = +1;

        public static Vec2 ShoulderOf(float pelvisX, float pelvisY, float spine, SkeletonDims d) =>
            new Vec2(pelvisX, pelvisY) + Vec2.FromDown(180f - spine) * (d.Spine - d.ShoulderDrop);

        public static JointPose Resolve(PoseSpec s, SkeletonDims d)
        {
            var pelvis = new Vec2(s.PelvisX, s.PelvisY);
            var shoulder = ShoulderOf(s.PelvisX, s.PelvisY, s.Spine, d);
            var (ls, le) = Limb(s.LeadArm, shoulder, d.UpperArm, d.Forearm, ElbowBendFor(s.LeadArm, shoulder));
            var (rs, re) = Limb(s.RearArm, shoulder, d.UpperArm, d.Forearm, ElbowBendFor(s.RearArm, shoulder));
            var (lh, lk) = Limb(s.LeadLeg, pelvis, d.Thigh, d.Shin, KneeBend);
            var (rh, rk) = Limb(s.RearLeg, pelvis, d.Thigh, d.Shin, KneeBend);

            return JointPose.Zero
                .With(Joint.PelvisX, s.PelvisX).With(Joint.PelvisY, s.PelvisY)
                .With(Joint.Root, s.Root).With(Joint.Spine, s.Spine).With(Joint.Head, s.Head)
                .With(Joint.LeadShoulder, ls).With(Joint.LeadElbow, le)
                .With(Joint.RearShoulder, rs).With(Joint.RearElbow, re)
                .With(Joint.LeadHip, lh).With(Joint.LeadKnee, lk)
                .With(Joint.RearHip, rh).With(Joint.RearKnee, rk)
                .With(Joint.Weapon, s.Weapon);
        }

        /// <summary>Keeps the elbow below the shoulder→hand line whether the hand is in front or behind.</summary>
        private static int ElbowBendFor(LimbGoal g, Vec2 shoulder) => g.IsReach && g.A < shoulder.X ? +1 : -1;

        private static (float, float) Limb(LimbGoal g, Vec2 root, float l1, float l2, int bend) =>
            g.IsReach ? TwoBoneIk.Solve(root, new Vec2(g.A, g.B), l1, l2, bend) : (g.A, g.B);
    }
}
