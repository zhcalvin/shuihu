using System.Collections.Generic;
using Shuihu.Anim;
using Shuihu.Core.Data;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// A weapon model held in the lead hand and laid along the pose's weapon bone, so the blade
    /// sits where the hitbox is (e.g. 林冲's 丈八蛇矛).
    /// </summary>
    public sealed class WeaponProp
    {
        /// <param name="TipDir">Direction from the model's center to the blade tip, in the prefab's space.</param>
        /// <param name="RawLength">End-to-end length of the imported mesh.</param>
        private sealed record Spec(string Resource, Vector3 TipDir, float RawLength);

        // Measured from the imported mesh (farthest vertex pair; the tasselled blade end has the denser mesh).
        private static readonly Dictionary<string, Spec> ByCharacter = new Dictionary<string, Spec>
        {
            [CharacterIds.LinChong] = new Spec("Props/spear_shemao", new Vector3(0f, -0.655f, 0.756f), 1.322f),
            // 鲁智深's 水磨禅杖: spade head forward, crescent blade at the butt.
            [CharacterIds.LuZhishen] = new Spec("Props/staff_chanzhang", new Vector3(-0.272f, -0.655f, 0.705f), 1.387f),
        };

        private readonly Transform _root;
        private readonly Vector3 _tipDir;
        private readonly float _length;
        private readonly float _grip;

        private WeaponProp(Transform root, Vector3 tipDir, float length, float grip)
        {
            _root = root;
            _tipDir = tipDir.normalized;
            _length = length;
            _grip = grip;
        }

        public static WeaponProp TryCreate(Transform parent, string characterId, SkeletonDims dims)
        {
            if (dims.WeaponLength <= 0f || !ByCharacter.TryGetValue(characterId, out var spec)) return null;
            var prefab = Resources.Load<GameObject>(spec.Resource);
            if (prefab == null) return null;
            var root = new GameObject("Weapon").transform;
            root.SetParent(parent, false);
            var model = Object.Instantiate(prefab, root, false).transform;
            model.localScale *= dims.WeaponLength / spec.RawLength;
            return new WeaponProp(root, spec.TipDir, dims.WeaponLength, dims.WeaponGrip);
        }

        /// <summary>
        /// Mocap: the shaft runs from the rear hand through the front hand (two-handed grip), blade
        /// forward. Falls back to the body's forward direction when the hands are together.
        /// </summary>
        public void PlaceInHands(Transform handA, Transform handB, Vector3 forward, Vector3 gripAxis,
            Vector3 aimPoint = default, float aimWeight = 0f)
        {
            if (handA == null || handB == null) return;
            bool aFront = Vector3.Dot(handA.position - handB.position, forward) >= 0f;
            var front = aFront ? handA : handB;
            var rear = aFront ? handB : handA;
            var span = front.position - rear.position;
            // Hands apart (spear/rifle grip): the shaft runs through both. Hands together on a hilt:
            // the shaft runs through the fists, along the knuckle line.
            var axis = span.magnitude > HandsApart ? span.normalized
                : gripAxis.sqrMagnitude > 1e-4f ? gripAxis.normalized : forward.normalized;
            // Side-view game: keep the shaft in the screen plane so it never points into the camera
            // (foreshortened to a stub) and always reads against the hitboxes.
            axis = new Vector3(axis.x, axis.y, 0f);
            axis = axis.sqrMagnitude > 0.04f ? axis.normalized : forward.normalized;
            if (aimWeight > 0f)
            {
                // Around the active frames, steer the blade onto the hitbox (what you see is what hits).
                var toTarget = aimPoint - front.position;
                toTarget.z = 0f;
                if (toTarget.sqrMagnitude > 1e-4f) axis = Vector3.Slerp(axis, toTarget.normalized, aimWeight).normalized;
            }
            var center = front.position + axis * (_length * (0.5f - _grip));
            _root.SetPositionAndRotation(center, Quaternion.FromToRotation(_tipDir, axis));
        }

        private const float HandsApart = 0.25f;

        public void Place(BoneSegment weapon, float facing, Transform leadHand)
        {
            var d = weapon.End - weapon.Start;
            var axis = new Vector3(d.X * facing, d.Y, 0f).normalized;
            if (axis.sqrMagnitude < 1e-6f) return;
            var center = leadHand.position + axis * (_length * (0.5f - _grip));
            _root.SetPositionAndRotation(center, Quaternion.FromToRotation(_tipDir, axis));
        }
    }
}
