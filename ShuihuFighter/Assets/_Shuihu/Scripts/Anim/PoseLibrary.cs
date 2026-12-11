using System;

namespace Shuihu.Anim
{
    /// <summary>
    /// Hand-authored key poses for a 1.0-scale body facing right (meters, feet at origin).
    /// Characters of other sizes are scaled with <see cref="Scale"/>. Tune numbers here; the
    /// tests guarantee feet stay planted and strikes still land on their hitboxes.
    /// </summary>
    public static class PoseLibrary
    {
        public const float AnkleHeight = 0.06f;
        private const float A = AnkleHeight;

        /// <summary>One idle bounce cycle (KOF-style 律动): the legs dip and push, the body rides on top.</summary>
        public const int IdlePeriodFrames = 36;
        private const float BounceDepth = 0.04f;

        /// <summary>
        /// Fighting stance (架势): wide base, chest up, lead fist out at chin height, rear fist cocked
        /// by the jaw. The whole body bounces with the knees on a fixed rhythm.
        /// </summary>
        public static PoseSpec Stance(int frame)
        {
            var (dip, sway) = Bounce(frame);
            return new PoseSpec
            {
                PelvisX = sway, PelvisY = 0.82f - dip, Spine = -2f + sway * 120f, Head = 6f,
                LeadArm = LimbGoal.Reach(0.40f + sway, 1.42f - dip * 0.6f),
                RearArm = LimbGoal.Reach(0.16f + sway, 1.38f - dip * 0.7f),
                LeadLeg = LimbGoal.Reach(0.36f, A), RearLeg = LimbGoal.Reach(-0.32f, A),
                Weapon = 100f,
            };
        }

        /// <summary>Stance for weapon users: both hands low on the shaft, spear leveled at the opponent.</summary>
        public static PoseSpec ArmedStance(int frame)
        {
            var (dip, sway) = Bounce(frame);
            return Stance(frame) with
            {
                Spine = 2f + sway * 120f,
                LeadArm = LimbGoal.Reach(0.32f + sway, 1.08f - dip * 0.5f),
                Weapon = 98f,
            };
        }

        /// <summary>Stance for the given body type (armed characters hold their weapon in guard).</summary>
        public static PoseSpec Stance(int frame, bool armed) => armed ? ArmedStance(frame) : Stance(frame);

        /// <summary>(knee dip in meters, small forward/back weight shift in meters) for an idle frame.</summary>
        public static (float Dip, float Sway) Bounce(int frame)
        {
            float phase = frame * (2f * MathF.PI / IdlePeriodFrames);
            float dip = BounceDepth * 0.5f * (1f - MathF.Cos(phase));
            float sway = 0.012f * MathF.Sin(phase);
            return (dip, sway);
        }

        public static PoseSpec Walk(int frame, int direction, bool armed = false)
        {
            float phase = frame * 0.22f * direction;
            float s = MathF.Sin(phase), c = MathF.Cos(phase);
            return Stance(0, armed) with
            {
                PelvisY = 0.83f - 0.025f * MathF.Abs(MathF.Sin(phase * 2f)),
                Spine = 2f + 3f * direction,
                LeadLeg = LimbGoal.Reach(0.30f + 0.13f * s, A + MathF.Max(0f, 0.09f * c)),
                RearLeg = LimbGoal.Reach(-0.28f - 0.13f * s, A + MathF.Max(0f, -0.09f * c)),
            };
        }

        public static PoseSpec Crouch(int frame)
        {
            float b = -Bounce(frame).Dip * 0.4f;
            return new PoseSpec
            {
                PelvisX = -0.02f, PelvisY = 0.55f + b, Spine = 22f, Head = -18f,
                LeadArm = LimbGoal.Reach(0.34f, 0.98f + b), RearArm = LimbGoal.Reach(0.18f, 0.90f + b),
                LeadLeg = LimbGoal.Reach(0.30f, A), RearLeg = LimbGoal.Reach(-0.26f, A),
                Weapon = 140f,
            };
        }

