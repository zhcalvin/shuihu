using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// 燕青's 川弩, drawn only for a shot: it appears in the hand furthest toward the opponent, aims
    /// level along the screen plane, and is put away as the move recovers. Bare-handed the rest of
    /// the time, as a wrestler should be.
    /// </summary>
    public sealed class HandCrossbow
    {
        /// <param name="FrontDir">Butt → bolt tip, in the prefab's space.</param>
        /// <param name="UpDir">Away from the grip (the side the bolt sits on), in the prefab's space.</param>
        /// <param name="RawLength">End-to-end length of the imported mesh.</param>
        /// <param name="Length">Length in the game, meters.</param>
        /// <param name="Grip">Where the hand holds it, as a fraction from the butt.</param>
        private sealed record Spec(string Resource, Vector3 FrontDir, Vector3 UpDir, float RawLength, float Length, float Grip);

        // Measured from the imported mesh (farthest vertex pair; the thin end is the bolt tip).
        private static readonly Dictionary<string, Spec> ByCharacter = new Dictionary<string, Spec>
        {
            [CharacterIds.YanQing] = new Spec("Props/crossbow_chuannu", new Vector3(0.181f, 0.305f, -0.935f),
                new Vector3(0.096f, -0.952f, -0.292f), 1.058f, 0.55f, 0.3f),
        };

        private const int DrawFrames = 4;
        private const int StowFrames = 8;
        /// <summary>The other hand must be this far further forward (m) before the crossbow changes hands.</summary>
        private const float SwitchMargin = 0.08f;

        private readonly Transform _root;
        private readonly Spec _spec;
        private readonly Quaternion _meshFrameInverse;
        private bool _right = true;

        private HandCrossbow(Transform root, Spec spec)
        {
            _root = root;
            _spec = spec;
            _meshFrameInverse = Quaternion.Inverse(Quaternion.LookRotation(spec.FrontDir.normalized, spec.UpDir.normalized));
        }

        public static HandCrossbow TryCreate(Transform parent, string characterId)
        {
            if (!ByCharacter.TryGetValue(characterId, out var spec)) return null;
            var prefab = Resources.Load<GameObject>(spec.Resource);
            if (prefab == null) return null;
            var root = new GameObject("Crossbow").transform;
            root.SetParent(parent, false);
            var model = Object.Instantiate(prefab, root, false).transform;
            model.localScale *= spec.Length / spec.RawLength;
            root.gameObject.SetActive(false);
            return new HandCrossbow(root, spec);
        }

        /// <summary>World position of the bolt tip while drawn, else null (where a fired bolt leaves from).</summary>
        public Vector3? Muzzle { get; private set; }

        public void Place(FighterState f, Transform leftHand, Transform rightHand)
        {
            float shown = Shown(f);
            bool visible = shown > 0f && leftHand != null && rightHand != null;
            _root.gameObject.SetActive(visible);
            Muzzle = null;
            if (!visible) return;

            float facing = f.Facing >= 0 ? 1f : -1f;
            float lead = (rightHand.position.x - leftHand.position.x) * facing;
            if (_right ? lead < -SwitchMargin : lead > SwitchMargin) _right = !_right;
            var hand = _right ? rightHand : leftHand;

            var forward = new Vector3(facing, 0f, 0f);
            var center = hand.position + forward * (_spec.Length * (0.5f - _spec.Grip));
            _root.SetPositionAndRotation(center, Quaternion.LookRotation(forward, Vector3.up) * _meshFrameInverse);
            _root.localScale = Vector3.one * shown;
            Muzzle = hand.position + forward * (_spec.Length * (1f - _spec.Grip) * shown);
        }

        /// <summary>0 = put away, 1 = in hand: drawn over the first frames of a shot, stowed over the last.</summary>
        private static float Shown(FighterState f)
        {
            var move = FighterRules.CurrentMove(f);
            if (move?.Projectile == null) return 0f;
            float draw = Mathf.Clamp01(f.ActionFrame / (float)DrawFrames);
            float stow = Mathf.Clamp01((move.TotalFrames - f.ActionFrame) / (float)StowFrames);
            return Mathf.Min(draw, stow);
        }
    }
}
