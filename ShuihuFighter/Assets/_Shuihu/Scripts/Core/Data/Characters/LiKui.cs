using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 李逵 (黑旋风) — the wild brute with two broad axes (板斧). Slower than Wu Song but every hit hurts:
    /// an advancing whirlwind of axes (黑旋风), an invincible rising axe, a charging tackle that dodges
    /// strikes, and a super re-enacting 沂岭杀四虎 (killing four tigers on Yi Ridge, 第四十三回).
    /// </summary>
    public static class LiKui
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals())
            {
                MountainSplitter(), AxeUpswing(),
                Whirlwind("likui.236L", false), Whirlwind("likui.236H", true),
                RisingL(), RisingH(),
                Tackle("likui.214L", false), Tackle("likui.214H", true),
                Super(),
            };
            return new CharacterDef
            {
                Id = CharacterIds.LiKui,
                MaxHealth = 10800,
                WalkForwardSpeed = 360,
                WalkBackSpeed = 300,
                JumpSquatFrames = 5,
                JumpVelocityY = 1240,
                JumpVelocityX = 420,
                Gravity = 66,
                StandHurtbox = BoxSpec.CenteredCm(66, 0, 182),
                CrouchHurtbox = BoxSpec.CenteredCm(76, 0, 116),
                AirHurtbox = BoxSpec.CenteredCm(62, 20, 136),
                GroundPushbox = BoxSpec.CenteredCm(70, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(56, 40, 110),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("likui.super", Motion.DoubleQuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("likui.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("likui.623H", Motion.DragonPunch, ButtonCombo.Heavy),
                    new CommandSpec("likui.623L", Motion.DragonPunch, ButtonCombo.Light),
                    new CommandSpec("likui.214H", Motion.QuarterCircleBack, ButtonCombo.Heavy),
                    new CommandSpec("likui.214L", Motion.QuarterCircleBack, ButtonCombo.Light),
                    new CommandSpec("likui.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("likui.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("likui.623L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("likui.214L", Motion.Back, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("likui.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("likui.5HH", Motion.None, ButtonCombo.Heavy, After: "likui.5H"),
                    new CommandSpec("likui.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("likui.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("likui.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("likui.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("likui.6H", Motion.Forward, ButtonCombo.Heavy),
                    new CommandSpec("likui.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("likui.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags HeavyCancels = CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 斧柄捣 st.L: a quick jab with the axe handle
            Strike("likui.5L", MoveKind.Normal, Posture.Standing, 5, 2, 9, BoxSpec.Cm(20, 105, 75, 30),
                new HitProperties { Damage = 330, Hitstun = 13, Blockstun = 10, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 砍脚 cr.L: low chop at the shins
            Strike("likui.2L", MoveKind.Normal, Posture.Crouching, 6, 2, 10, BoxSpec.Cm(15, 0, 75, 30),
                new HitProperties { Damage = 290, Hitstun = 13, Blockstun = 10, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 双斧劈 st.H: both axes come down together
            Strike("likui.5H", MoveKind.Normal, Posture.Standing, 11, 3, 18, BoxSpec.Cm(25, 80, 90, 60),
                new HitProperties { Damage = 1050, Hitstun = 21, Blockstun = 15, Pushback = 1000, Strength = HitStrength.Heavy, MeterGain = 80 },
                HeavyCancels) with { Steps = new[] { new MoveStep(1, 8, 120) } },
            // 扫斧 cr.H: low sweeping chop, hard knockdown
            Strike("likui.2H", MoveKind.Normal, Posture.Crouching, 12, 3, 24, BoxSpec.Cm(20, 0, 105, 30),
                new HitProperties
                {
                    Damage = 950, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞斧 j.L
            Strike("likui.jL", MoveKind.Normal, Posture.Airborne, 6, 5, 8, BoxSpec.Cm(10, 20, 65, 45),
                new HitProperties { Damage = 450, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 })
                with { LandingRecovery = 2 },
            // 劈天落 j.H: both axes from above
            Strike("likui.jH", MoveKind.Normal, Posture.Airborne, 9, 4, 10, BoxSpec.Cm(10, 15, 80, 65),
                new HitProperties
                {
                    Damage = 950, Hitstun = 19, Blockstun = 15, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { LandingRecovery = 4 },
        };

        // 开山斧 6H: slow overhead that slams the opponent into the floor for a juggle.
        private static MoveData MountainSplitter() =>
            Strike("likui.6H", MoveKind.Normal, Posture.Standing, 21, 3, 16, BoxSpec.Cm(25, 60, 85, 110),
                new HitProperties
                {
                    Damage = 1000, Hitstun = 19, Blockstun = 13, Pushback = 800, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, GroundBounce = true, LaunchVx = 150, MeterGain = 80,
                }) with { IsCommandNormal = true, Steps = new[] { new MoveStep(1, 12, 180) } };

        // 斧背撩 5H~H: the axe backs swing up and pop the opponent into the air.
        private static MoveData AxeUpswing() =>
            Strike("likui.5HH", MoveKind.Normal, Posture.Standing, 8, 3, 22, BoxSpec.Cm(15, 70, 95, 80),
                new HitProperties
                {
                    Damage = 650, Hitstun = 20, Blockstun = 14, Pushback = 500, Strength = HitStrength.Heavy,
                    LaunchVx = 120, LaunchVy = 1100, MeterGain = 80,
                }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 8, 300) } };

        // 黑旋风: spinning advance with both axes. Light: 3 hits. Heavy: 4 hits, the last sends the
        // opponent flying into the wall.
        private static MoveData Whirlwind(string id, bool heavy)
        {
            int first = heavy ? 14 : 12;
            int count = heavy ? 4 : 3;
            var box = BoxSpec.Cm(10, 60, 90, 80);
            var hits = new List<HitWindow>();
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                hits.Add(new HitWindow(first + i * 5, first + i * 5 + 1, box, new HitProperties
                {
                    Damage = last ? (heavy ? 600 : 500) : 320, ChipDamage = 40, Hitstun = 22, Blockstun = 12,
                    Pushback = last ? 1000 : 120, Strength = last ? HitStrength.Heavy : HitStrength.Medium,
                    Knockdown = last && heavy, WallBounce = last && heavy,
                    LaunchVx = last && heavy ? 1800 : 0, LaunchVy = last && heavy ? 1000 : 0, MeterGain = 40,
                }, i));
            }
            int lastActive = first + (count - 1) * 5 + 1;
            return MultiHit(id, MoveKind.Special, Posture.Standing, lastActive + (heavy ? 24 : 20), hits, CancelFlags.Super)
                with { Steps = new[] { new MoveStep(1, lastActive, heavy ? 650 : 500) } };
        }

        // 劈天斧 (light): invincible rising axe — anti-air / reversal.
        private static MoveData RisingL() =>
            MultiHit("likui.623L", MoveKind.Special, Posture.Standing, 52, new[]
            {
                new HitWindow(5, 9, BoxSpec.Cm(10, 60, 65, 125), new HitProperties
                {
                    Damage = 1100, ChipDamage = 130, Blockstun = 18, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 100,
                }),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(5, 120, 1000),
                Invulnerable = new FrameRange(1, 8),
                LandingRecovery = 16,
            };

        // 劈天斧 (heavy): two rising chops, longer invincibility.
        private static MoveData RisingH() =>
            MultiHit("likui.623H", MoveKind.Special, Posture.Standing, 62, new[]
            {
                new HitWindow(5, 7, BoxSpec.Cm(10, 60, 65, 110), new HitProperties
                {
                    Damage = 750, ChipDamage = 80, Hitstun = 20, Blockstun = 16, Pushback = 300,
                    Strength = HitStrength.Heavy, LaunchVx = 150, LaunchVy = 1000, MeterGain = 60,
                }),
                new HitWindow(10, 14, BoxSpec.Cm(5, 80, 70, 120), new HitProperties
                {
                    Damage = 650, ChipDamage = 60, Blockstun = 16, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 60,
                }, 1),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(5, 180, 1300),
                Invulnerable = new FrameRange(1, 10),
                LandingRecovery = 20,
            };

        // 莽撞冲: a reckless charging tackle. The heavy one dodges strikes during the run-up and
        // sends the opponent into the wall.
        private static MoveData Tackle(string id, bool heavy)
        {
            int startup = heavy ? 18 : 16;
            return Strike(id, MoveKind.Special, Posture.Standing, startup, 4, heavy ? 22 : 20, BoxSpec.Cm(15, 40, 70, 110),
                new HitProperties
                {
                    Damage = heavy ? 1100 : 900, ChipDamage = 110, Hitstun = 22, Blockstun = 14, Pushback = 1000,
                    Strength = HitStrength.Heavy, Knockdown = true, WallBounce = heavy,
                    LaunchVx = heavy ? 1800 : 500, LaunchVy = heavy ? 1000 : 700, MeterGain = 100,
                }, CancelFlags.Super) with
            {
                Steps = new[] { new MoveStep(1, startup + 2, heavy ? 1300 : 1100) },
                Invulnerable = heavy ? new FrameRange(3, 12) : null,
            };
        }

        // 沂岭杀四虎 — super: four chops (one per tiger), then the finishing blow.
        private static MoveData Super()
        {
            var chop = new HitProperties
            {
                Damage = 350, ChipDamage = 45, Hitstun = 30, Blockstun = 20, Pushback = 100,
                Strength = HitStrength.Medium,
            };
            var box = BoxSpec.Cm(10, 50, 110, 100);
            return MultiHit("likui.super", MoveKind.Super, Posture.Standing, 70, new[]
            {
                new HitWindow(10, 11, box, chop, 0),
                new HitWindow(16, 17, box, chop, 1),
                new HitWindow(22, 23, box, chop, 2),
                new HitWindow(28, 29, box, chop, 3),
                new HitWindow(36, 38, box, new HitProperties
                {
                    Damage = 1600, ChipDamage = 160, Blockstun = 24, Pushback = 800, Strength = HitStrength.Super,
                    Knockdown = true, LaunchVx = 600, LaunchVy = 1500,
                }, 4),
            }) with
            {
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 11),
                Steps = new[] { new MoveStep(1, 10, 1400) },
            };
        }
    }
}
