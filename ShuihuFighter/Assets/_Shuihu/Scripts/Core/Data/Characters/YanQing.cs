using System;
using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 燕青 (浪子) — 卢俊义's young servant from 大名府 and the best 相扑 wrestler of 梁山泊. At the 泰岳
    /// contest he slipped under the giant 擎天柱任原's arm, lifted him, spun him round four or five
    /// times (鹁鸽旋) and threw him head first off the stage (第七十四回). He also carried a 川弩 and never
    /// wasted a bolt (第六十二回, shooting the guards to save 卢俊义). A nimble grappler: the crossbow
    /// makes opponents come to him, a running spin-throw answers blocking, an anti-air throw jumping.
    /// </summary>
    public static class YanQing
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals())
            {
                SwallowKick(), SkyPalm(),
                Crossbow("yanqing.236L", 13, 28, 850, 75, 550),
                Crossbow("yanqing.236H", 15, 30, 1300, 50, 650),
                PigeonSpin("yanqing.214L", 8, 1100, 1500),
                PigeonSpin("yanqing.214H", 12, 1150, 1700),
                Upend("yanqing.623L", 5, 9, BoxSpec.Cm(-10, 90, 100, 140), new FrameRange(1, 6), 26, 1300),
                Upend("yanqing.623H", 5, 12, BoxSpec.Cm(-15, 80, 115, 160), new FrameRange(1, 9), 30, 1500),
                Super(),
            };
            return new CharacterDef
            {
                Id = CharacterIds.YanQing,
                MaxHealth = 9800,
                WalkForwardSpeed = 455,
                WalkBackSpeed = 360,
                JumpSquatFrames = 4,
                JumpVelocityY = 1320,
                JumpVelocityX = 480,
                Gravity = 68,
                DashSpeed = 1000,
                StandHurtbox = BoxSpec.CenteredCm(58, 0, 174),
                CrouchHurtbox = BoxSpec.CenteredCm(66, 0, 110),
                AirHurtbox = BoxSpec.CenteredCm(54, 20, 130),
                GroundPushbox = BoxSpec.CenteredCm(62, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(50, 40, 108),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("yanqing.super", Motion.QuarterCircleForward, ButtonCombo.LightHeavy),
                    new CommandSpec("yanqing.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("yanqing.623H", Motion.DragonPunch, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.623L", Motion.DragonPunch, ButtonCombo.Light),
                    new CommandSpec("yanqing.214H", Motion.QuarterCircleBack, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.214L", Motion.QuarterCircleBack, ButtonCombo.Light),
                    new CommandSpec("yanqing.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("yanqing.623L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("yanqing.214L", Motion.Back, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("yanqing.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("yanqing.5HH", Motion.None, ButtonCombo.Heavy, After: "yanqing.5H"),
                    new CommandSpec("yanqing.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("yanqing.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("yanqing.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("yanqing.6H", Motion.Forward, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("yanqing.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags HeavyCancels = CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 快掌 st.L: a quick open-hand slap
            Strike("yanqing.5L", MoveKind.Normal, Posture.Standing, 5, 2, 9, BoxSpec.Cm(20, 100, 72, 30),
                new HitProperties { Damage = 300, Hitstun = 13, Blockstun = 10, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 勾脚 cr.L: a wrestler's hooking kick at the shin
            Strike("yanqing.2L", MoveKind.Normal, Posture.Crouching, 5, 2, 10, BoxSpec.Cm(15, 0, 85, 30),
                new HitProperties { Damage = 260, Hitstun = 13, Blockstun = 10, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 穿心拳 st.H: a stepping straight punch to the chest
            Strike("yanqing.5H", MoveKind.Normal, Posture.Standing, 8, 3, 18, BoxSpec.Cm(20, 90, 85, 50),
                new HitProperties
                {
                    Damage = 800, Hitstun = 20, Blockstun = 15, Pushback = 800, Strength = HitStrength.Heavy, MeterGain = 80,
                }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 6, 200) } },
            // 扫堂腿 cr.H: sweep, hard knockdown
            Strike("yanqing.2H", MoveKind.Normal, Posture.Crouching, 10, 3, 22, BoxSpec.Cm(20, 0, 105, 30),
                new HitProperties
                {
                    Damage = 850, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞脚 j.L
            Strike("yanqing.jL", MoveKind.Normal, Posture.Airborne, 5, 5, 8, BoxSpec.Cm(10, 20, 70, 45),
                new HitProperties { Damage = 420, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 }),
            // 踏雪腿 j.H: both feet driven down
            Strike("yanqing.jH", MoveKind.Normal, Posture.Airborne, 8, 4, 10, BoxSpec.Cm(10, 10, 80, 60),
                new HitProperties
                {
                    Damage = 880, Hitstun = 19, Blockstun = 15, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { LandingRecovery = 3 },
        };

        // 飞燕踢 6H: a hopping overhead kick that covers ground.
        private static MoveData SwallowKick() =>
            Strike("yanqing.6H", MoveKind.Normal, Posture.Standing, 18, 3, 16, BoxSpec.Cm(20, 60, 85, 90),
                new HitProperties
                {
                    Damage = 800, Hitstun = 19, Blockstun = 13, Pushback = 800, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { IsCommandNormal = true, Steps = new[] { new MoveStep(1, 14, 380) } };

        // 托天掌 5H~H: a rising palm under the chin that knocks down.
        private static MoveData SkyPalm() =>
            Strike("yanqing.5HH", MoveKind.Normal, Posture.Standing, 8, 3, 22, BoxSpec.Cm(10, 90, 75, 110),
                new HitProperties
                {
                    Damage = 700, Blockstun = 14, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 1200, MeterGain = 80,
                }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 7, 300) } };

        // 川弩: one short bolt from the hand crossbow at chest height. Crouching under it is not
        // enough, jumping over it is; up close the long reload is punishable.
        private static MoveData Crossbow(string id, int spawn, int recovery, int vx, int lifetime, int damage) =>
            MultiHit(id, MoveKind.Special, Posture.Standing, spawn + recovery, Array.Empty<HitWindow>()) with
            {
                Projectile = new ProjectileSpec(spawn, Units.Cm(70), Units.Cm(112), vx, lifetime, BoxSpec.Cm(-25, -15, 50, 30),
                    new HitProperties
                    {
                        Damage = damage, ChipDamage = damage / 8, Hitstun = 24, Blockstun = 16, Pushback = 700,
                        Strength = HitStrength.Medium, MeterGain = 60,
                    }),
            };

        // 鹁鸽旋: dart in, slip under the arm, lift and spin them round and hurl them away. A throw:
        // beats blocking, misses jumpers, and a whiff leaves him wide open.
        private static MoveData PigeonSpin(string id, int runFrames, int runVx, int damage) =>
            Strike(id, MoveKind.Special, Posture.Standing, runFrames + 2, 3, 32, BoxSpec.Cm(0, 0, 75, 150),
                new HitProperties
                {
                    Damage = damage, Strength = HitStrength.Heavy, Knockdown = true,
                    LaunchVx = 450, LaunchVy = 1300, MeterGain = 150,
                }) with { IsThrow = true, Steps = new[] { new MoveStep(1, runFrames, runVx) } };

        // 倒栽葱: snatch a jumping opponent out of the air and plant them head first behind him.
        private static MoveData Upend(string id, int start, int end, BoxSpec reach, FrameRange invulnerable, int recovery, int damage) =>
            MultiHit(id, MoveKind.Special, Posture.Standing, end + recovery, new[]
            {
                new HitWindow(start, end, reach, new HitProperties
                {
                    Damage = damage, Strength = HitStrength.Heavy, Knockdown = true,
                    LaunchVx = -500, LaunchVy = 1100, MeterGain = 120,
                }),
            }) with { IsThrow = true, CatchesAirborne = true, Invulnerable = invulnerable };

        // 智扑擎天柱 — super: the throw that beat 任原. Invincible start-up, a burst forward, and the
        // whole 鹁鸽旋 at full strength.
        private static MoveData Super() =>
            Strike("yanqing.super", MoveKind.Super, Posture.Standing, 8, 3, 44, BoxSpec.Cm(0, 0, 85, 160),
                new HitProperties
                {
                    Damage = 3200, Strength = HitStrength.Super, Knockdown = true, LaunchVx = 600, LaunchVy = 1700,
                }) with
            {
                IsThrow = true,
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 10),
                Steps = new[] { new MoveStep(1, 6, 1400) },
            };
    }
}
