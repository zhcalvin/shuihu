using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Smooths the hand-over between procedural poses and mocap: snapshots every bone when the
    /// source changes and eases from that snapshot to the new pose over a few frames. Also restores
    /// the rest pose (including the fist curl) before procedural poses take over again, so bones the
    /// retargeter does not drive (clavicles, fingers, toes) don't keep stale mocap values.
    /// </summary>
    public sealed class PoseBlender
    {
        private const float BlendSeconds = 0.1f;

        private readonly Transform[] _bones;
        private readonly Quaternion[] _rest;
        private readonly Quaternion[] _snapshot;
        private readonly Transform _hips;
        private readonly Vector3 _hipsRest;
        private Vector3 _hipsSnapshot;
        private float _start = -1f;

        public PoseBlender(Transform hips)
        {
            _hips = hips;
            _bones = hips.GetComponentsInChildren<Transform>();
            _rest = new Quaternion[_bones.Length];
            _snapshot = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) _rest[i] = _bones[i].localRotation;
            _hipsRest = hips.localPosition;
        }

        /// <summary>Snap back to the rest pose with no blend (e.g. after clips were measured at load).</summary>
        public void ResetToRest()
        {
            for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _rest[i];
            _hips.localPosition = _hipsRest;
            _start = -1f;
        }

        /// <summary>Call before writing the new pose on the frame the pose source changes.</summary>
        public void BeginSwitch(bool toProcedural)
        {
            for (int i = 0; i < _bones.Length; i++) _snapshot[i] = _bones[i].localRotation;
            _hipsSnapshot = _hips.localPosition;
            _start = Time.unscaledTime;
            if (!toProcedural) return;
            for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _rest[i];
            _hips.localPosition = _hipsRest;
        }

        /// <summary>Call after the new pose has been written.</summary>
        public void Apply()
        {
            if (_start < 0f) return;
            float w = Mathf.Clamp01((Time.unscaledTime - _start) / BlendSeconds);
            if (w >= 1f)
            {
                _start = -1f;
                return;
            }
            float k = w * w * (3f - 2f * w);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].localRotation = Quaternion.Slerp(_snapshot[i], _bones[i].localRotation, k);
            }
            _hips.localPosition = Vector3.Lerp(_hipsSnapshot, _hips.localPosition, k);
        }
    }
}
