using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 林冲 (豹子头) — former 八十万禁军枪棒教头, armed with the 丈八蛇矛. Spacing / poke character:
    /// the longest normals in the cast, a lunging thrust, an invincible rising spear, and the
    /// 回马枪 feint (step back, then thrust). Moves follow the novel: 拨草寻蛇 is the stance he
    /// beat 洪教头 with (第九回), and the super re-enacts 风雪山神庙.
    /// </summary>
    public static class LinChong
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals())
            {
                SplittingThrust(), FlickUp(),
                Lunge("linchong.236L", 12, 1000, 900, false), Lunge("linchong.236H", 15, 1250, 1100, true),
                Rising("linchong.623L", 5, 9, new FrameRange(1, 8), 34),
                Rising("linchong.623H", 6, 10, new FrameRange(1, 10), 40),
                TurningSpear("linchong.214L", 15, false), TurningSpear("linchong.214H", 17, true),
                Super(),
            };
            return new CharacterDef
            {
                Id = CharacterIds.LinChong,
                MaxHealth = 10000,
                WalkForwardSpeed = 380,
                WalkBackSpeed = 320,
                JumpSquatFrames = 4,
                JumpVelocityY = 1280,
                JumpVelocityX = 420,
                Gravity = 65,
                StandHurtbox = BoxSpec.CenteredCm(64, 0, 178),
                CrouchHurtbox = BoxSpec.CenteredCm(74, 0, 114),
                AirHurtbox = BoxSpec.CenteredCm(60, 20, 134),
                GroundPushbox = BoxSpec.CenteredCm(54, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(54, 40, 110),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("linchong.super", Motion.QuarterCircleForward, ButtonCombo.LightHeavy),
                    new CommandSpec("linchong.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("linchong.623H", Motion.DragonPunch, ButtonCombo.Heavy),
                    new CommandSpec("linchong.623L", Motion.DragonPunch, ButtonCombo.Light),
                    new CommandSpec("linchong.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("linchong.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("linchong.214H", Motion.QuarterCircleBack, ButtonCombo.Heavy),
                    new CommandSpec("linchong.214L", Motion.QuarterCircleBack, ButtonCombo.Light),
                    new CommandSpec("linchong.623L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("linchong.214L", Motion.Back, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("linchong.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("linchong.5HH", Motion.None, ButtonCombo.Heavy, After: "linchong.5H"),
                    new CommandSpec("linchong.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("linchong.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("linchong.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("linchong.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("linchong.6H", Motion.Forward, ButtonCombo.Heavy),
                    new CommandSpec("linchong.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("linchong.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags HeavyCancels = CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 点枪 st.L: quick spear jab with good reach
            Strike("linchong.5L", MoveKind.Normal, Posture.Standing, 5, 2, 9, BoxSpec.Cm(30, 110, 110, 25),
                new HitProperties { Damage = 320, Hitstun = 15, Blockstun = 11, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 扫臁枪 cr.L: low poke at the shin (棒打洪教头 — "望他臁儿骨上一扫")
            Strike("linchong.2L", MoveKind.Normal, Posture.Crouching, 6, 2, 10, BoxSpec.Cm(25, 0, 100, 25),
                new HitProperties { Damage = 280, Hitstun = 15, Blockstun = 11, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 中平枪 st.H: the "king of spear thrusts" — longest normal in the game, -6 on block
            Strike("linchong.5H", MoveKind.Normal, Posture.Standing, 11, 3, 18, BoxSpec.Cm(30, 95, 150, 30),
                new HitProperties { Damage = 950, Hitstun = 21, Blockstun = 15, Pushback = 1000, Strength = HitStrength.Heavy, MeterGain = 80 },
                HeavyCancels),
            // 拨草寻蛇 cr.H: low sweeping spear, hard knockdown
            Strike("linchong.2H", MoveKind.Normal, Posture.Crouching, 11, 4, 22, BoxSpec.Cm(20, 0, 140, 30),
                new HitProperties
                {
                    Damage = 950, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞枪点 j.L
            Strike("linchong.jL", MoveKind.Normal, Posture.Airborne, 6, 6, 8, BoxSpec.Cm(10, 10, 85, 40),
                new HitProperties { Damage = 420, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 })
                with { LandingRecovery = 2 },
            // 雪夜劈枪 j.H
            Strike("linchong.jH", MoveKind.Normal, Posture.Airborne, 9, 5, 10, BoxSpec.Cm(5, 0, 120, 60),
                new HitProperties
                {
                    Damage = 900, Hitstun = 19, Blockstun = 15, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { LandingRecovery = 3 },
        };

        // 劈山枪 6H: overhead downward spear chop.
        private static MoveData SplittingThrust() =>
            Strike("linchong.6H", MoveKind.Normal, Posture.Standing, 20, 3, 16, BoxSpec.Cm(30, 60, 130, 110),
                new HitProperties
                {
                    Damage = 900, Hitstun = 19, Blockstun = 13, Pushback = 800, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, GroundBounce = true, LaunchVx = 150, MeterGain = 80,
                }) with { IsCommandNormal = true, Steps = new[] { new MoveStep(1, 10, 150) } };

        // 挑枪 5H~H: flicks the opponent up for a juggle.
        private static MoveData FlickUp() =>
            Strike("linchong.5HH", MoveKind.Normal, Posture.Standing, 8, 3, 20, BoxSpec.Cm(20, 70, 120, 80),
                new HitProperties
                {
                    Damage = 650, Hitstun = 20, Blockstun = 14, Pushback = 500, Strength = HitStrength.Heavy,
                    LaunchVx = 150, LaunchVy = 1100, MeterGain = 80,
                }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 8, 250) } };

        // 丈八蛇矛·突 — lunging thrust that covers half the screen; the heavy version knocks down.
        private static MoveData Lunge(string id, int startup, int stepVx, int damage, bool heavy) =>
            Strike(id, MoveKind.Special, Posture.Standing, startup, 3, heavy ? 22 : 18, BoxSpec.Cm(30, 90, 150, 40),
                new HitProperties
                {
                    Damage = damage, ChipDamage = damage / 8, Hitstun = 22, Blockstun = 12, Pushback = 1000,
                    Strength = HitStrength.Heavy, Knockdown = heavy, WallBounce = heavy,
                    LaunchVx = heavy ? 1800 : 0, LaunchVy = heavy ? 1000 : 0, MeterGain = 100,
                }, CancelFlags.Super) with { Steps = new[] { new MoveStep(1, startup, stepVx) } };

        // 蛇矛挑天 — invincible rising spear (anti-air / reversal). Stays grounded, long recovery.
        private static MoveData Rising(string id, int startup, int lastActive, FrameRange invuln, int recovery) =>
            MultiHit(id, MoveKind.Special, Posture.Standing, lastActive + recovery, new[]
            {
                new HitWindow(startup, lastActive, BoxSpec.Cm(10, 70, 95, 160), new HitProperties
                {
                    Damage = 1000, ChipDamage = 120, Blockstun = 18, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 100,
                }),
            }, CancelFlags.Super) with { Invulnerable = invuln };

        // 回马枪 — feint retreat, then a sudden thrust. The heavy version dodges strikes while stepping back.
        private static MoveData TurningSpear(string id, int thrustFrame, bool heavy)
        {
            int retreatEnd = thrustFrame - 6;
            return Strike(id, MoveKind.Special, Posture.Standing, thrustFrame, 3, heavy ? 22 : 18, BoxSpec.Cm(30, 85, 160, 45),
                new HitProperties
                {
                    Damage = heavy ? 1100 : 900, ChipDamage = 120, Hitstun = 22, Blockstun = 13, Pushback = 1000,
                    Strength = HitStrength.Heavy, Knockdown = heavy,
                    LaunchVx = heavy ? 450 : 0, LaunchVy = heavy ? 900 : 0, MeterGain = 100,
                }, CancelFlags.Super) with
            {
                Steps = new[] { new MoveStep(1, retreatEnd, -700), new MoveStep(retreatEnd + 1, thrustFrame, 1500) },
                Invulnerable = heavy ? new FrameRange(3, retreatEnd) : null,
            };
        }

        // 风雪山神庙 — super: a storm of thrusts, then the finishing blow.
        private static MoveData Super()
        {
            var thrust = new HitProperties
            {
                Damage = 280, ChipDamage = 35, Hitstun = 30, Blockstun = 20, Pushback = 100,
                Strength = HitStrength.Medium,
            };
            var box = BoxSpec.Cm(10, 50, 150, 90);
            return MultiHit("linchong.super", MoveKind.Super, Posture.Standing, 64, new[]
            {
                new HitWindow(9, 10, box, thrust, 0),
                new HitWindow(13, 14, box, thrust, 1),
                new HitWindow(17, 18, box, thrust, 2),
                new HitWindow(21, 22, box, thrust, 3),
                new HitWindow(29, 31, box, new HitProperties
                {
                    Damage = 1500, ChipDamage = 150, Blockstun = 24, Pushback = 800, Strength = HitStrength.Super,
                    Knockdown = true, LaunchVx = 600, LaunchVy = 1500,
                }, 4),
            }) with
            {
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 11),
                Steps = new[] { new MoveStep(1, 9, 1500) },
            };
        }
    }
}