        /// <summary>Forward dash: a low, leaning run.</summary>
        public static PoseSpec Dash(int frame) => Walk(frame * 2, 1) with
        {
            PelvisX = 0.06f, PelvisY = 0.79f, Spine = 26f, Head = -18f,
            LeadArm = LimbGoal.Reach(0.30f, 1.08f), RearArm = LimbGoal.Reach(-0.20f, 1.00f),
        };

        /// <summary>Back dash: a short hop away, chest back, guard up.</summary>
        public static PoseSpec BackDash(int frame)
        {
            float lift = MathF.Max(0f, MathF.Sin(MathF.Min(frame, 14) / 14f * MathF.PI)) * 0.10f;
            return Stance(0) with
            {
                PelvisX = -0.06f, PelvisY = 0.84f + lift, Spine = -6f, Head = 8f,
                LeadArm = LimbGoal.Reach(0.28f, 1.40f + lift), RearArm = LimbGoal.Reach(0.16f, 1.30f + lift),
                LeadLeg = LimbGoal.Reach(0.18f, A + lift), RearLeg = LimbGoal.Reach(-0.30f, A + lift * 0.5f),
            };
        }

        public static PoseSpec Squat() => Crouch(0) with { PelvisY = 0.66f, Spine = 16f };

        /// <summary>Airborne: tucked while rising, legs extending while falling.</summary>
        public static PoseSpec Jump(int vy)
        {
            float t = Math.Clamp((1300f - vy) / 2600f, 0f, 1f);
            return new PoseSpec
            {
                PelvisY = 0.85f, Spine = 8f + 6f * t, Head = -6f,
                LeadArm = LimbGoal.Angles(70f - 20f * t, 60f), RearArm = LimbGoal.Angles(20f + 10f * t, 70f),
                LeadLeg = LimbGoal.Angles(70f - 40f * t, -110f + 70f * t),
                RearLeg = LimbGoal.Angles(10f - 20f * t, -60f + 30f * t),
                Weapon = 140f,
            };
        }

        public static PoseSpec Block(bool crouching) => crouching
            ? Crouch(0) with { Spine = 14f, LeadArm = LimbGoal.Reach(0.28f, 1.08f), RearArm = LimbGoal.Reach(0.20f, 1.00f), Weapon = 175f }
            : Stance(0) with
            {
                PelvisX = -0.04f, Spine = 2f, Head = 5f,
                LeadArm = LimbGoal.Reach(0.26f, 1.48f), RearArm = LimbGoal.Reach(0.20f, 1.36f), Weapon = 175f,
            };

        public static PoseSpec Hit(bool crouching) => crouching
            ? Crouch(0) with { Spine = 4f, Head = -26f, PelvisX = -0.06f, LeadArm = LimbGoal.Reach(0.12f, 0.78f) }
            : Stance(0) with
            {
                PelvisX = -0.08f, PelvisY = 0.82f, Spine = -14f, Head = -22f,
                LeadArm = LimbGoal.Reach(0.15f, 1.02f), RearArm = LimbGoal.Reach(-0.18f, 1.08f),
                LeadLeg = LimbGoal.Reach(0.20f, A), Weapon = 200f,
            };

        /// <summary>Tumbling through the air after a launch or throw.</summary>
        public static PoseSpec Launched(int vy)
        {
            float t = Math.Clamp((900f - vy) / 1800f, 0f, 1f);
            return new PoseSpec
            {
                PelvisY = 0.6f, Root = -30f - 45f * t, Spine = 0f, Head = 18f,
                LeadArm = LimbGoal.Angles(150f, 30f), RearArm = LimbGoal.Angles(-120f, 40f),
                LeadLeg = LimbGoal.Angles(40f, -30f), RearLeg = LimbGoal.Angles(10f, -20f),
                Weapon = 110f,
            };
        }

        /// <summary>Lying on the back.</summary>
        public static PoseSpec Down() => new PoseSpec
        {
            PelvisX = -0.3f, PelvisY = 0.14f, Root = -90f, Spine = 0f, Head = 10f,
            LeadArm = LimbGoal.Angles(30f, 10f), RearArm = LimbGoal.Angles(-20f, 10f),
            LeadLeg = LimbGoal.Angles(5f, -5f), RearLeg = LimbGoal.Angles(18f, -12f),
            Weapon = 95f,
        };

