using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Keeps a mocap-driven body on the floor. The mocap actor's proportions differ from our models, so
    /// a retargeted clip can leave the soles below (or above) the dock. Standing: the whole model is
    /// shifted so the lowest sole sits exactly on the floor. Airborne or lying down: only lifted, so no
    /// body part sinks through the floor.
    /// </summary>
    public sealed class GroundContact
    {
        private const float MaxLift = 0.6f;
        private const float MaxDrop = 0.15f;
        /// <summary>Rough radius of limbs and head, so they rest on the floor instead of through it.</summary>
        private const float BodyRadius = 0.05f;
        private const float FloorY = 0f;

        private readonly Transform _pivot;
        private readonly Transform _model;
        private readonly Vector3 _modelRest;
        private readonly Transform[] _soles;
        private readonly Transform[] _body;
        private readonly float _soleRestHeight;
        private float _offset;

        public GroundContact(Transform pivot, Transform model, Animator animator)
        {
            _pivot = pivot;
            _model = model;
            _modelRest = model.localPosition;
            _soles = Bones(animator, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes);
            _body = Bones(animator, HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
                HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                HumanBodyBones.Chest, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm);
            // Rest pose stands on the floor: remember how high the sole bones sit then.
            _soleRestHeight = Lowest(_soles);
        }

        public bool IsValid => _soles.Length > 0;

        /// <param name="standing">True when the fighter should have its feet planted on the floor.</param>
        public void Apply(bool standing)
        {
            if (!IsValid) return;
            float delta = standing
                ? _soleRestHeight - Lowest(_soles)
                : Mathf.Max(0f, BodyRadius - Lowest(_body));
            _offset = Mathf.Clamp(_offset + delta, -MaxDrop, MaxLift);
            if (!standing && _offset < 0f) _offset = 0f;
            _model.localPosition = _modelRest + _pivot.InverseTransformDirection(Vector3.up) * _offset;
        }

        /// <summary>
        /// Procedural poses write the hips' world position every frame, so instead of offsetting the
        /// model we move the hips once, right after the retarget, to plant the soles (standing only).
        /// </summary>
        public void PlantProcedural(Transform hips, bool standing)
        {
            _offset = 0f;
            _model.localPosition = _modelRest;
            if (!IsValid) return;
            float delta = standing
                ? _soleRestHeight - Lowest(_soles)
                : Mathf.Max(0f, BodyRadius - Lowest(_body));
            hips.position += Vector3.up * Mathf.Clamp(delta, -MaxDrop, MaxLift);
        }

        /// <summary>Height above the dock (world y = 0) of the lowest of the given bones.</summary>
        private static float Lowest(Transform[] bones)
        {
            float min = float.MaxValue;
            foreach (var b in bones) min = Mathf.Min(min, b.position.y - FloorY);
            return min;
        }

        private static Transform[] Bones(Animator animator, params HumanBodyBones[] ids)
        {
            var list = new System.Collections.Generic.List<Transform>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) return list.ToArray();
            foreach (var id in ids)
            {
                var t = animator.GetBoneTransform(id);
                if (t != null) list.Add(t);
            }
            return list.ToArray();
        }
    }
}
