using System.Collections.Generic;
using Shuihu.Anim;
using Shuihu.Core.Data;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Which Mixamo clip (Resources/Animations/&lt;name&gt;.fbx) plays for each state and move, per
    /// character. Contact moments are not hand-typed: <see cref="Build"/> measures each attack clip
    /// and pins the instants of furthest reach to the move's hit windows. Anything not listed (or
    /// not downloaded yet) falls back to the procedural poses.
    /// </summary>
    public static class MocapLibrary
    {
        private const int MeasureSteps = 90;

        private static readonly Dictionary<string, Dictionary<string, string>> ByCharacter = new Dictionary<string, Dictionary<string, string>>
        {
            [CharacterIds.WuSong] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "fight_idle",
                [MocapStates.Walk] = "fight_walk",
                [MocapStates.Jump] = "jump",
                [MocapStates.Block] = "block",
                [MocapStates.BlockCrouch] = "block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["wusong.5L"] = "jab",
                ["wusong.2H"] = "sweep",
                ["wusong.jL"] = "kick_flying",
                ["wusong.jH"] = "kick_flying",
                ["wusong.5H"] = "cross_punch",
                ["wusong.5HH"] = "uppercut",
                ["wusong.236L"] = "hook_long",
                ["wusong.236H"] = "hook_long",
                ["wusong.623L"] = "uppercut",
                ["wusong.623H"] = "uppercut",
                ["wusong.2L"] = "kick_low",
                ["wusong.6H"] = "kick_high",
                ["wusong.214L"] = "kick_spin",
                ["wusong.214H"] = "kick_bicycle",
                ["wusong.super"] = "combo_punch",
            },
            // 林冲: two-handed weapon set (Mixamo Great Sword pack) for stance, guard and the cutting
            // moves; thrusts from the bayonet stab, the rising spear from an upward thrust.
            [CharacterIds.LinChong] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "spear_idle",
                [MocapStates.Walk] = "spear_walk",
                [MocapStates.Crouch] = "spear_crouch",
                [MocapStates.Jump] = "spear_jump",
                [MocapStates.Block] = "spear_block",
                [MocapStates.BlockCrouch] = "spear_block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["linchong.5L"] = "spear_thrust",
                ["linchong.5H"] = "spear_thrust",
                ["linchong.236L"] = "spear_thrust",
                ["linchong.236H"] = "spear_thrust",
                ["linchong.214L"] = "spear_thrust",
                ["linchong.214H"] = "spear_thrust",
                ["linchong.5HH"] = "spear_upward",
                ["linchong.623L"] = "spear_upward",
                ["linchong.623H"] = "spear_upward",
                ["linchong.2L"] = "spear_crouch_slash",
                ["linchong.2H"] = "spear_low",
                ["linchong.6H"] = "spear_chop",
                ["linchong.jL"] = "spear_jump_attack",
                ["linchong.jH"] = "spear_jump_attack",
                ["linchong.super"] = "spear_combo",
            },
            // 李逵: brawls like Wu Song with an axe in each fist (punch clips read as axe swings);
            // the axe pack adds the downward chop, the horizontal swing and the 360 whirlwind.
            [CharacterIds.LiKui] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "fight_idle",
                [MocapStates.Walk] = "fight_walk",
                [MocapStates.Jump] = "jump",
                [MocapStates.Block] = "block",
                [MocapStates.BlockCrouch] = "block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["likui.5L"] = "jab",
                ["likui.2L"] = "kick_low",
                ["likui.5H"] = "axe_chop",
                ["likui.6H"] = "axe_chop",
                ["likui.5HH"] = "uppercut",
                ["likui.2H"] = "sweep",
                ["likui.jL"] = "kick_flying",
                ["likui.jH"] = "spear_jump_attack",
                ["likui.236L"] = "axe_spin",
                ["likui.236H"] = "axe_spin",
                ["likui.623L"] = "uppercut",
                ["likui.623H"] = "uppercut",
                ["likui.214L"] = "axe_horizontal",
                ["likui.214H"] = "axe_horizontal",
                ["likui.super"] = "combo_punch",
            },
            // 扈三娘: a saber in each fist. One-handed axe swings serve as saber cuts, the two-handed
            // set crosses both blades low, and the 红锦套索 is cast with an overhand throw.
            [CharacterIds.HuSanniang] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "fight_idle",
                [MocapStates.Walk] = "fight_walk",
                [MocapStates.Jump] = "jump",
                [MocapStates.Block] = "block",
                [MocapStates.BlockCrouch] = "block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["husanniang.5L"] = "jab",
                ["husanniang.2L"] = "spear_crouch_slash",
                ["husanniang.5H"] = "axe_horizontal",
                ["husanniang.5HH"] = "axe_spin",
                ["husanniang.6H"] = "axe_chop",
                ["husanniang.2H"] = "sweep",
                ["husanniang.jL"] = "kick_flying",
                ["husanniang.jH"] = "spear_jump_attack",
                ["husanniang.236L"] = "combo_punch",
                ["husanniang.236H"] = "combo_punch",
                ["husanniang.623L"] = "uppercut",
                ["husanniang.623H"] = "uppercut",
                ["husanniang.214L"] = "lasso_throw",
                ["husanniang.214H"] = "lasso_throw",
                ["husanniang.super"] = "spear_combo",
            },
            // 燕青: bare-handed brawling clips for the normals; the 川弩 is aimed with a jab's straight arm,
            // 鹁鸽旋 spins round with the whirlwind, 倒栽葱 hauls a jumper over with the overhand throw,
            // and 智扑擎天柱 turns the whole body with both hands locked together.
            [CharacterIds.YanQing] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "fight_idle",
                [MocapStates.Walk] = "fight_walk",
                [MocapStates.Jump] = "jump",
                [MocapStates.Block] = "block",
                [MocapStates.BlockCrouch] = "block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["yanqing.5L"] = "jab",
                ["yanqing.2L"] = "kick_low",
                ["yanqing.5H"] = "cross_punch",
                ["yanqing.5HH"] = "uppercut",
                ["yanqing.6H"] = "kick_high",
                ["yanqing.2H"] = "sweep",
                ["yanqing.jL"] = "kick_flying",
                ["yanqing.jH"] = "kick_flying",
                ["yanqing.236L"] = "jab",
                ["yanqing.236H"] = "jab",
                ["yanqing.214L"] = "axe_spin",
                ["yanqing.214H"] = "axe_spin",
                ["yanqing.623L"] = "lasso_throw",
                ["yanqing.623H"] = "lasso_throw",
                ["yanqing.super"] = "staff_spin",
            },
            // 鲁智深: same two-handed set swinging the 禅杖; 倒拔垂杨柳 (a grab) stays procedural.
            [CharacterIds.LuZhishen] = new Dictionary<string, string>
            {
                [MocapStates.Idle] = "spear_idle",
                [MocapStates.Walk] = "spear_walk",
                [MocapStates.Crouch] = "spear_crouch",
                [MocapStates.Jump] = "spear_jump",
                [MocapStates.Block] = "spear_block",
                [MocapStates.BlockCrouch] = "spear_block_low",
                [MocapStates.Hit] = "hit_head",
                [MocapStates.Launched] = "flying_back",
                [MocapStates.Knockdown] = "flying_back",
                [MocapStates.GetUp] = "getting_up",
                ["luzhishen.5L"] = "spear_thrust",
                ["luzhishen.2L"] = "spear_crouch_slash",
                ["luzhishen.5H"] = "staff_power",
                ["luzhishen.6H"] = "spear_chop",
                ["luzhishen.5HH"] = "spear_low",
                ["luzhishen.2H"] = "spear_low",
                ["luzhishen.jL"] = "kick_flying",
                ["luzhishen.jH"] = "spear_jump_attack",
                ["luzhishen.236L"] = "staff_spin",
                ["luzhishen.236H"] = "staff_spin",
                ["luzhishen.super"] = "spear_combo",
            },
        };

        public static IEnumerable<string> ClipNames(string characterId) =>
            ByCharacter.TryGetValue(characterId, out var table) ? table.Values : new string[0];

        /// <summary>Null if the character has no mocap table or none of its clips are present.</summary>
        public static MocapSet Build(string characterId, MocapPlayer player, Animator animator)
        {
            if (player == null || !ByCharacter.TryGetValue(characterId, out var table)) return null;
            var def = CharacterRegistry.Get(characterId);
            var clips = new Dictionary<string, MocapClip>();
            var measured = new Dictionary<string, List<float>>();

            foreach (var (key, clipName) in table)
            {
                if (!player.Has(clipName)) continue;
                float length = player.LengthOf(clipName);
                bool isMove = def.Moves.ContainsKey(key);
                if (!isMove)
                {
                    clips[key] = StateClip(key, clipName, length, player, animator);
                    continue;
                }
                if (!measured.TryGetValue(clipName, out var peaks))
                {
                    peaks = ReachPeaks(player, animator, clipName, length);
                    measured[clipName] = peaks;
                }
                clips[key] = new MocapClip(clipName, length, Impacts: PickImpacts(peaks, def.Move(key).ContactCount));
            }
            return clips.Count == 0 ? null : new MocapSet(clips);
        }

        /// <summary>
        /// How far each clip turns the chest away from the model's forward at its first frame (degrees,
        /// Unity yaw). Mixamo fight clips stand bladed; the view cancels this so the chest faces the
        /// opponent (turned toward the camera) whatever the clip.
        /// </summary>
        public static Dictionary<string, float> ChestYaws(string characterId, MocapPlayer player, Animator animator)
        {
            var yaws = new Dictionary<string, float>();
            if (player == null) return yaws;
            // The model's own transform carries the importer's axis conversion; its parent (the view's
            // pivot) is the frame the fighter is turned in, so measure against that, around world up.
            var frame = animator.transform.parent != null ? animator.transform.parent : animator.transform;
            var reference = Vector3.ProjectOnPlane(frame.forward, Vector3.up);
            foreach (var clip in ClipNames(characterId))
            {
                if (yaws.ContainsKey(clip) || !player.Has(clip)) continue;
                player.Pose(clip, 0f);
                yaws[clip] = Vector3.SignedAngle(reference, ChestForward(animator), Vector3.up);
            }
            return yaws;
        }

        /// <summary>Horizontal direction the chest faces in the current pose (from the shoulder line).</summary>
        private static Vector3 ChestForward(Animator animator)
        {
            var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (left == null || right == null) return Vector3.ProjectOnPlane(animator.transform.forward, Vector3.up).normalized;
            return Vector3.ProjectOnPlane(Vector3.Cross(right.position - left.position, Vector3.up), Vector3.up).normalized;
        }

        private static MocapClip StateClip(string key, string clipName, float length, MocapPlayer player, Animator animator)
        {
            switch (key)
            {
                case MocapStates.Launched:
                    // Only the airborne part: from the hit until the body reaches the ground.
                    return new MocapClip(clipName, length, End: GroundTime(player, animator, clipName, length));
                case MocapStates.Knockdown:
                    return new MocapClip(clipName, length, Impacts: new[] { GroundTime(player, animator, clipName, length) });
                default:
                    bool loop = key == MocapStates.Idle || key == MocapStates.Walk || key == MocapStates.Crouch;
                    return new MocapClip(clipName, length, Loop: loop);
            }
        }

        /// <summary>First time the hips come within 15% of their lowest height (the body hits the floor).</summary>
        private static float GroundTime(MocapPlayer player, Animator animator, string clip, float length)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var root = animator.transform;
            var heights = new float[MeasureSteps + 1];
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i <= MeasureSteps; i++)
            {
                player.Pose(clip, length * i / MeasureSteps);
                heights[i] = Vector3.Dot(hips.position - root.position, Vector3.up);
                min = Mathf.Min(min, heights[i]);
                max = Mathf.Max(max, heights[i]);
            }
            float threshold = min + (max - min) * 0.15f;
            for (int i = 0; i <= MeasureSteps; i++)
            {
                if (heights[i] <= threshold) return length * i / MeasureSteps;
            }
            return length * 0.5f;
        }

        /// <summary>Times (s) where a hand or foot is at a local maximum of forward reach, strongest first.</summary>
        private static List<float> ReachPeaks(MocapPlayer player, Animator animator, string clip, float length)
        {
            var reach = new float[MeasureSteps + 1];
            // Strikes travel along the direction the chest faces at the start of the clip.
            player.Pose(clip, 0f);
            var forward = ChestForward(animator);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var ends = new[]
            {
                animator.GetBoneTransform(HumanBodyBones.LeftHand), animator.GetBoneTransform(HumanBodyBones.RightHand),
                animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot),
            };
            for (int i = 0; i <= MeasureSteps; i++)
            {
                player.Pose(clip, length * i / MeasureSteps);
                float best = float.MinValue;
                foreach (var end in ends)
                {
                    if (end == null) continue;
                    best = Mathf.Max(best, Vector3.Dot(end.position - hips.position, forward));
                }
                reach[i] = best;
            }

            var peaks = new List<(float Time, float Reach)>();
            for (int i = 1; i < MeasureSteps; i++)
            {
                if (reach[i] >= reach[i - 1] && reach[i] > reach[i + 1]) peaks.Add((length * i / MeasureSteps, reach[i]));
            }
            if (peaks.Count == 0) peaks.Add((length * 0.4f, 0f));
            peaks.Sort((a, b) => b.Reach.CompareTo(a.Reach));
            var times = new List<float>();
            foreach (var p in peaks) times.Add(p.Time);
            return times;
        }

        /// <summary>The <paramref name="count"/> strongest peaks, in time order (fewer if the clip has fewer).</summary>
        private static float[] PickImpacts(List<float> peaksStrongestFirst, int count)
        {
            var chosen = peaksStrongestFirst.GetRange(0, Mathf.Min(count, peaksStrongestFirst.Count));
            chosen.Sort();
            return chosen.ToArray();
        }
    }
}