        public static PoseSpec Windup(StrikeStyle style)
        {
            switch (style)
            {
                case StrikeStyle.Jab: return Stance(0) with { Spine = -4f, LeadArm = LimbGoal.Reach(0.16f, 1.40f), RearArm = LimbGoal.Reach(0.02f, 1.20f) };
                case StrikeStyle.Straight: return Stance(0) with { PelvisX = -0.08f, Spine = -8f, Head = 10f, RearArm = LimbGoal.Reach(-0.30f, 1.18f), LeadArm = LimbGoal.Reach(0.42f, 1.36f) };
                case StrikeStyle.Rush: return Stance(0) with { PelvisX = -0.06f, PelvisY = 0.76f, Spine = -6f, Head = 10f, RearArm = LimbGoal.Reach(-0.28f, 1.10f), LeadArm = LimbGoal.Reach(-0.10f, 1.12f) };
                case StrikeStyle.Uppercut: return Squat() with { Spine = 20f, LeadArm = LimbGoal.Reach(0.20f, 0.85f) };
                case StrikeStyle.LowKick: return Crouch(0) with { LeadLeg = LimbGoal.Reach(0.15f, 0.25f) };
                case StrikeStyle.Sweep: return Crouch(0) with { PelvisY = 0.48f, Spine = 30f, LeadLeg = LimbGoal.Reach(0.10f, A) };
                case StrikeStyle.AirKick: return Jump(1300) with { LeadLeg = LimbGoal.Angles(80f, -120f) };
                case StrikeStyle.StaffPoke: return Stance(0) with { PelvisX = -0.04f, LeadArm = LimbGoal.Reach(0.05f, 1.20f), Weapon = 100f };
                case StrikeStyle.StaffLow: return Crouch(0) with { LeadArm = LimbGoal.Reach(0.10f, 0.95f), Weapon = 70f };
                case StrikeStyle.StaffSwing: return Stance(0) with { PelvisX = -0.06f, Spine = -4f, LeadArm = LimbGoal.Reach(-0.05f, 1.60f), Weapon = 210f };
                case StrikeStyle.StaffSlam: return Jump(1300) with { LeadArm = LimbGoal.Reach(0f, 1.75f), Weapon = 200f };
                case StrikeStyle.HighKick: return Stance(0) with { Spine = -10f, LeadLeg = LimbGoal.Reach(0.26f, 0.70f), LeadArm = LimbGoal.Reach(0.32f, 1.45f), RearArm = LimbGoal.Reach(-0.30f, 1.30f) };
                case StrikeStyle.StaffChop: return Stance(0) with { PelvisX = -0.05f, Spine = -8f, Head = 6f, LeadArm = LimbGoal.Reach(0.00f, 1.80f), RearArm = LimbGoal.Reach(-0.10f, 1.70f), Weapon = 195f };
                default: return Stance(0) with { LeadArm = LimbGoal.Reach(0.35f, 1.20f), RearArm = LimbGoal.Reach(0.30f, 1.10f) };
            }
        }

