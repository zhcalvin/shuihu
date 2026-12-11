using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Sim;

namespace Shuihu.Anim
{
    /// <summary>
    /// One motion-capture clip and how to fit it to the game: the used segment [Start, End] and, for
    /// attacks, the moments of contact (one per hit window) that get pinned to the active frames.
    /// Times in seconds of the clip.
    /// </summary>
    public sealed class MocapClip
    {
        public string Clip { get; }
        public float Length { get; }
        public float Start { get; }
        public float End { get; }
        public IReadOnlyList<float> Impacts { get; }
        public bool Loop { get; }

        public MocapClip(string clip, float length, float Start = 0f, float End = -1f, float[] Impacts = null, bool Loop = false)
        {
            if (string.IsNullOrEmpty(clip)) throw new ArgumentException("clip name required", nameof(clip));
            if (length <= 0f) throw new ArgumentException($"{clip}: length must be positive", nameof(length));
            Clip = clip;
            Length = length;
            this.Start = Math.Clamp(Start, 0f, length);
            this.End = End < 0f ? length : Math.Clamp(End, this.Start, length);
            foreach (var t in Impacts ?? Array.Empty<float>())
            {
                if (t < this.Start || t > this.End) throw new ArgumentException($"{clip}: impact {t} outside [{this.Start}, {this.End}]");
            }
            this.Impacts = Impacts ?? Array.Empty<float>();
            this.Loop = Loop;
        }
    }

    /// <summary>Keys for non-attack states in a <see cref="MocapSet"/>; attacks are keyed by move id.</summary>
    public static class MocapStates
    {
        public const string Idle = "idle";
        public const string Walk = "walk";
        public const string Crouch = "crouch";
        public const string Dash = "dash";
        public const string BackDash = "backdash";
        /// <summary>Whole jump: Start = take-off, End = touch-down.</summary>
        public const string Jump = "jump";
        public const string Block = "block";
        public const string BlockCrouch = "block_crouch";
        public const string Hit = "hit";
        public const string HitCrouch = "hit_crouch";
        /// <summary>Knocked into the air; its first impact (if any) is the moment of hitting the ground.</summary>
        public const string Launched = "launched";
        /// <summary>Falling to the ground and lying there; Impacts[0] = moment the body lands.</summary>
        public const string Knockdown = "knockdown";
        public const string GetUp = "getup";
    }

    public sealed class MocapSet
    {
        private readonly IReadOnlyDictionary<string, MocapClip> _clips;

        public MocapSet(IReadOnlyDictionary<string, MocapClip> clips)
        {
            _clips = clips ?? throw new ArgumentNullException(nameof(clips));
        }

        public MocapClip Get(string key) => key != null && _clips.TryGetValue(key, out var c) ? c : null;

        public IEnumerable<MocapClip> All => _clips.Values;
    }

    public sealed record MocapSample(string Clip, float Time);

    /// <summary>
    /// Pure function from simulation state to "which clip, at what time". Attacks are time-warped so
    /// each contact moment in the clip lands on its hit window's first frame; everything else plays at
    /// real-time speed or is stretched over the state's duration. Null = no clip, use procedural poses.
    /// </summary>
    public static class MocapTiming
    {
        private const float Fps = 60f;
        private const float AssumedLaunchVy = 1100f;
        private const int MaxGetUpFrames = 40;

        public static MocapSample Sample(FighterState f, MocapSet set)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (set == null) throw new ArgumentNullException(nameof(set));

            switch (f.Action)
            {
                case FighterAction.Attack: return AttackSample(f, set.Get(f.MoveId));
                case FighterAction.WalkForward: return Looped(set.Get(MocapStates.Walk), f.ActionFrame, false);
                case FighterAction.WalkBack: return Looped(set.Get(MocapStates.Walk), f.ActionFrame, true);
                case FighterAction.Crouch: return Looped(set.Get(MocapStates.Crouch), f.ActionFrame, false);
                case FighterAction.Dash: return Stretched(set.Get(MocapStates.Dash), f.ActionFrame, f.Def.DashFrames);
                case FighterAction.BackDash: return Stretched(set.Get(MocapStates.BackDash), f.ActionFrame, f.Def.BackDashFrames);
                case FighterAction.JumpSquat: return JumpSquat(set.Get(MocapStates.Jump), f);
                case FighterAction.Jump: return Airborne(set.Get(MocapStates.Jump), f.Vy, f.Def.JumpVelocityY);
                case FighterAction.Landing: return Landing(set.Get(MocapStates.Jump), f);
                case FighterAction.Blockstun:
                    return Held(set.Get(f.Crouching ? MocapStates.BlockCrouch : MocapStates.Block) ?? set.Get(MocapStates.Block), f.ActionFrame);
                case FighterAction.Hitstun:
                    return Stretched(set.Get(f.Crouching ? MocapStates.HitCrouch : MocapStates.Hit) ?? set.Get(MocapStates.Hit),
                        f.ActionFrame, f.ActionFrame + f.StunFrames);
                case FighterAction.Launched: return LaunchedSample(set, f);
                case FighterAction.Knockdown: return KnockdownSample(set, f);
                default: return Looped(set.Get(MocapStates.Idle), f.ActionFrame, false);
            }
        }

