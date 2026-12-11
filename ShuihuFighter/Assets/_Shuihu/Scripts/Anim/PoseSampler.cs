using System;
using Shuihu.Core;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Anim
{
    /// <summary>
    /// Turns a simulation snapshot into a skeleton pose. Pure function of <see cref="FighterState"/>, so
    /// rollback, replays and hitstop freeze the animation for free. Attacks are timed from frame data:
    /// wind-up during startup, a snap into the strike on the first active frame, a short hold, then an
    /// eased return during recovery.
    /// </summary>
    public static class PoseSampler
    {
        private const float WindupShare = 0.7f;   // part of startup spent winding up; the rest snaps forward
        private const float RecoveryHold = 0.25f; // part of recovery that holds the strike (定格)
        private const float HitstunBlendFrames = 8f;
        private const float GetUpFrames = 12f;
        private const float MaxLunge = 0.35f;     // meters the pelvis may shift to keep a strike on target
        private const float RearGripOffset = 0.40f;

        public static JointPose Sample(FighterState f, AnimProfile profile)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (profile == null) throw new ArgumentNullException(nameof(profile));

            bool armed = profile.Dims.WeaponLength > 0f;
            switch (f.Action)
            {
                case FighterAction.WalkForward: return Resolve(PoseLibrary.Walk(f.ActionFrame, 1, armed), profile);
                case FighterAction.WalkBack: return Resolve(PoseLibrary.Walk(f.ActionFrame, -1, armed), profile);
                case FighterAction.Crouch: return Resolve(PoseLibrary.Crouch(f.ActionFrame), profile);
                case FighterAction.Dash: return Resolve(PoseLibrary.Dash(f.ActionFrame), profile);
                case FighterAction.BackDash: return Resolve(PoseLibrary.BackDash(f.ActionFrame), profile);
                case FighterAction.JumpSquat:
                case FighterAction.Landing: return Resolve(PoseLibrary.Squat(), profile);
                case FighterAction.Jump: return Resolve(PoseLibrary.Jump(f.Vy), profile);
                case FighterAction.Blockstun: return Resolve(PoseLibrary.Block(f.Crouching), profile);
                case FighterAction.Launched: return Resolve(PoseLibrary.Launched(f.Vy), profile);
                case FighterAction.Hitstun: return HitstunPose(f, profile);
                case FighterAction.Knockdown: return KnockdownPose(f, profile);
                case FighterAction.Attack: return AttackPose(f, profile);
                default: return Resolve(PoseLibrary.Stance(f.ActionFrame, armed), profile);
            }
        }

        private static JointPose HitstunPose(FighterState f, AnimProfile profile)
        {
            if (f.Airborne) return Resolve(PoseLibrary.Launched(f.Vy), profile);
            var neutral = f.Crouching ? PoseLibrary.Crouch(0) : PoseLibrary.Stance(0, profile.Dims.WeaponLength > 0f);
            float t = Math.Clamp(f.StunFrames / HitstunBlendFrames, 0f, 1f);
            return JointPose.Blend(Resolve(neutral, profile), Resolve(PoseLibrary.Hit(f.Crouching), profile), t);
        }

        private static JointPose KnockdownPose(FighterState f, AnimProfile profile)
        {
            var down = Resolve(PoseLibrary.Down(), profile);
            if (f.StunFrames > GetUpFrames) return down;
            float t = 1f - f.StunFrames / GetUpFrames;
            return JointPose.Blend(down, Resolve(PoseLibrary.Crouch(0), profile), Ease.InOut(t));
        }

        private static JointPose AttackPose(FighterState f, AnimProfile profile)
        {
            var move = f.Def.Move(f.MoveId);
            var basePose = Resolve(BaseSpec(f, move, profile), profile);
            if (!profile.Moves.TryGetValue(move.Id, out var anim) || move.Hits.Count == 0) return basePose;

            var windup = Resolve(PoseLibrary.Windup(anim.Style), profile);
            int frame = f.ActionFrame;
            var hits = move.Hits;

            int first = hits[0].StartFrame;
            if (frame < first)
            {
                float u = first <= 1 ? 1f : (frame - 1f) / (first - 1f);
                if (u < WindupShare) return JointPose.Blend(basePose, windup, Ease.Out(u / WindupShare));
                return JointPose.Blend(windup, StrikePose(f, move, anim, 0, profile), (u - WindupShare) / (1f - WindupShare));
            }

            for (int i = 0; i < hits.Count; i++)
            {
                if (frame <= hits[i].EndFrame) return StrikePose(f, move, anim, i, profile);
                bool beforeNext = i + 1 < hits.Count && frame < hits[i + 1].StartFrame;
                if (!beforeNext) continue;

                // Between hits of a multi-hit move: pull back toward the wind-up, then strike again.
                float gap = (frame - hits[i].EndFrame) / (float)(hits[i + 1].StartFrame - hits[i].EndFrame);
                return gap < 0.5f
                    ? JointPose.Blend(StrikePose(f, move, anim, i, profile), windup, gap * 2f)
                    : JointPose.Blend(windup, StrikePose(f, move, anim, i + 1, profile), (gap - 0.5f) * 2f);
            }

            var last = StrikePose(f, move, anim, hits.Count - 1, profile);
            int end = move.LastActiveFrame;
            float r = move.TotalFrames <= end ? 1f : (frame - end) / (float)(move.TotalFrames - end);
            if (anim.Style == StrikeStyle.Grab && move.IsThrow && f.MoveHitConfirmed)
            {
                last = Resolve(PoseLibrary.Hoist(), profile);
            }
            if (r < RecoveryHold) return last;
            return JointPose.Blend(last, basePose, Ease.InOut((r - RecoveryHold) / (1f - RecoveryHold)));
        }

        private static PoseSpec BaseSpec(FighterState f, MoveData move, AnimProfile profile)
        {
            switch (move.Posture)
            {
                case Posture.Crouching: return PoseLibrary.Crouch(f.ActionFrame);
                case Posture.Airborne: return PoseLibrary.Jump(f.Vy);
                default: return PoseLibrary.Stance(f.ActionFrame, profile.Dims.WeaponLength > 0f);
            }
        }

        /// <summary>Strike key pose with the effector driven onto hit window <paramref name="index"/>.</summary>
        private static JointPose StrikePose(FighterState f, MoveData move, MoveAnim anim, int index, AnimProfile profile)
        {
            var box = move.Hits[index].Box;
            var target = new Vec2(
                (box.X + box.W * anim.U) / (float)Units.PerMeter,
                (box.Y + box.H * anim.V) / (float)Units.PerMeter);
            var spec = PoseLibrary.Scale(PoseLibrary.Strike(anim.Style), profile.Scale);

            for (int pass = 0; pass < 2; pass++)
            {
                var (aimed, deficit) = Aim(spec, anim.Effector, target, profile.Dims);
                spec = aimed;
                if (deficit <= 0f || f.Airborne) break;
                spec = spec with { PelvisX = spec.PelvisX + Math.Min(deficit, MaxLunge) };
            }
            return ResolveScaled(spec, profile, anim.Effector == Effector.BothHands);
        }

        /// <summary>Points the effector's limb at the target; returns how far out of reach it is.</summary>
        private static (PoseSpec Spec, float Deficit) Aim(PoseSpec s, Effector effector, Vec2 target, SkeletonDims d)
        {
            var shoulder = PoseResolver.ShoulderOf(s.PelvisX, s.PelvisY, s.Spine, d);
            var hip = new Vec2(s.PelvisX, s.PelvisY);
            switch (effector)
            {
                case Effector.LeadHand: return (s with { LeadArm = LimbGoal.Reach(target) }, Deficit(shoulder, target, d.ArmReach));
                case Effector.RearHand: return (s with { RearArm = LimbGoal.Reach(target) }, Deficit(shoulder, target, d.ArmReach));
                case Effector.LeadFoot: return (s with { LeadLeg = LimbGoal.Reach(target) }, Deficit(hip, target, d.LegReach));
                case Effector.RearFoot: return (s with { RearLeg = LimbGoal.Reach(target) }, Deficit(hip, target, d.LegReach));
                case Effector.BothHands:
                    return (s with
                    {
                        LeadArm = LimbGoal.Reach(target + new Vec2(0.04f, 0.08f)),
                        RearArm = LimbGoal.Reach(target - new Vec2(0.04f, 0.08f)),
                    }, Deficit(shoulder, target, d.ArmReach));
                default:
                {
                    // Weapon: hold it so the tip lands on the target, hands as extended as the reach allows.
                    var dir = (target - shoulder).Normalized;
                    float front = d.WeaponLength * (1f - d.WeaponGrip);
                    float handDistance = Math.Clamp((target - shoulder).Length - front, 0.15f, d.ArmReach);
                    var hand = shoulder + dir * handDistance;
                    float deficit = (target - shoulder).Length - front - d.ArmReach;
                    return (s with { LeadArm = LimbGoal.Reach(hand), Weapon = dir.AngleFromDown }, deficit);
                }
            }
        }

        private static float Deficit(Vec2 from, Vec2 target, float reach) => (target - from).Length - reach * 0.98f;

        private static JointPose Resolve(PoseSpec spec, AnimProfile profile) =>
            ResolveScaled(PoseLibrary.Scale(spec, profile.Scale), profile, false);

        /// <summary>Resolves IK; two-handed weapons get the rear hand placed on the shaft.</summary>
        private static JointPose ResolveScaled(PoseSpec spec, AnimProfile profile, bool keepRearArm)
        {
            var pose = PoseResolver.Resolve(spec, profile.Dims);
            if (profile.Dims.WeaponLength <= 0f || keepRearArm) return pose;

            var bones = Skeleton.Forward(pose.With(Joint.Root, 0f), profile.Dims);
            var hand = bones[(int)Bone.LeadForearm].End;
            var grip = hand - Vec2.FromDown(spec.Weapon) * (RearGripOffset * profile.Scale);
            return PoseResolver.Resolve(spec with { RearArm = LimbGoal.Reach(grip) }, profile.Dims);
        }
    }

    internal static class Ease
    {
        public static float Out(float t)
        {
            float k = Math.Clamp(t, 0f, 1f);
            return 1f - (1f - k) * (1f - k);
        }

        public static float InOut(float t)
        {
            float k = Math.Clamp(t, 0f, 1f);
            return k * k * (3f - 2f * k);
        }
    }
}