        /// <summary>Body of the strike pose; the sampler replaces the effector's goal with the hitbox target.</summary>
        public static PoseSpec Strike(StrikeStyle style)
        {
            switch (style)
            {
                case StrikeStyle.Jab: return Stance(0) with { PelvisX = 0.08f, Spine = 6f, Head = 0f, RearArm = LimbGoal.Reach(0.02f, 1.02f), LeadLeg = LimbGoal.Reach(0.44f, A), RearLeg = LimbGoal.Reach(-0.30f, A) };
                case StrikeStyle.Straight: return Stance(0) with { PelvisX = 0.16f, PelvisY = 0.78f, Spine = 10f, Head = -2f, LeadArm = LimbGoal.Reach(0.02f, 1.00f), LeadLeg = LimbGoal.Reach(0.58f, A), RearLeg = LimbGoal.Reach(-0.32f, A) };
                case StrikeStyle.Rush: return Stance(0) with { PelvisX = 0.24f, PelvisY = 0.74f, Spine = 12f, Head = -4f, RearArm = LimbGoal.Reach(0.04f, 0.98f), LeadLeg = LimbGoal.Reach(0.66f, A), RearLeg = LimbGoal.Reach(-0.34f, A) };
                case StrikeStyle.Uppercut: return new PoseSpec { PelvisY = 0.95f, Spine = -10f, Head = -18f, RearArm = LimbGoal.Reach(-0.20f, 1.05f), LeadLeg = LimbGoal.Angles(35f, -70f), RearLeg = LimbGoal.Angles(-10f, -5f) };
                case StrikeStyle.LowKick: return Crouch(0) with { Spine = 14f, RearLeg = LimbGoal.Reach(-0.30f, A) };
                case StrikeStyle.Sweep: return Crouch(0) with { PelvisX = 0.12f, PelvisY = 0.42f, Spine = 38f, Head = -25f, LeadArm = LimbGoal.Reach(0.45f, 0.14f), RearArm = LimbGoal.Reach(0.00f, 0.75f), RearLeg = LimbGoal.Reach(-0.25f, A) };
                case StrikeStyle.AirKick: return Jump(0) with { Spine = -8f, RearLeg = LimbGoal.Angles(-20f, -60f), LeadArm = LimbGoal.Angles(100f, 40f), RearArm = LimbGoal.Angles(-30f, 60f) };
                case StrikeStyle.StaffPoke: return Stance(0) with { PelvisX = 0.10f, Spine = 14f, LeadLeg = LimbGoal.Reach(0.36f, A), RearLeg = LimbGoal.Reach(-0.28f, A) };
                case StrikeStyle.StaffLow: return Crouch(0) with { PelvisX = 0.08f, Spine = 30f };
                case StrikeStyle.StaffSwing: return Stance(0) with { PelvisX = 0.12f, Spine = 20f, Head = -12f, LeadLeg = LimbGoal.Reach(0.38f, A), RearLeg = LimbGoal.Reach(-0.30f, A) };
                case StrikeStyle.StaffSlam: return Jump(0) with { Spine = 24f };
                case StrikeStyle.HighKick: return Stance(0) with { PelvisX = 0.02f, Spine = -20f, Head = 12f, RearLeg = LimbGoal.Reach(-0.14f, A), LeadArm = LimbGoal.Reach(0.18f, 1.48f), RearArm = LimbGoal.Reach(-0.48f, 1.30f) };
                case StrikeStyle.StaffChop: return Stance(0) with { PelvisX = 0.14f, PelvisY = 0.76f, Spine = 32f, Head = -16f, LeadLeg = LimbGoal.Reach(0.42f, A), RearLeg = LimbGoal.Reach(-0.32f, A) };
                default: return Stance(0) with { PelvisX = 0.08f, Spine = 18f };
            }
        }

        /// <summary>倒拔垂杨柳: hoisting the grabbed opponent overhead during the throw's recovery.</summary>
        public static PoseSpec Hoist() => Stance(0) with
        {
            PelvisY = 0.88f, Spine = -10f, Head = -20f,
            LeadArm = LimbGoal.Reach(0.15f, 1.90f), RearArm = LimbGoal.Reach(0.05f, 1.85f), Weapon = 175f,
        };

        /// <summary>Scales every position in a spec for a bigger or smaller body (angles are kept).</summary>
        public static PoseSpec Scale(PoseSpec s, float k) => Math.Abs(k - 1f) < 1e-4f ? s : s with
        {
            PelvisX = s.PelvisX * k, PelvisY = s.PelvisY * k,
            LeadArm = ScaleGoal(s.LeadArm, k), RearArm = ScaleGoal(s.RearArm, k),
            LeadLeg = ScaleGoal(s.LeadLeg, k), RearLeg = ScaleGoal(s.RearLeg, k),
        };

        private static LimbGoal ScaleGoal(LimbGoal g, float k) => g.IsReach ? LimbGoal.Reach(g.A * k, g.B * k) : g;

    }
}
