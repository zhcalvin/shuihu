using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Curls the fingers of a Mixamo-named rig into fists (拳), once, at load. The finger joints are not
    /// driven per frame, so the curl stays put while the arms animate. Also reads as a closed grip on a
    /// weapon shaft.
    /// </summary>
    public static class HandPose
    {
        private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Pinky" };
        private static readonly float[] FingerCurl = { 70f, 95f, 75f };
        private static readonly float[] ThumbCurl = { 30f, 40f, 30f };

        public static void MakeFists(Transform model)
        {
            foreach (var side in new[] { "Left", "Right" })
            {
                var index = Find(model, side + "HandIndex1");
                var pinky = Find(model, side + "HandPinky1");
                if (index == null || pinky == null) continue;
                var across = (pinky.position - index.position).normalized;

                foreach (var finger in Fingers) Curl(model, side + "Hand" + finger, across, FingerCurl);
                FoldThumb(model, side + "HandThumb");
            }
        }

        /// <summary>Folds the thumb down over the curled fingers (toward the palm, which faces down at rest).</summary>
        private static void FoldThumb(Transform model, string prefix)
        {
            var first = Find(model, prefix + "1");
            var second = Find(model, prefix + "2");
            if (first == null || second == null) return;
            var along = (second.position - first.position).normalized;
            var axis = Vector3.Cross(along, Vector3.down);
            if (axis.sqrMagnitude < 1e-6f) return;
            Rotate(model, prefix, axis.normalized, ThumbCurl);
        }

        /// <summary>Bends joints 1..3 of a finger toward the palm about the knuckle line.</summary>
        private static void Curl(Transform model, string prefix, Vector3 across, float[] degrees)
        {
            var first = Find(model, prefix + "1");
            var second = Find(model, prefix + "2");
            if (first == null || second == null) return;

            // Palm side: in the rig's rest pose the palm faces down; pick the axis sign that bends there.
            var along = (second.position - first.position).normalized;
            var axis = Vector3.Dot(Vector3.Cross(across, along), Vector3.down) >= 0f ? across : -across;
            Rotate(model, prefix, axis, degrees);
        }

        /// <summary>Rotates joints 1..n about one world axis (taken in each joint's rest frame).</summary>
        private static void Rotate(Transform model, string prefix, Vector3 axis, float[] degrees)
        {
            var joints = new Transform[degrees.Length];
            var localAxes = new Vector3[degrees.Length];
            for (int i = 0; i < degrees.Length; i++)
            {
                joints[i] = Find(model, prefix + (i + 1));
                if (joints[i] != null) localAxes[i] = Quaternion.Inverse(joints[i].rotation) * axis;
            }
            for (int i = 0; i < degrees.Length; i++)
            {
                if (joints[i] == null) continue;
                joints[i].localRotation *= Quaternion.AngleAxis(degrees[i], localAxes[i]);
            }
        }

        private static Transform Find(Transform root, string bone)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                int colon = t.name.LastIndexOf(':');
                string key = colon >= 0 ? t.name.Substring(colon + 1) : t.name;
                if (key == bone) return t;
            }
            return null;
        }
    }
}
