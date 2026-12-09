using System.Collections.Generic;
using Shuihu.Anim;
using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Articulated grey-box fighter. Each frame it samples a pose from the simulation state
    /// (<see cref="PoseSampler"/>) and lays primitives along the resulting bones. It only *reads*
    /// the simulation; in Phase 2 the same poses drive a rigged model instead.
    /// </summary>
    public sealed class FighterView : MonoBehaviour
    {
        private const float LeadDepth = -0.11f; // toward the camera
        private const float RearDepth = 0.11f;
        private const float WeaponDepth = -0.2f;
        private const int SmearFrames = 2;

        private sealed class Part
        {
            public Transform Transform;
            public Bone Bone;
            public float Thickness;
            public float Depth;
            public PrimitiveType Shape;
        }

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Color> _baseColors = new List<Color>();
        private AnimProfile _profile;
        private FighterLook _look;
        private Transform _head;
        private Transform _robe;
        private Transform _smear;
        private Color _flashColor;
        private float _flashUntil;

        public static FighterView Create(Transform parent, string characterId, int player)
        {
            var go = new GameObject($"Fighter P{player + 1} ({characterId})");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<FighterView>();
            view.Build(AnimProfiles.For(characterId), FighterLook.For(characterId));
            return view;
        }

        private void Build(AnimProfile profile, FighterLook look)
        {
            _profile = profile;
            _look = look;
            float k = profile.Scale;

            AddPart(Bone.RearUpperArm, PrimitiveType.Capsule, 0.11f * k, RearDepth, look.Robe);
            AddPart(Bone.RearForearm, PrimitiveType.Capsule, 0.09f * k, RearDepth, look.Skin);
            AddPart(Bone.RearThigh, PrimitiveType.Capsule, 0.16f * k, RearDepth, look.Trousers);
            AddPart(Bone.RearShin, PrimitiveType.Capsule, 0.12f * k, RearDepth, look.Trousers);
            AddPart(Bone.RearFoot, PrimitiveType.Cube, 0.07f * k, RearDepth, look.Shoes);
            AddPart(Bone.Torso, PrimitiveType.Capsule, look.TorsoWidth * k, 0f, look.Robe);
            AddPart(Bone.LeadThigh, PrimitiveType.Capsule, 0.16f * k, LeadDepth, look.Trousers);
            AddPart(Bone.LeadShin, PrimitiveType.Capsule, 0.12f * k, LeadDepth, look.Trousers);
            AddPart(Bone.LeadFoot, PrimitiveType.Cube, 0.07f * k, LeadDepth, look.Shoes);
            AddPart(Bone.LeadUpperArm, PrimitiveType.Capsule, 0.11f * k, LeadDepth, look.Robe);
            AddPart(Bone.LeadForearm, PrimitiveType.Capsule, 0.09f * k, LeadDepth, look.Skin);
            if (profile.Dims.WeaponLength > 0f)
            {
                AddPart(Bone.Weapon, PrimitiveType.Cylinder, 0.05f * k, WeaponDepth, look.Weapon);
            }

            _head = Track(ViewUtil.Prim(PrimitiveType.Sphere, transform, "Head", Vector3.zero, Vector3.one * profile.Dims.HeadRadius * 2f, look.Skin)).transform;
            if (look.HeadbandColor.a > 0f)
            {
                var band = Track(ViewUtil.Prim(PrimitiveType.Cylinder, _head, "Headband", new Vector3(0f, 0.12f, 0f), new Vector3(1.04f, 0.12f, 1.04f), look.HeadbandColor));
                band.transform.localRotation = Quaternion.identity;
            }
            _robe = Track(ViewUtil.Prim(PrimitiveType.Cube, transform, "RobeSkirt", Vector3.zero, Vector3.one, look.Robe)).transform;
            Track(ViewUtil.Prim(PrimitiveType.Cube, _robe, "Sash", new Vector3(0f, 0.45f, 0f), new Vector3(1.08f, 0.14f, 1.08f), look.Sash));

            _smear = ViewUtil.Unlit(PrimitiveType.Cube, transform, "Smear", new Color(1f, 1f, 1f, 0.22f)).transform;
            _smear.gameObject.SetActive(false);
        }

        private void AddPart(Bone bone, PrimitiveType shape, float thickness, float depth, Color color)
        {
            var go = Track(ViewUtil.Prim(shape, transform, bone.ToString(), Vector3.zero, Vector3.one, color));
            _parts.Add(new Part { Transform = go.transform, Bone = bone, Thickness = thickness, Depth = depth, Shape = shape });
        }

        private GameObject Track(GameObject go)
        {
            var m = go.GetComponent<Renderer>().sharedMaterial;
            _materials.Add(m);
            _baseColors.Add(m.color);
            return go;
        }

        public void Flash(Color color, float seconds)
        {
            _flashColor = color;
            _flashUntil = Time.unscaledTime + seconds;
        }

        public void Render(FighterState f, bool jitter)
        {
            float jitterX = jitter ? ((Time.frameCount & 1) == 0 ? 0.03f : -0.03f) : 0f;
            transform.SetPositionAndRotation(ViewUtil.World(f.X, f.Y) + new Vector3(jitterX, 0f, 0f), Quaternion.identity);

            var bones = Skeleton.Forward(PoseSampler.Sample(f, _profile), _profile.Dims);
            float facing = f.Facing >= 0 ? 1f : -1f;
            foreach (var part in _parts) PlaceSegment(part, bones[(int)part.Bone], facing);

            var head = bones[(int)Bone.Head];
            _head.localPosition = Local(head.End, facing, 0f);
            _head.localRotation = Quaternion.Euler(0f, 0f, SegmentAngle(head, facing));
            PlaceRobe(bones, facing);
            RenderSmear(f);
            ApplyFlash();
        }

        private void PlaceSegment(Part part, BoneSegment bone, float facing)
        {
            float length = Mathf.Max(bone.Length, 0.01f);
            var t = part.Transform;
            t.localPosition = Local(Vec2.Lerp(bone.Start, bone.End, 0.5f), facing, part.Depth);
            t.localRotation = Quaternion.Euler(0f, 0f, SegmentAngle(bone, facing));
            t.localScale = part.Shape == PrimitiveType.Cube
                ? new Vector3(part.Thickness, length, part.Thickness * 1.6f)
                : part.Shape == PrimitiveType.Cylinder
                    ? new Vector3(part.Thickness, length * 0.5f, part.Thickness)
                    : new Vector3(part.Thickness, (length + part.Thickness) * 0.5f, part.Thickness);
        }

        /// <summary>A short robe skirt hanging from the waist, swinging with the thighs.</summary>
        private void PlaceRobe(BoneSegment[] bones, float facing)
        {
            var torso = bones[(int)Bone.Torso];
            var lead = bones[(int)Bone.LeadThigh];
            var rear = bones[(int)Bone.RearThigh];
            var thighs = ((lead.End - lead.Start).Normalized + (rear.End - rear.Start).Normalized).Normalized;
            var hangDir = Vec2.Lerp(thighs, (torso.Start - torso.End).Normalized, 0.5f).Normalized;
            float len = _look.SkirtLength * _profile.Scale;
            var top = torso.Start + (torso.End - torso.Start).Normalized * 0.08f;
            var bottom = top + hangDir * len;
            _robe.localPosition = Local(Vec2.Lerp(top, bottom, 0.5f), facing, 0f);
            _robe.localRotation = Quaternion.Euler(0f, 0f, SegmentAngle(new BoneSegment(Bone.Torso, top, bottom), facing));
            float width = (_look.TorsoWidth + 0.08f) * _profile.Scale;
            _robe.localScale = new Vector3(width, len, width * 0.7f);
        }

        /// <summary>A faint ghost over the hitbox on the first active frames reads as a motion smear.</summary>
        private void RenderSmear(FighterState f)
        {
            var move = FighterRules.CurrentMove(f);
            var boxes = FighterRules.ActiveHitboxes(f);
            bool show = move != null && boxes.Count > 0 && f.ActionFrame < move.FirstActiveFrame + SmearFrames;
            _smear.gameObject.SetActive(show);
            if (!show) return;
            _smear.position = ViewUtil.BoxCenter(boxes[0], 0f);
            _smear.localScale = ViewUtil.BoxSize(boxes[0], 0.05f);
        }

        private void ApplyFlash()
        {
            bool flashing = Time.unscaledTime < _flashUntil;
            for (int i = 0; i < _materials.Count; i++)
            {
                _materials[i].color = flashing ? _flashColor : _baseColors[i];
            }
        }

        private static Vector3 Local(Vec2 p, float facing, float depth) => new Vector3(p.X * facing, p.Y, depth);

        /// <summary>Z rotation that points a Y-up primitive from the bone's start to its end.</summary>
        private static float SegmentAngle(BoneSegment bone, float facing)
        {
            float dx = (bone.End.X - bone.Start.X) * facing;
            float dy = bone.End.Y - bone.Start.Y;
            return Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - 90f;
        }
    }
}
