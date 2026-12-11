using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Analytic two-bone IK on a live skeleton (upper arm → forearm → hand, or thigh → shin → foot).
    /// Keeps the limb's current bend plane, so an elbow or knee never flips; only the two upper
    /// joints are rotated and the end bone's own orientation follows them.
    /// </summary>
    public static class LimbIk
    {
        private const float Epsilon = 1e-4f;

        /// <param name="weight">0 = leave the pose, 1 = end bone exactly on the target (if reachable).</param>
        public static void Solve(Transform root, Transform mid, Transform end, Vector3 target, float weight, Vector3 fallbackBendAxis)
        {
            if (root == null || mid == null || end == null || weight <= 0f) return;
            target = Vector3.Lerp(end.position, target, Mathf.Clamp01(weight));

            float a = Vector3.Distance(root.position, mid.position);
            float b = Vector3.Distance(mid.position, end.position);
            var toTarget = target - root.position;
            float c = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.001f);
            if (a < Epsilon || b < Epsilon || toTarget.sqrMagnitude < Epsilon) return;
            var dir = toTarget.normalized;

            // Bend plane from the current pose (fallback when the limb is straight).
            var axis = Vector3.Cross(mid.position - root.position, end.position - mid.position);
            if (axis.sqrMagnitude < Epsilon) axis = fallbackBendAxis;
            axis.Normalize();
            var side = Vector3.Cross(axis, dir).normalized;
            if (Vector3.Dot(side, mid.position - root.position) < 0f) side = -side;

            float cosA = Mathf.Clamp((a * a + c * c - b * b) / (2f * a * c), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            var midTarget = root.position + dir * (a * cosA) + side * (a * sinA);

            root.rotation = Quaternion.FromToRotation(mid.position - root.position, midTarget - root.position) * root.rotation;
            var endTarget = root.position + dir * c;
            mid.rotation = Quaternion.FromToRotation(end.position - mid.position, endTarget - mid.position) * mid.rotation;
        }
    }
}
