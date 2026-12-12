using System.Collections.Generic;
using Shuihu.Anim;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Fighter drawn with an imported rigged model (Resources/Characters/&lt;id&gt;). Poses come from the
    /// same <see cref="PoseSampler"/> as the grey-box, so what you see still matches the hitboxes.
    /// </summary>
    public sealed class RiggedFighterView : MonoBehaviour, IFighterView
    {
        /// <summary>Degrees the model turns toward the camera (fighting-game 3/4 view).</summary>
        private const float TurnToCamera = 35f;
        /// <summary>Head-top height (m) of a 1.0-scale fighter, matching 武松.</summary>
        private const float ReferenceTopHeight = 2.05f;
        private const float HeightTolerance = 1.05f;
        /// <summary>Seconds for the body's yaw to settle when a clip with a different stance angle starts.</summary>
        private const float YawSettleSeconds = 0.06f;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        /// <summary>Peak glow of a hit flash; it fades out over the flash duration.</summary>
        private const float FlashIntensity = 0.45f;

        private AnimProfile _profile;
        private Transform _pivot;
        private RigRetarget _rig;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private WeaponProp _weapon;
        private DualWeaponProp _dual;
        private HandCrossbow _crossbow;
        private MocapPlayer _mocap;
        private MocapSet _mocapSet;
        private PoseBlender _blender;
        private GroundContact _ground;
        private StrikeAligner _strikes;
        private bool _wasMocap;
        private Dictionary<string, float> _chestYaw = new Dictionary<string, float>();
        private float _yawOffset;
        // Clips can only be measured once the Animator has initialised (a frame after creation).
        private Animator _animator;
        private string _characterId;
        private int _mocapReadyFrame = -1;
        private Color _flashColor;
        private float _flashStart;
        private float _flashUntil;
        private bool _tinted;

        /// <summary>Mirror-match colours: the copy wears a darker, indigo-dyed outfit (武松·影).</summary>
        private static readonly Color AlternateTint = new Color(0.5f, 0.58f, 0.95f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static RiggedFighterView TryCreate(Transform parent, string characterId, int player, bool alternate = false)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + characterId);
            if (prefab == null) return null;
            var go = new GameObject($"Fighter P{player + 1} ({characterId}, rigged)");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RiggedFighterView>();
            if (view.Build(prefab, characterId))
            {
                if (alternate) view.Tint(AlternateTint);
                return view;
            }
            Destroy(go);
            return null;
        }

        private bool Build(GameObject prefab, string characterId)
        {
            _profile = AnimProfiles.For(characterId);
            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);
            var model = Instantiate(prefab, _pivot, false).transform;
            model.localRotation = RigRetarget.FacingCorrection(model);
            HandPose.MakeFists(model);

            var probe = RigRetarget.TryBind(_pivot, model);
            if (probe == null || probe.LegLength <= 0.01f) return false;
            model.localScale *= _profile.Dims.LegReach / probe.LegLength;
            CapHeight(model);
            _rig = RigRetarget.TryBind(_pivot, model);

            var animator = model.GetComponent<Animator>();
            if (animator != null) animator.runtimeAnimatorController = null;
            _renderers = model.GetComponentsInChildren<Renderer>();
            foreach (var r in _renderers)
            {
                if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                EnableEmission(r);
            }
            _block = new MaterialPropertyBlock();
            _weapon = WeaponProp.TryCreate(transform, characterId, _profile.Dims);
            _dual = DualWeaponProp.TryCreate(transform, characterId);
            _crossbow = HandCrossbow.TryCreate(transform, characterId);
            _blender = new PoseBlender(_rig.Hips);
            _ground = new GroundContact(_pivot, model, animator);
            _strikes = new StrikeAligner(animator);
            _animator = animator;
            _characterId = characterId;
            _mocapReadyFrame = Time.frameCount + 2;
            return true;
        }

        /// <summary>
        /// Scaling by leg length suits realistic proportions; a stocky, short-legged model (鲁智深) would
        /// end up a giant. Cap the head-top height at the reference height times the character's size.
        /// </summary>
        private void CapHeight(Transform model)
        {
            Transform top = null;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("HeadTop_End")) top = t;
            }
            if (top == null) return;
            float height = top.position.y - _pivot.position.y;
            float max = ReferenceTopHeight * _profile.Scale;
            if (height > max * HeightTolerance) model.localScale *= max / height;
        }

        /// <summary>Mocap for the states/moves that have a downloaded clip; procedural poses for the rest.</summary>
        private void SetUpMocap(Animator animator, string characterId)
        {
            _mocap = MocapPlayer.TryCreate(animator, MocapLibrary.ClipNames(characterId));
            _mocapSet = MocapLibrary.Build(characterId, _mocap, animator);
            if (_mocapSet != null) _chestYaw = MocapLibrary.ChestYaws(characterId, _mocap, animator);
            if (_mocapSet == null)
            {
                _mocap?.Destroy();
                _mocap = null;
            }
        }

        private void OnDestroy() => _mocap?.Destroy();

        /// <summary>World point the blade aims at: the far half of the hit window's box.</summary>
        private static Vector3 AimPoint(FighterState f, Shuihu.Core.Data.HitWindow window)
        {
            var box = Shuihu.Core.Box.Place(window.Box, f.X, f.Y, f.Facing);
            var center = ViewUtil.BoxCenter(box);
            float far = ViewUtil.Meters(f.Facing >= 0 ? box.Right : box.Left);
            return new Vector3(Mathf.Lerp(center.x, far, 0.5f), center.y, 0f);
        }

        /// <summary>Pinky knuckle → index knuckle, averaged over both fists: the line a held shaft runs along.</summary>
        private Vector3 GripAxis()
        {
            if (_animator == null) return Vector3.zero;
            return Knuckles(HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftIndexProximal)
                 + Knuckles(HumanBodyBones.RightLittleProximal, HumanBodyBones.RightIndexProximal);
        }

        private Vector3 Knuckles(HumanBodyBones pinky, HumanBodyBones index)
        {
            var p = _animator.GetBoneTransform(pinky);
            var i = _animator.GetBoneTransform(index);
            return p != null && i != null ? (i.position - p.position).normalized : Vector3.zero;
        }

        /// <summary>Multiplies every body material's base colour (materials are per-instance already).</summary>
        private void Tint(Color tint)
        {
            foreach (var r in _renderers)
            {
                foreach (var m in r.materials)
                {
                    if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, m.GetColor(BaseColorId) * tint);
                }
            }
        }

        /// <summary>Per-instance materials with emission on (black), so a hit can make the body glow.</summary>
        private static void EnableEmission(Renderer r)
        {
            foreach (var m in r.materials)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionId, Color.black);
            }
        }

        public void Flash(Color color, float seconds)
        {
            _flashColor = color;
            _flashStart = Time.unscaledTime;
            _flashUntil = _flashStart + Mathf.Max(seconds, 0.01f);
        }

        public void Render(FighterState f, bool jitter)
        {
            if (_mocapReadyFrame >= 0 && Time.frameCount >= _mocapReadyFrame)
            {
                _mocapReadyFrame = -1;
                SetUpMocap(_animator, _characterId);
                _blender.ResetToRest();
            }
            float jitterX = jitter ? ((Time.frameCount & 1) == 0 ? 0.03f : -0.03f) : 0f;
            transform.SetPositionAndRotation(ViewUtil.World(f.X, f.Y) + new Vector3(jitterX, 0f, 0f), Quaternion.identity);

            float facing = f.Facing >= 0 ? 1f : -1f;
            var clip = _mocapSet != null ? MocapTiming.Sample(f, _mocapSet) : null;
            bool mocap = clip != null;
            // Chest toward the opponent, turned to the camera; cancel the clip's own stance angle.
            float targetOffset = mocap && _chestYaw.TryGetValue(clip.Clip, out var yaw) ? yaw : 0f;
            float settle = 1f - Mathf.Exp(-Time.unscaledDeltaTime / YawSettleSeconds);
            _yawOffset = Mathf.LerpAngle(_yawOffset, targetOffset, settle);
            _pivot.localRotation = Quaternion.Euler(0f, facing * (90f + TurnToCamera) - _yawOffset, 0f);
            if (mocap != _wasMocap) _blender.BeginSwitch(toProcedural: !mocap);
            _wasMocap = mocap;

            if (mocap)
            {
                _mocap.Play(clip);
                _blender.Apply();
                bool standing = !f.Airborne && f.Action != FighterAction.Knockdown && f.Action != FighterAction.Launched;
                _ground.Apply(standing);
                _strikes.Apply(f, _profile);
                if (_weapon != null)
                {
                    var aim = WeaponAim.For(f);
                    var target = aim.Window != null ? AimPoint(f, aim.Window) : Vector3.zero;
                    _weapon.PlaceInHands(_rig.Hand(false), _rig.Hand(true), new Vector3(facing, 0f, 0f), GripAxis(), target, aim.Weight);
                }
            }
            else
            {
                var pose = PoseSampler.Sample(f, _profile);
                var bones = Skeleton.Forward(pose, _profile.Dims);
                bool leadIsRight = facing > 0f;
                _rig.Apply(bones, facing, pose[Shuihu.Anim.Joint.Root], leadIsRight);
                _blender.Apply();
                _ground.PlantProcedural(_rig.Hips, !f.Airborne && f.Action != FighterAction.Knockdown && f.Action != FighterAction.Launched);
                _weapon?.Place(bones[(int)Bone.Weapon], facing, _rig.Hand(leadIsRight));
            }
            _dual?.Place(_rig.Hand(false), Knuckles(HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftIndexProximal),
                _rig.Hand(true), Knuckles(HumanBodyBones.RightLittleProximal, HumanBodyBones.RightIndexProximal));
            _crossbow?.Place(f, _rig.Hand(false), _rig.Hand(true));
            ApplyFlash();
        }

        /// <summary>Tip of the drawn crossbow, where a fired bolt starts out, or null.</summary>
        public Vector3? Muzzle => _crossbow?.Muzzle;

        public Vector3? HandPosition(bool right)
        {
            var hand = _rig != null ? _rig.Hand(right) : null;
            return hand != null ? hand.position : (Vector3?)null;
        }

        private void ApplyFlash()
        {
            float now = Time.unscaledTime;
            bool flashing = now < _flashUntil;
            if (!flashing && !_tinted) return;
            float fade = flashing ? 1f - (now - _flashStart) / (_flashUntil - _flashStart) : 0f;
            foreach (var r in _renderers)
            {
                r.GetPropertyBlock(_block);
                if (flashing) _block.SetColor(EmissionId, _flashColor * (FlashIntensity * fade * fade));
                else _block.Clear();
                r.SetPropertyBlock(_block);
            }
            _tinted = flashing;
        }
    }
}
