using System.Collections.Generic;
using Shuihu.Anim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Drives a Mixamo-named skeleton from the 2D procedural pose. Each driven bone is rotated so
    /// its rest-pose direction (bone → child joint) points along the matching 2D bone segment; twist
    /// is kept from the rest pose. Rest data is stored relative to the model pivot, so the same
    /// binding works for both facings.
    /// </summary>
    public sealed class RigRetarget
    {
        private sealed class Driven
        {
            public Transform Bone;
            public Quaternion RestRot;   // pivot-relative
            public Vector3 RestDir;      // pivot-relative unit vector to the child joint
        }

        private readonly Transform _pivot;
        private readonly Dictionary<string, Driven> _bones = new Dictionary<string, Driven>();
        private readonly Transform _hips;
        private readonly Quaternion _hipsRest;
        private readonly Transform _leftHand;
        private readonly Transform _rightHand;

        private readonly float _hipsLift;

        /// <summary>Hip joint to ankle, rest pose, world meters (used to scale the model to the pose skeleton).</summary>
        public float LegLength { get; }

        private RigRetarget(Transform pivot, Dictionary<string, Transform> byName)
        {
            _pivot = pivot;
            _hips = byName["Hips"];
            _leftHand = byName["LeftHand"];
            _rightHand = byName["RightHand"];
            _hipsRest = Quaternion.Inverse(pivot.rotation) * _hips.rotation;
            float hipJoint = (byName["LeftUpLeg"].position.y + byName["RightUpLeg"].position.y) * 0.5f - pivot.position.y;
            float ankle = byName.TryGetValue("LeftFoot", out var lf) && byName.TryGetValue("RightFoot", out var rf)
                ? (lf.position.y + rf.position.y) * 0.5f - pivot.position.y
                : 0f;
            LegLength = hipJoint - ankle;
            // The 2D pelvis is the hip joint with ankles on the ground; Mixamo's Hips sits a little higher.
            _hipsLift = _hips.position.y - pivot.position.y - hipJoint + ankle;

            Bind(byName, "Spine", "Spine1");
            Bind(byName, "Spine1", "Spine2");
            Bind(byName, "Spine2", "Neck");
            Bind(byName, "Neck", "Head");
            Bind(byName, "Head", "HeadTop_End");
            foreach (var side in new[] { "Left", "Right" })
            {
                Bind(byName, side + "Arm", side + "ForeArm");
                Bind(byName, side + "ForeArm", side + "Hand");
                Bind(byName, side + "UpLeg", side + "Leg");
                Bind(byName, side + "Leg", side + "Foot");
                Bind(byName, side + "Foot", side + "ToeBase");
            }
        }

        /// <summary>Null if the model lacks the Mixamo bones we need.</summary>
        public static RigRetarget TryBind(Transform pivot, Transform model)
        {
            var byName = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                int colon = t.name.LastIndexOf(':');
                string key = colon >= 0 ? t.name.Substring(colon + 1) : t.name;
                if (!byName.ContainsKey(key)) byName.Add(key, t);
            }
            foreach (var required in new[] { "Hips", "Spine", "Neck", "Head", "LeftArm", "RightArm", "LeftUpLeg", "RightUpLeg", "LeftHand", "RightHand" })
            {
                if (!byName.ContainsKey(required))
                {
                    Debug.LogWarning($"[Shuihu] {model.name}: missing bone '{required}', using the grey-box fighter");
                    return null;
                }
            }
            return new RigRetarget(pivot, byName);
        }

        public Transform Hand(bool right) => right ? _rightHand : _leftHand;

        public Transform Hips => _hips;

        /// <summary>Canonical model forward (+Z after correction): computed from the shoulders.</summary>
        public static Quaternion FacingCorrection(Transform model)
        {
            Transform left = null, right = null;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("LeftArm")) left = t;
                if (t.name.EndsWith("RightArm")) right = t;
            }
            if (left == null || right == null) return Quaternion.identity;
            var across = Vector3.ProjectOnPlane(right.position - left.position, Vector3.up).normalized;
            var forward = Vector3.Cross(across, Vector3.up);
            return Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
        }

        /// <param name="bones">Segments from <see cref="Skeleton.Forward"/>, in meters, fighter-local.</param>
        /// <param name="leadIsRight">Which model side plays the lead (camera-side) limbs.</param>
        public void Apply(BoneSegment[] bones, float facing, float rootPitch, bool leadIsRight)
        {
            var torso = bones[(int)Bone.Torso];
            _hips.position = _pivot.position + World(torso.Start, facing) + Vector3.up * _hipsLift;
            _hips.rotation = Quaternion.AngleAxis(-rootPitch * facing, Vector3.forward) * _pivot.rotation * _hipsRest;

            var torsoDir = Dir(torso, facing);
            Aim("Spine", Vector3.Slerp(Vector3.up, torsoDir, 0.5f));
            Aim("Spine1", torsoDir);
            Aim("Spine2", torsoDir);
            var headDir = Dir(bones[(int)Bone.Head], facing);
            Aim("Neck", Vector3.Slerp(torsoDir, headDir, 0.5f));
            Aim("Head", headDir);

            string lead = leadIsRight ? "Right" : "Left";
            string rear = leadIsRight ? "Left" : "Right";
            Aim(lead + "Arm", Dir(bones[(int)Bone.LeadUpperArm], facing));
            Aim(lead + "ForeArm", Dir(bones[(int)Bone.LeadForearm], facing));
            Aim(rear + "Arm", Dir(bones[(int)Bone.RearUpperArm], facing));
            Aim(rear + "ForeArm", Dir(bones[(int)Bone.RearForearm], facing));
            Aim(lead + "UpLeg", Dir(bones[(int)Bone.LeadThigh], facing));
            Aim(lead + "Leg", Dir(bones[(int)Bone.LeadShin], facing));
            Aim(lead + "Foot", Dir(bones[(int)Bone.LeadFoot], facing));
            Aim(rear + "UpLeg", Dir(bones[(int)Bone.RearThigh], facing));
            Aim(rear + "Leg", Dir(bones[(int)Bone.RearShin], facing));
            Aim(rear + "Foot", Dir(bones[(int)Bone.RearFoot], facing));
        }

        private void Bind(Dictionary<string, Transform> byName, string bone, string child)
        {
            if (!byName.TryGetValue(bone, out var b) || !byName.TryGetValue(child, out var c)) return;
            var inv = Quaternion.Inverse(_pivot.rotation);
            _bones[bone] = new Driven
            {
                Bone = b,
                RestRot = inv * b.rotation,
                RestDir = (inv * (c.position - b.position)).normalized,
            };
        }

        private void Aim(string bone, Vector3 worldDir)
        {
            if (!_bones.TryGetValue(bone, out var d) || worldDir.sqrMagnitude < 1e-6f) return;
            var restDir = _pivot.rotation * d.RestDir;
            d.Bone.rotation = Quaternion.FromToRotation(restDir, worldDir) * (_pivot.rotation * d.RestRot);
        }

        private static Vector3 World(Vec2 p, float facing) => new Vector3(p.X * facing, p.Y, 0f);

        private static Vector3 Dir(BoneSegment s, float facing) => World(s.End - s.Start, facing).normalized;
    }
}
