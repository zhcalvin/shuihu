using System;

namespace Shuihu.Anim
{
    /// <summary>
    /// Degrees of freedom of the fighter skeleton. Pelvis values are meters in the local frame;
    /// everything else is degrees. Conventions:
    /// Root = whole-body pitch around the pelvis (+ = tipping forward);
    /// Spine = lean from vertical (+ = forward); Head = tilt relative to the spine;
    /// Shoulder/Hip = absolute from-down angle (see <see cref="Vec2.FromDown"/>);
    /// Elbow/Knee = angle relative to the parent bone; Weapon = absolute from-down angle.
    /// </summary>
    public enum Joint
    {
        PelvisX,
        PelvisY,
        Root,
        Spine,
        Head,
        LeadShoulder,
        LeadElbow,
        RearShoulder,
        RearElbow,
        LeadHip,
        LeadKnee,
        RearHip,
        RearKnee,
        Weapon,
    }

    /// <summary>Immutable set of joint values. All mutators return a new pose.</summary>
    public sealed class JointPose
    {
        public static readonly int Count = Enum.GetValues(typeof(Joint)).Length;
        public static readonly JointPose Zero = new JointPose(new float[Count]);

        private readonly float[] _values;

        private JointPose(float[] values) => _values = values;

        public float this[Joint joint] => _values[(int)joint];

        public bool IsFinite
        {
            get
            {
                foreach (float v in _values) if (!float.IsFinite(v)) return false;
                return true;
            }
        }

        public JointPose With(Joint joint, float value)
        {
            var copy = (float[])_values.Clone();
            copy[(int)joint] = value;
            return new JointPose(copy);
        }

        public JointPose Add(Joint joint, float delta) => With(joint, this[joint] + delta);

        public static JointPose Blend(JointPose a, JointPose b, float t)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            float k = Math.Clamp(t, 0f, 1f);
            var values = new float[Count];
            for (int i = 0; i < Count; i++) values[i] = a._values[i] + (b._values[i] - a._values[i]) * k;
            return new JointPose(values);
        }
    }

    /// <summary>Bone lengths in meters for one character (already scaled to the character's height).</summary>
    public sealed record SkeletonDims
    {
        public float Thigh { get; init; } = 0.45f;
        public float Shin { get; init; } = 0.44f;
        public float Spine { get; init; } = 0.50f;
        public float ShoulderDrop { get; init; } = 0.06f;
        public float Neck { get; init; } = 0.17f;
        public float HeadRadius { get; init; } = 0.12f;
        public float UpperArm { get; init; } = 0.31f;
        public float Forearm { get; init; } = 0.31f;
        public float Foot { get; init; } = 0.20f;
        /// <summary>0 = unarmed.</summary>
        public float WeaponLength { get; init; }
        /// <summary>Where the lead hand holds the weapon, as a fraction from its rear end.</summary>
        public float WeaponGrip { get; init; } = 0.35f;

        public float ArmReach => UpperArm + Forearm;
        public float LegReach => Thigh + Shin;

        public SkeletonDims Scaled(float k) => this with
        {
            Thigh = Thigh * k, Shin = Shin * k, Spine = Spine * k, ShoulderDrop = ShoulderDrop * k,
            Neck = Neck * k, HeadRadius = HeadRadius * k, UpperArm = UpperArm * k, Forearm = Forearm * k,
            Foot = Foot * k,
        };
    }
}
