using Shuihu.Anim;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// "What you see is what hits" for mocap strikes: around the active frames, the fist or foot
    /// nearest the hitbox is pulled into it with two-bone IK (weight from <see cref="WeaponAim"/>).
    /// The limb is picked once per move so it never swaps sides mid-strike. Weapon users are aimed
    /// by <see cref="WeaponProp"/> instead.
    /// </summary>
    public sealed class StrikeAligner
    {
        /// <summary>The target sits this far inside the box edge, so contact reads clearly.</summary>
        private const float Inset = 0.06f;

        private readonly Limb[] _arms;
        private readonly Limb[] _legs;
        private string _lockedMove;
        private Limb _locked;

        private sealed class Limb
        {
            public Transform Root, Mid, End;
            public bool Valid => Root != null && Mid != null && End != null;
        }

        public StrikeAligner(Animator animator)
        {
            _arms = new[]
            {
                LimbOf(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                LimbOf(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand),
            };
            _legs = new[]
            {
                LimbOf(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                LimbOf(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot),
            };
        }

        public void Apply(FighterState f, AnimProfile profile)
        {
            if (f.Action != FighterAction.Attack || f.MoveId == null || !profile.Moves.TryGetValue(f.MoveId, out var anim))
            {
                _lockedMove = null;
                return;
            }
            if (anim.Effector == Effector.WeaponTip) return;
            var aim = WeaponAim.For(f);
            if (aim.Window == null || aim.Weight <= 0f) return;

            var box = Shuihu.Core.Box.Place(aim.Window.Box, f.X, f.Y, f.Facing);
            float x0 = ViewUtil.Meters(box.Left) + Inset, x1 = ViewUtil.Meters(box.Right) - Inset;
            float y0 = ViewUtil.Meters(box.Bottom) + Inset, y1 = ViewUtil.Meters(box.Top) - Inset;
            if (x1 < x0) x0 = x1 = (x0 + x1) * 0.5f;
            if (y1 < y0) y0 = y1 = (y0 + y1) * 0.5f;

            bool kick = anim.Effector == Effector.LeadFoot || anim.Effector == Effector.RearFoot;
            var limb = Pick(f.MoveId, kick ? _legs : _arms, x0, x1, y0, y1);
            if (limb == null) return;

            var p = limb.End.position;
            var target = new Vector3(Mathf.Clamp(p.x, x0, x1), Mathf.Clamp(p.y, y0, y1), p.z);
            if ((target - p).sqrMagnitude < 1e-6f) return; // already inside
            LimbIk.Solve(limb.Root, limb.Mid, limb.End, target, aim.Weight, Vector3.forward);
        }

        private Limb Pick(string moveId, Limb[] limbs, float x0, float x1, float y0, float y1)
        {
            if (_lockedMove == moveId && _locked != null) return _locked;
            Limb best = null;
            float bestGap = float.MaxValue;
            foreach (var limb in limbs)
            {
                if (!limb.Valid) continue;
                var p = limb.End.position;
                float dx = Mathf.Max(0f, Mathf.Max(x0 - p.x, p.x - x1));
                float dy = Mathf.Max(0f, Mathf.Max(y0 - p.y, p.y - y1));
                float gap = dx * dx + dy * dy;
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = limb;
                }
            }
            _lockedMove = moveId;
            _locked = best;
            return best;
        }

        private static Limb LimbOf(Animator animator, HumanBodyBones root, HumanBodyBones mid, HumanBodyBones end) => new Limb
        {
            Root = animator != null ? animator.GetBoneTransform(root) : null,
            Mid = animator != null ? animator.GetBoneTransform(mid) : null,
            End = animator != null ? animator.GetBoneTransform(end) : null,
        };
    }
}
