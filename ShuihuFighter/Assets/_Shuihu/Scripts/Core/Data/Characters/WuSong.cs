using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 武松 — rushdown brawler (醉拳 / 打虎). Fast walk, strong light chains, an invincible
    /// rising punch (伏虎冲天拳) and a lunging punch (醉步冲拳) for combo enders.
    /// Display names live in the Unity localization table, keyed by move id.
    /// </summary>
    public static class WuSong
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals()) { LungeL(), LungeH(), RisingL(), RisingH(), Super() };
            return new CharacterDef
            {
                Id = CharacterIds.WuSong,
                MaxHealth = 10000,
                WalkForwardSpeed = 450,
                WalkBackSpeed = 350,
                JumpSquatFrames = 4,
                JumpVelocityY = 1300,
                JumpVelocityX = 450,
                Gravity = 65,
                StandHurtbox = BoxSpec.CenteredCm(60, 0, 170),
                CrouchHurtbox = BoxSpec.CenteredCm(70, 0, 110),
                AirHurtbox = BoxSpec.CenteredCm(56, 20, 130),
                GroundPushbox = BoxSpec.CenteredCm(50, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(50, 40, 110),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("wusong.super", Motion.QuarterCircleForward, ButtonCombo.LightHeavy),
                    new CommandSpec("wusong.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("wusong.623H", Motion.DragonPunch, ButtonCombo.Heavy),
                    new CommandSpec("wusong.623L", Motion.DragonPunch, ButtonCombo.Light),
                    new CommandSpec("wusong.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("wusong.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("wusong.623L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("wusong.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("wusong.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("wusong.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("wusong.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("wusong.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("wusong.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("wusong.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags HeavyCancels = CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 冲拳 st.L: 4f, +4 on hit / +2 on block
            Strike("wusong.5L", MoveKind.Normal, Posture.Standing, 4, 2, 7, BoxSpec.Cm(20, 110, 65, 30),
                new HitProperties { Damage = 300, Hitstun = 12, Blockstun = 10, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 低踢 cr.L: low
            Strike("wusong.2L", MoveKind.Normal, Posture.Crouching, 5, 2, 8, BoxSpec.Cm(15, 0, 65, 30),
                new HitProperties { Damage = 250, Hitstun = 12, Blockstun = 10, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 崩拳 st.H: steps forward
            Strike("wusong.5H", MoveKind.Normal, Posture.Standing, 8, 3, 16, BoxSpec.Cm(25, 100, 80, 40),
                new HitProperties { Damage = 800, Hitstun = 20, Blockstun = 15, Pushback = 900, Strength = HitStrength.Heavy, MeterGain = 80 },
                HeavyCancels) with { Steps = new[] { new MoveStep(1, 6, 150) } },
            // 扫堂腿 cr.H: low, hard knockdown, -10 on block
            Strike("wusong.2H", MoveKind.Normal, Posture.Crouching, 9, 3, 22, BoxSpec.Cm(20, 0, 100, 25),
                new HitProperties
                {
                    Damage = 900, Blockstun = 14, Pushback = 800, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞脚 j.L
            Strike("wusong.jL", MoveKind.Normal, Posture.Airborne, 5, 6, 6, BoxSpec.Cm(10, 20, 60, 40),
                new HitProperties { Damage = 400, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 })
                with { LandingRecovery = 2 },
            // 鹰击 j.H
            Strike("wusong.jH", MoveKind.Normal, Posture.Airborne, 8, 4, 10, BoxSpec.Cm(15, 30, 75, 50),
                new HitProperties
                {
                    Damage = 800, Hitstun = 18, Blockstun = 15, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }),
        };

        // 醉步冲拳 (light): combos from st.L, unsafe on block.
        private static MoveData LungeL() =>
            Strike("wusong.236L", MoveKind.Special, Posture.Standing, 10, 3, 18, BoxSpec.Cm(20, 90, 80, 50),
                new HitProperties
                {
                    Damage = 900, ChipDamage = 110, Hitstun = 22, Blockstun = 12, Pushback = 900,
                    Strength = HitStrength.Heavy, MeterGain = 100,
                },
                CancelFlags.Super) with { Steps = new[] { new MoveStep(1, 10, 1000) } };

        // 醉步冲拳 (heavy): longer lunge, knocks down.
        private static MoveData LungeH() =>
            Strike("wusong.236H", MoveKind.Special, Posture.Standing, 14, 3, 20, BoxSpec.Cm(20, 90, 85, 50),
                new HitProperties
                {
                    Damage = 1100, ChipDamage = 140, Blockstun = 12, Pushback = 1000, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 400, LaunchVy = 900, MeterGain = 100,
                },
                CancelFlags.Super) with { Steps = new[] { new MoveStep(1, 14, 1200) } };

        // 伏虎冲天拳 (light): invincible anti-air / reversal.
        private static MoveData RisingL() =>
            MultiHit("wusong.623L", MoveKind.Special, Posture.Standing, 50, new[]
            {
                new HitWindow(4, 8, BoxSpec.Cm(10, 60, 60, 120), new HitProperties
                {
                    Damage = 1000, ChipDamage = 120, Blockstun = 18, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 100,
                }),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(4, 150, 1100),
                Invulnerable = new FrameRange(1, 8),
                LandingRecovery = 14,
            };

        // 伏虎冲天拳 (heavy): two hits, longer invincibility, bigger punish on block.
        private static MoveData RisingH() =>
            MultiHit("wusong.623H", MoveKind.Special, Posture.Standing, 60, new[]
            {
                new HitWindow(4, 6, BoxSpec.Cm(10, 60, 60, 110), new HitProperties
                {
                    Damage = 700, ChipDamage = 80, Hitstun = 20, Blockstun = 16, Pushback = 300,
                    Strength = HitStrength.Heavy, LaunchVx = 150, LaunchVy = 1000, MeterGain = 60,
                }),
                new HitWindow(9, 13, BoxSpec.Cm(5, 80, 65, 120), new HitProperties
                {
                    Damage = 600, ChipDamage = 60, Blockstun = 16, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 60,
                }, 1),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(4, 200, 1350),
                Invulnerable = new FrameRange(1, 10),
                LandingRecovery = 18,
            };

        // 景阳冈·伏虎拳 — super: four jabs and a finishing uppercut.
        private static MoveData Super()
        {
            var jab = new HitProperties
            {
                Damage = 300, ChipDamage = 40, Hitstun = 30, Blockstun = 20, Pushback = 100,
                Strength = HitStrength.Medium,
            };
            var box = BoxSpec.Cm(10, 60, 100, 100);
            return MultiHit("wusong.super", MoveKind.Super, Posture.Standing, 60, new[]
            {
                new HitWindow(10, 11, box, jab, 0),
                new HitWindow(14, 15, box, jab, 1),
                new HitWindow(18, 19, box, jab, 2),
                new HitWindow(22, 23, box, jab, 3),
                new HitWindow(28, 30, box, new HitProperties
                {
                    Damage = 1400, ChipDamage = 150, Blockstun = 24, Pushback = 800, Strength = HitStrength.Super,
                    Knockdown = true, LaunchVx = 500, LaunchVy = 1600,
                }, 4),
            }) with
            {
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 12),
                Steps = new[] { new MoveStep(1, 10, 1500) },
            };
        }
    }
}
