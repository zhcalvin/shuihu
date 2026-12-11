using System.Collections.Generic;
using Shuihu.Core.Data;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// A one-handed weapon in each fist (李逵's two 板斧). Each handle runs through its fist along the
    /// knuckle line with the head past the index finger; the blade is turned into the screen plane so
    /// the silhouette always reads. Works on top of mocap or procedural poses.
    /// </summary>
    public sealed class DualWeaponProp
    {
        /// <param name="HeadDir">Shaft direction from the butt to the head, in the prefab's space.</param>
        /// <param name="BladeDir">Direction the blade sticks out from the shaft, in the prefab's space.</param>
        /// <param name="RawLength">End-to-end length of the imported mesh.</param>
        /// <param name="Length">Length in the game, meters.</param>
        /// <param name="Grip">Where the fist holds the shaft, as a fraction from the butt.</param>
        private sealed record Spec(string Resource, Vector3 HeadDir, Vector3 BladeDir, float RawLength, float Length, float Grip);

        // Measured from the imported mesh (farthest vertex pair; the wide end is the head).
        private static readonly Dictionary<string, Spec> ByCharacter = new Dictionary<string, Spec>
        {
            [CharacterIds.LiKui] = new Spec("Props/axe_banfu", new Vector3(-0.097f, 0.580f, 0.809f), new Vector3(0.327f, 0.786f, -0.524f), 1.217f, 0.78f, 0.2f),
        };

        private readonly Transform _left;
        private readonly Transform _right;
        private readonly Spec _spec;
        private readonly Quaternion _meshFrameInverse;

        private DualWeaponProp(Transform left, Transform right, Spec spec)
        {
            _left = left;
            _right = right;
            _spec = spec;
            _meshFrameInverse = Quaternion.Inverse(Quaternion.LookRotation(spec.HeadDir.normalized, spec.BladeDir.normalized));
        }

        public static DualWeaponProp TryCreate(Transform parent, string characterId)
        {
            if (!ByCharacter.TryGetValue(characterId, out var spec)) return null;
            var prefab = Resources.Load<GameObject>(spec.Resource);
            if (prefab == null) return null;
            return new DualWeaponProp(Make(parent, prefab, spec, "Left weapon"), Make(parent, prefab, spec, "Right weapon"), spec);
        }

        private static Transform Make(Transform parent, GameObject prefab, Spec spec, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var model = Object.Instantiate(prefab, root, false).transform;
            model.localScale *= spec.Length / spec.RawLength;
            return root;
        }

        /// <param name="knucklesLeft">Pinky → index knuckle direction of the left fist (world).</param>
        public void Place(Transform leftHand, Vector3 knucklesLeft, Transform rightHand, Vector3 knucklesRight)
        {
            PlaceOne(_left, leftHand, knucklesLeft);
            PlaceOne(_right, rightHand, knucklesRight);
        }

        private void PlaceOne(Transform weapon, Transform hand, Vector3 knuckles)
        {
            if (hand == null || knuckles.sqrMagnitude < 1e-6f) return;
            var axis = knuckles.normalized;
            var blade = Vector3.Cross(axis, Vector3.forward);
            if (blade.sqrMagnitude < 1e-4f) blade = Vector3.up;
            var rotation = Quaternion.LookRotation(axis, blade.normalized) * _meshFrameInverse;
            var center = hand.position + axis * (_spec.Length * (0.5f - _spec.Grip));
            weapon.SetPositionAndRotation(center, rotation);
        }
    }
}