        private static MocapSample AttackSample(FighterState f, MocapClip clip)
        {
            if (clip == null) return null;
            var move = f.Def.Move(f.MoveId);
            var keys = new List<(float Frame, float Time)> { (1f, clip.Start) };
            int pinned = Math.Min(clip.Impacts.Count, move.Hits.Count);
            for (int i = 0; i < pinned; i++) keys.Add((move.Hits[i].StartFrame, clip.Impacts[i]));
            keys.Add((Math.Max(move.TotalFrames, 2), clip.End));
            return new MocapSample(clip.Clip, Piecewise(keys, f.ActionFrame));
        }

        /// <summary>Linear interpolation through (frame, time) keys; flat outside the range.</summary>
        private static float Piecewise(List<(float Frame, float Time)> keys, float frame)
        {
            if (frame <= keys[0].Frame) return keys[0].Time;
            for (int i = 1; i < keys.Count; i++)
            {
                var (f1, t1) = keys[i];
                if (frame > f1) continue;
                var (f0, t0) = keys[i - 1];
                if (f1 <= f0) return t1;
                return t0 + (t1 - t0) * (frame - f0) / (f1 - f0);
            }
            return keys[keys.Count - 1].Time;
        }

        private static MocapSample Looped(MocapClip clip, int frame, bool reverse)
        {
            if (clip == null) return null;
            float span = clip.End - clip.Start;
            float t = ((frame - 1) / Fps) % span;
            return new MocapSample(clip.Clip, clip.Start + (reverse ? span - t : t));
        }

        private static MocapSample Stretched(MocapClip clip, int frame, int totalFrames)
        {
            if (clip == null) return null;
            float u = totalFrames <= 1 ? 1f : Math.Clamp((frame - 1f) / (totalFrames - 1f), 0f, 1f);
            return new MocapSample(clip.Clip, clip.Start + (clip.End - clip.Start) * u);
        }

        private static MocapSample Held(MocapClip clip, int frame)
        {
            if (clip == null) return null;
            return new MocapSample(clip.Clip, Math.Min(clip.Start + (frame - 1) / Fps, clip.End));
        }

        private static MocapSample JumpSquat(MocapClip jump, FighterState f)
        {
            if (jump == null) return null;
            float u = Math.Clamp(f.ActionFrame / (float)Math.Max(1, f.Def.JumpSquatFrames), 0f, 1f);
            float windup = Math.Min(jump.Start, 0.25f);
            return new MocapSample(jump.Clip, jump.Start - windup * (1f - u));
        }

        private static MocapSample Airborne(MocapClip clip, int vy, float launchVy)
        {
            if (clip == null) return null;
            float v0 = Math.Max(1f, launchVy);
            float u = Math.Clamp((v0 - vy) / (2f * v0), 0f, 1f);
            return new MocapSample(clip.Clip, clip.Start + (clip.End - clip.Start) * u);
        }

        private static MocapSample Landing(MocapClip jump, FighterState f)
        {
            if (jump == null) return null;
            return new MocapSample(jump.Clip, Math.Min(jump.End + (f.ActionFrame - 1) / Fps, jump.Length));
        }

        private static MocapSample LaunchedSample(MocapSet set, FighterState f)
        {
            var launched = set.Get(MocapStates.Launched);
            if (launched != null) return Airborne(launched, f.Vy, AssumedLaunchVy);
            var down = set.Get(MocapStates.Knockdown);
            if (down == null) return null;
            float ground = down.Impacts.Count > 0 ? down.Impacts[0] : down.Start;
            var airborne = new MocapClip(down.Clip, down.Length, down.Start, ground);
            return Airborne(airborne, f.Vy, AssumedLaunchVy);
        }

        private static MocapSample KnockdownSample(MocapSet set, FighterState f)
        {
            var down = set.Get(MocapStates.Knockdown);
            var getUp = set.Get(MocapStates.GetUp);
            int total = f.ActionFrame + f.StunFrames;
            int window = Math.Min(MaxGetUpFrames, (int)(total * 0.6f));

            if (f.Health > 0 && getUp != null && f.StunFrames < window)
            {
                return Stretched(getUp, window - f.StunFrames, window);
            }
            if (down == null) return null;
            float ground = down.Impacts.Count > 0 ? down.Impacts[0] : down.Start;
            return new MocapSample(down.Clip, Math.Min(ground + (f.ActionFrame - 1) / Fps, down.End));
        }
    }
}
