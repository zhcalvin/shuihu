using Shuihu.Core.Data;

namespace Shuihu.Core
{
    /// <summary>
    /// Global combat constants. Hit-feel knobs (hitstop, pushback decay, scaling) live here so they
    /// can be tuned in one place. All values are frames or integer units.
    /// </summary>
    public static class CombatTuning
    {
        // Meter (怒气): 3 bars.
        public const int MeterPerBar = 1000;
        public const int MaxMeter = MeterPerBar * 3;

        // Hitstop (hit pause) — the single biggest contributor to 打击感.
        public const int HitstopLight = 7;
        public const int HitstopMedium = 10;
        public const int HitstopHeavy = 13;
        public const int HitstopSuper = 16;
        public const int CounterHitstopBonus = 4;
        public const int BlockHitstopReduction = 2;
        public const int MinHitstop = 4;
        public const int ThrowHitstop = 18;
        public const int KoHitstop = 30;

        // Counter hits.
        public const int CounterDamagePercent = 120;
        public const int CounterHitstunBonus = 2;

        // Combo damage scaling: 100%, 100%, then -10% per hit down to the floor.
        public const int ScalingStep = 10;
        public const int MinScalingPercent = 30;
        public const int SuperMinScalingPercent = 50;

        /// <summary>One-button (绝) specials trade damage for ease of input.</summary>
        public const int AssistedDamagePercent = 80;

        // Juggles and knockdowns.
        public const int MaxJuggle = 3;
        public const int DefaultJuggleVx = 250;
        public const int DefaultJuggleVy = 900;
        public const int SoftKnockdownFrames = 24;
        public const int HardKnockdownFrames = 45;
        public const int JumpLandingFrames = 2;
        public const int KoLaunchVx = 300;
        public const int KoLaunchVy = 900;

        // Bounces (弹地 / 踢飞).
        /// <summary>Downward speed of a standing opponent slammed by a ground-bounce hit.</summary>
        public const int SlamVy = -400;
        public const int GroundBounceVy = 1000;
        public const int GroundBounceKeepVxPercent = 40;
        public const int WallBounceVy = 700;
        public const int WallBounceKeepVxPercent = 45;

        // Pushback slide: velocity keeps this percent each frame until it drops below the minimum.
        public const int PushbackDecayPercent = 80;
        public const int MinPushVelocity = 30;
        public const int BlockPushbackPercent = 120;

        /// <summary>A move may be cancelled until this many frames after its last active frame (on contact).</summary>
        public const int CancelLeewayFrames = 6;

        public static int HitstopFor(HitStrength strength)
        {
            switch (strength)
            {
                case HitStrength.Medium: return HitstopMedium;
                case HitStrength.Heavy: return HitstopHeavy;
                case HitStrength.Super: return HitstopSuper;
                default: return HitstopLight;
            }
        }

        /// <summary>Damage percent for the hit after <paramref name="hitsTaken"/> previous combo hits.</summary>
        public static int ComboScalePercent(int hitsTaken, MoveKind kind)
        {
            int scale = hitsTaken < 2 ? 100 : 100 - hitsTaken * ScalingStep;
            int floor = kind == MoveKind.Super ? SuperMinScalingPercent : MinScalingPercent;
            return scale < floor ? floor : scale;
        }
    }
}
