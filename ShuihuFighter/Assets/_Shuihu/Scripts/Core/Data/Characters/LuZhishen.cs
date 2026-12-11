using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 鲁智深 — heavy grappler with the 水磨禅杖 (staff). Slow walk, long reach, more health,
    /// and an unblockable command grab (倒拔垂杨柳) that makes blocking risky.
    /// </summary>
    public static class LuZhishen
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals())
            {
                MountainSplitter(),
                ReverseSweep(),
                Grab("luzhishen.214L", 6, 34, 70, 1800),
                Grab("luzhishen.214H", 8, 38, 95, 2000),
                Whirlwind("luzhishen.236L", 11, 600, 500, 700, false),
                Whirlwind("luzhishen.236H", 13, 750, 600, 800, true),
                Super(),
            };
            return new CharacterDef
            {
                Id = CharacterIds.LuZhishen,
                MaxHealth = 11000,
                WalkForwardSpeed = 320,
                WalkBackSpeed = 260,
                JumpSquatFrames = 5,
                JumpVelocityY = 1250,
                JumpVelocityX = 380,
                Gravity = 65,
                StandHurtbox = BoxSpec.CenteredCm(76, 0, 185),
                CrouchHurtbox = BoxSpec.CenteredCm(84, 0, 120),
                AirHurtbox = BoxSpec.CenteredCm(70, 20, 140),
                GroundPushbox = BoxSpec.CenteredCm(64, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(60, 40, 110),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("luzhishen.super", Motion.QuarterCircleForward, ButtonCombo.LightHeavy),
                    new CommandSpec("luzhishen.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("luzhishen.214H", Motion.QuarterCircleBack, ButtonCombo.Heavy),
                    new CommandSpec("luzhishen.214L", Motion.QuarterCircleBack, ButtonCombo.Light),
                    new CommandSpec("luzhishen.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("luzhishen.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("luzhishen.214L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("luzhishen.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("luzhishen.5HH", Motion.None, ButtonCombo.Heavy, After: "luzhishen.5H"),
                    new CommandSpec("luzhishen.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("luzhishen.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("luzhishen.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("luzhishen.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("luzhishen.6H", Motion.Forward, ButtonCombo.Heavy),
                    new CommandSpec("luzhishen.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("luzhishen.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags NormalCancels = CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 杖尖点 st.L: long-range poke, +1 on block
            Strike("luzhishen.5L", MoveKind.Normal, Posture.Standing, 6, 2, 9, BoxSpec.Cm(30, 110, 95, 25),
                new HitProperties { Damage = 350, Hitstun = 15, Blockstun = 11, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 铲地杖 cr.L: low
            Strike("luzhishen.2L", MoveKind.Normal, Posture.Crouching, 7, 2, 10, BoxSpec.Cm(25, 0, 90, 25),
                new HitProperties { Damage = 300, Hitstun = 15, Blockstun = 11, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 横扫禅杖 st.H: long arc, slow, -9 on block
            Strike("luzhishen.5H", MoveKind.Normal, Posture.Standing, 13, 4, 22, BoxSpec.Cm(20, 80, 115, 70),
                new HitProperties { Damage = 1100, Hitstun = 22, Blockstun = 16, Pushback = 1100, Strength = HitStrength.Heavy, MeterGain = 80 },
                NormalCancels),
            // 倒地扫 cr.H: low, hard knockdown
            Strike("luzhishen.2H", MoveKind.Normal, Posture.Crouching, 12, 4, 24, BoxSpec.Cm(20, 0, 130, 30),
                new HitProperties
                {
                    Damage = 1000, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞踹 j.L
            Strike("luzhishen.jL", MoveKind.Normal, Posture.Airborne, 6, 6, 8, BoxSpec.Cm(10, 10, 70, 50),
                new HitProperties { Damage = 450, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 }),
            // 泰山压顶 j.H
            Strike("luzhishen.jH", MoveKind.Normal, Posture.Airborne, 10, 6, 10, BoxSpec.Cm(0, 0, 110, 70),
                new HitProperties
                {
                    Damage = 1000, Hitstun = 20, Blockstun = 16, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { LandingRecovery = 4 },
        };

        // 禅杖劈山 6H: very slow overhead staff chop with huge reach.
        private static MoveData MountainSplitter() =>
            Strike("luzhishen.6H", MoveKind.Normal, Posture.Standing, 22, 4, 18, BoxSpec.Cm(30, 50, 140, 120),
                new HitProperties
                {
                    Damage = 1000, Hitstun = 20, Blockstun = 14, Pushback = 800, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 90,
                }) with { IsCommandNormal = true };

        // 回身扫杖 5H~H: follow-up low sweep that knocks down.
        private static MoveData ReverseSweep() =>
            Strike("luzhishen.5HH", MoveKind.Normal, Posture.Standing, 10, 3, 24, BoxSpec.Cm(25, 0, 140, 35),
                new HitProperties
                {
                    Damage = 700, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 250, LaunchVy = 600, MeterGain = 80,
                });

        // 倒拔垂杨柳 — command grab: unblockable, whiffs on airborne opponents, very punishable.
        private static MoveData Grab(string id, int startup, int recovery, int rangeCm, int damage) =>
            Strike(id, MoveKind.Special, Posture.Standing, startup, 3, recovery, BoxSpec.Cm(0, 0, rangeCm, 150),
                new HitProperties
                {
                    Damage = damage, Strength = HitStrength.Heavy, Knockdown = true,
                    LaunchVx = 150, LaunchVy = 1500, MeterGain = 150,
                }) with { IsThrow = true };

        // 旋风禅杖 — advancing two-hit spin.
        private static MoveData Whirlwind(string id, int firstHit, int stepVx, int dmg1, int dmg2, bool knockdown)
        {
            var box = BoxSpec.Cm(10, 60, 110, 80);
            int secondHit = firstHit + 6;
            return MultiHit(id, MoveKind.Special, Posture.Standing, secondHit + 2 + 20, new[]
            {
                new HitWindow(firstHit, firstHit + 2, box, new HitProperties
                {
                    Damage = dmg1, ChipDamage = dmg1 / 8, Hitstun = 20, Blockstun = 12, Pushback = 300,
                    Strength = HitStrength.Medium, MeterGain = 60,
                }),
                new HitWindow(secondHit, secondHit + 2, box, new HitProperties
                {
                    Damage = dmg2, ChipDamage = dmg2 / 8, Hitstun = 20, Blockstun = 14, Pushback = 900,
                    Strength = HitStrength.Heavy, Knockdown = knockdown,
                    LaunchVx = knockdown ? 400 : 0, LaunchVy = knockdown ? 900 : 0, MeterGain = 60,
                }, 1),
            }, CancelFlags.Super) with { Steps = new[] { new MoveStep(1, secondHit + 2, stepVx) } };
        }

        // 醉打山门 — super: three staff blows and a gate-smashing finisher.
        private static MoveData Super()
        {
            var blow = new HitProperties
            {
                Damage = 350, ChipDamage = 45, Hitstun = 30, Blockstun = 20, Pushback = 100,
                Strength = HitStrength.Medium,
            };
            var box = BoxSpec.Cm(10, 40, 130, 120);
            return MultiHit("luzhishen.super", MoveKind.Super, Posture.Standing, 64, new[]
            {
                new HitWindow(8, 9, box, blow, 0),
                new HitWindow(13, 14, box, blow, 1),
                new HitWindow(18, 19, box, blow, 2),
                new HitWindow(26, 28, box, new HitProperties
                {
                    Damage = 1500, ChipDamage = 150, Blockstun = 24, Pushback = 800, Strength = HitStrength.Super,
                    Knockdown = true, LaunchVx = 600, LaunchVy = 1500,
                }, 3),
            }) with
            {
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 10),
                Steps = new[] { new MoveStep(1, 8, 1800) },
            };
        }
    }
}
