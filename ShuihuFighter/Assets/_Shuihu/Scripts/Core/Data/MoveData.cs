using System;
using System.Collections.Generic;

namespace Shuihu.Core.Data
{
    public enum MoveKind { Normal, Special, Super }

    public enum HitLevel { Mid, Low, Overhead }

    /// <summary>Drives hitstop length and how hard the presentation layer shakes/flashes.</summary>
    public enum HitStrength { Light, Medium, Heavy, Super }

    public enum Posture { Standing, Crouching, Airborne }

    [Flags]
    public enum CancelFlags
    {
        None = 0,
        Chain = 1 << 0,   // light normal -> light or heavy normal (not command normals)
        Special = 1 << 1,
        Super = 1 << 2,
    }

    public sealed record HitProperties
    {
        public int Damage { get; init; }
        public int ChipDamage { get; init; }
        public int Hitstun { get; init; }
        public int Blockstun { get; init; }
        /// <summary>Initial push velocity (units/frame) applied to the defender; decays every frame.</summary>
        public int Pushback { get; init; }
        public HitLevel Level { get; init; } = HitLevel.Mid;
        public HitStrength Strength { get; init; } = HitStrength.Light;
        /// <summary>Hard knockdown: the defender is launched and stays down longer.</summary>
        public bool Knockdown { get; init; }
        public int LaunchVx { get; init; }
        public int LaunchVy { get; init; }
        /// <summary>弹地: the defender is slammed down and bounces back up once, open to a juggle.</summary>
        public bool GroundBounce { get; init; }
        /// <summary>踢飞: the defender flies into the wall (or screen edge) and bounces back once.</summary>
        public bool WallBounce { get; init; }
        public int MeterGain { get; init; }
    }

    /// <summary>A hitbox active on [StartFrame, EndFrame]. Each Group can connect once per move.</summary>
    public sealed record HitWindow(int StartFrame, int EndFrame, BoxSpec Box, HitProperties Props, int Group = 0);

    /// <summary>Moves the fighter forward by Vx units per frame during the range.</summary>
    public sealed record MoveStep(int StartFrame, int EndFrame, int Vx);

    /// <summary>Makes the fighter airborne on Frame with the given velocity (rising attacks).</summary>
    public sealed record MoveLaunch(int Frame, int Vx, int Vy);

    /// <summary>
    /// A missile the move fires on <see cref="SpawnFrame"/> (燕青's 川弩 bolt). It starts at
    /// (OffsetX, OffsetY) from the fighter's feet, flies Vx units per frame the way the fighter faces
    /// for at most Lifetime frames, and hits once with Props. Box is authored around the missile's
    /// position as if it flew right.
    /// </summary>
    public sealed record ProjectileSpec(int SpawnFrame, int OffsetX, int OffsetY, int Vx, int Lifetime, BoxSpec Box, HitProperties Props);

    /// <summary>
    /// Frame data for one move. Frame 1 is the first frame the move is out; a move with
    /// startup 4 hits on its 4th frame. Data only; the simulation interprets it.
    /// </summary>
    public sealed record MoveData
    {
        public string Id { get; init; }
        public MoveKind Kind { get; init; }
        public Posture Posture { get; init; }
        public bool IsThrow { get; init; }
        /// <summary>A throw that catches jumping opponents instead of grounded ones (anti-air throw).</summary>
        public bool CatchesAirborne { get; init; }
        /// <summary>Direction + button normal (e.g. 6H overhead): light normals can't chain into it.</summary>
        public bool IsCommandNormal { get; init; }
        public int TotalFrames { get; init; }
        public IReadOnlyList<HitWindow> Hits { get; init; } = Array.Empty<HitWindow>();
        public IReadOnlyList<MoveStep> Steps { get; init; } = Array.Empty<MoveStep>();
        public MoveLaunch Launch { get; init; }
        /// <summary>Fired missile, if any; its spawn frame counts as the move's active moment.</summary>
        public ProjectileSpec Projectile { get; init; }
        public FrameRange Invulnerable { get; init; }
        public CancelFlags CancelOnContact { get; init; }
        public int MeterCost { get; init; }
        public int SuperFreezeFrames { get; init; }
        /// <summary>Recovery after landing if the move ends airborne (air normals, rising attacks).</summary>
        public int LandingRecovery { get; init; } = 3;
        /// <summary>Extra hurtbox on the attacking limb so whiffs can be punished.</summary>
        public BoxSpec? HurtExtension { get; init; }
        public FrameRange HurtExtensionFrames { get; init; }

        public int FirstActiveFrame
        {
            get
            {
                int min = Projectile?.SpawnFrame ?? int.MaxValue;
                foreach (var h in Hits) min = Math.Min(min, h.StartFrame);
                return min == int.MaxValue ? 0 : min;
            }
        }

        public int LastActiveFrame
        {
            get
            {
                int max = Projectile?.SpawnFrame ?? 0;
                foreach (var h in Hits) max = Math.Max(max, h.EndFrame);
                return max;
            }
        }

        /// <summary>Moments of contact: each hit window's first frame, then the frame the missile leaves.</summary>
        public int ContactCount => Hits.Count + (Projectile != null ? 1 : 0);

        public int ContactFrame(int index) => index < Hits.Count ? Hits[index].StartFrame : Projectile.SpawnFrame;

        public HitStrength PrimaryStrength =>
            Hits.Count > 0 ? Hits[0].Props.Strength : Projectile?.Props.Strength ?? HitStrength.Light;

        public bool IsLightNormal => Kind == MoveKind.Normal && PrimaryStrength == HitStrength.Light;

        public int StepVelocityAt(int frame)
        {
            foreach (var s in Steps)
            {
                if (frame >= s.StartFrame && frame <= s.EndFrame) return s.Vx;
            }
            return 0;
        }
    }
}
