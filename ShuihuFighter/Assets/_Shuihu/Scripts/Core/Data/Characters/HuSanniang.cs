using System.Collections.Generic;
using Shuihu.Core.Input;
using static Shuihu.Core.Data.MoveFactory;

namespace Shuihu.Core.Data.Characters
{
    /// <summary>
    /// 扈三娘 (一丈青) — the swift woman general with the 日月双刀 (twin sabers) and the 红锦套索
    /// (red silk lasso) she used to pull generals from their saddles (第四十八回, 第五十五回). The fastest
    /// and frailest fighter: quick two-blade pressure up close, a lasso that grabs from across the
    /// screen, and an invincible rising flip.
    /// </summary>
    public static class HuSanniang
    {
        public static CharacterDef Create()
        {
            var moves = new List<MoveData>(Normals())
            {
                SwallowDive(), TurningCut(),
                Chain("husanniang.236L", false), Chain("husanniang.236H", true),
                FlipL(), FlipH(),
                Lasso("husanniang.214L", 12, 34, 130, 1200),
                Lasso("husanniang.214H", 16, 40, 190, 1400),
                Super(),
            };
            return new CharacterDef
            {
                Id = CharacterIds.HuSanniang,
                MaxHealth = 9600,
                WalkForwardSpeed = 470,
                WalkBackSpeed = 380,
                JumpSquatFrames = 4,
                JumpVelocityY = 1300,
                JumpVelocityX = 520,
                Gravity = 70,
                StandHurtbox = BoxSpec.CenteredCm(56, 0, 172),
                CrouchHurtbox = BoxSpec.CenteredCm(64, 0, 108),
                AirHurtbox = BoxSpec.CenteredCm(52, 20, 128),
                GroundPushbox = BoxSpec.CenteredCm(58, 0, 100),
                AirPushbox = BoxSpec.CenteredCm(50, 40, 105),
                Moves = Index(moves.ToArray()),
                Commands = new[]
                {
                    new CommandSpec("husanniang.super", Motion.QuarterCircleForward, ButtonCombo.LightHeavy),
                    new CommandSpec("husanniang.super", Motion.None, ButtonCombo.SpecialHeavy, Assisted: true),
                    new CommandSpec("husanniang.623H", Motion.DragonPunch, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.623L", Motion.DragonPunch, ButtonCombo.Light),
                    new CommandSpec("husanniang.214H", Motion.QuarterCircleBack, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.214L", Motion.QuarterCircleBack, ButtonCombo.Light),
                    new CommandSpec("husanniang.236H", Motion.QuarterCircleForward, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.236L", Motion.QuarterCircleForward, ButtonCombo.Light),
                    new CommandSpec("husanniang.623L", Motion.Forward, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("husanniang.214L", Motion.Back, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("husanniang.236L", Motion.None, ButtonCombo.Special, Assisted: true),
                    new CommandSpec("husanniang.5HH", Motion.None, ButtonCombo.Heavy, After: "husanniang.5H"),
                    new CommandSpec("husanniang.jH", Motion.None, ButtonCombo.Heavy, CommandContext.Air),
                    new CommandSpec("husanniang.jL", Motion.None, ButtonCombo.Light, CommandContext.Air),
                    new CommandSpec("husanniang.2H", Motion.Down, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.2L", Motion.Down, ButtonCombo.Light),
                    new CommandSpec("husanniang.6H", Motion.Forward, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.5H", Motion.None, ButtonCombo.Heavy),
                    new CommandSpec("husanniang.5L", Motion.None, ButtonCombo.Light),
                },
            };
        }

        private const CancelFlags LightCancels = CancelFlags.Chain | CancelFlags.Special | CancelFlags.Super;
        private const CancelFlags HeavyCancels = CancelFlags.Special | CancelFlags.Super;

        private static MoveData[] Normals() => new[]
        {
            // 快刀 st.L: the quickest blade in the game
            Strike("husanniang.5L", MoveKind.Normal, Posture.Standing, 4, 2, 8, BoxSpec.Cm(20, 100, 80, 30),
                new HitProperties { Damage = 280, Hitstun = 13, Blockstun = 10, Pushback = 600, MeterGain = 40 },
                LightCancels),
            // 削足刀 cr.L: low cut at the ankles
            Strike("husanniang.2L", MoveKind.Normal, Posture.Crouching, 5, 2, 9, BoxSpec.Cm(15, 0, 80, 30),
                new HitProperties { Damage = 250, Hitstun = 13, Blockstun = 10, Pushback = 600, Level = HitLevel.Low, MeterGain = 40 },
                LightCancels),
            // 日月交剪 st.H: both sabers cut across, two hits
            MultiHit("husanniang.5H", MoveKind.Normal, Posture.Standing, 31, new[]
            {
                new HitWindow(9, 10, BoxSpec.Cm(20, 80, 85, 60), new HitProperties
                {
                    Damage = 450, Hitstun = 20, Blockstun = 13, Pushback = 300, Strength = HitStrength.Medium, MeterGain = 40,
                }),
                new HitWindow(13, 14, BoxSpec.Cm(20, 70, 90, 70), new HitProperties
                {
                    Damage = 500, Hitstun = 20, Blockstun = 15, Pushback = 900, Strength = HitStrength.Heavy, MeterGain = 40,
                }, 1),
            }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 8, 150) } },
            // 扫堂刀 cr.H: sweeping low cut, hard knockdown
            Strike("husanniang.2H", MoveKind.Normal, Posture.Crouching, 10, 3, 22, BoxSpec.Cm(20, 0, 100, 30),
                new HitProperties
                {
                    Damage = 850, Blockstun = 14, Pushback = 900, Level = HitLevel.Low, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 200, LaunchVy = 500, MeterGain = 80,
                }),
            // 飞燕刀 j.L
            Strike("husanniang.jL", MoveKind.Normal, Posture.Airborne, 5, 5, 8, BoxSpec.Cm(10, 20, 65, 45),
                new HitProperties { Damage = 400, Hitstun = 14, Blockstun = 12, Pushback = 500, Level = HitLevel.Overhead, MeterGain = 40 }),
            // 双刀落 j.H: both sabers from above
            Strike("husanniang.jH", MoveKind.Normal, Posture.Airborne, 8, 4, 10, BoxSpec.Cm(10, 10, 80, 65),
                new HitProperties
                {
                    Damage = 850, Hitstun = 19, Blockstun = 15, Pushback = 700, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { LandingRecovery = 3 },
        };

        // 燕子穿林 6H: a hopping overhead slash that covers ground.
        private static MoveData SwallowDive() =>
            Strike("husanniang.6H", MoveKind.Normal, Posture.Standing, 18, 3, 16, BoxSpec.Cm(20, 60, 85, 100),
                new HitProperties
                {
                    Damage = 850, Hitstun = 19, Blockstun = 13, Pushback = 800, Level = HitLevel.Overhead,
                    Strength = HitStrength.Heavy, MeterGain = 80,
                }) with { IsCommandNormal = true, Steps = new[] { new MoveStep(1, 14, 420) } };

        // 回身斩 5H~H: a full turn and a cut that knocks down.
        private static MoveData TurningCut() =>
            Strike("husanniang.5HH", MoveKind.Normal, Posture.Standing, 8, 3, 20, BoxSpec.Cm(15, 60, 95, 70),
                new HitProperties
                {
                    Damage = 700, Blockstun = 14, Pushback = 900, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 900, MeterGain = 80,
                }, HeavyCancels) with { Steps = new[] { new MoveStep(1, 8, 250) } };

        // 日月连环: a rushing chain of alternating saber cuts. Light: 3 hits. Heavy: 5, the last knocks down.
        private static MoveData Chain(string id, bool heavy)
        {
            int first = heavy ? 12 : 10;
            int count = heavy ? 5 : 3;
            const int gap = 4;
            var box = BoxSpec.Cm(10, 60, 85, 80);
            var hits = new List<HitWindow>();
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                hits.Add(new HitWindow(first + i * gap, first + i * gap + 1, box, new HitProperties
                {
                    Damage = last ? (heavy ? 450 : 400) : 220, ChipDamage = 30, Hitstun = 20, Blockstun = 11,
                    Pushback = last ? 900 : 100, Strength = last ? HitStrength.Heavy : HitStrength.Medium,
                    Knockdown = last && heavy, LaunchVx = last && heavy ? 500 : 0, LaunchVy = last && heavy ? 900 : 0,
                    MeterGain = 35,
                }, i));
            }
            int lastActive = first + (count - 1) * gap + 1;
            return MultiHit(id, MoveKind.Special, Posture.Standing, lastActive + (heavy ? 22 : 18), hits, CancelFlags.Super)
                with { Steps = new[] { new MoveStep(1, lastActive, heavy ? 700 : 550) } };
        }

        // 鹞子翻身 (light): an invincible rising back-flip cut — anti-air / reversal.
        private static MoveData FlipL() =>
            MultiHit("husanniang.623L", MoveKind.Special, Posture.Standing, 48, new[]
            {
                new HitWindow(4, 8, BoxSpec.Cm(10, 60, 65, 120), new HitProperties
                {
                    Damage = 1000, ChipDamage = 120, Blockstun = 18, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 100,
                }),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(4, 100, 1100),
                Invulnerable = new FrameRange(1, 7),
                LandingRecovery = 14,
            };

        // 鹞子翻身 (heavy): two cuts on the way up, longer invincibility.
        private static MoveData FlipH() =>
            MultiHit("husanniang.623H", MoveKind.Special, Posture.Standing, 58, new[]
            {
                new HitWindow(4, 6, BoxSpec.Cm(10, 60, 65, 110), new HitProperties
                {
                    Damage = 650, ChipDamage = 70, Hitstun = 20, Blockstun = 16, Pushback = 300,
                    Strength = HitStrength.Heavy, LaunchVx = 150, LaunchVy = 1000, MeterGain = 60,
                }),
                new HitWindow(9, 13, BoxSpec.Cm(5, 80, 70, 120), new HitProperties
                {
                    Damage = 600, ChipDamage = 60, Blockstun = 16, Pushback = 600, Strength = HitStrength.Heavy,
                    Knockdown = true, LaunchVx = 300, LaunchVy = 1300, MeterGain = 60,
                }, 1),
            }, CancelFlags.Super) with
            {
                Launch = new MoveLaunch(4, 160, 1300),
                Invulnerable = new FrameRange(1, 9),
                LandingRecovery = 18,
            };

        // 红锦套索: the red silk lasso — a long-range throw (beats blocking, misses jumpers) that yanks
        // the victim off their feet toward her. The rope is not part of her body, so it has no hurtbox,
        // but a whiff leaves her winding it back in for a long time.
        private static MoveData Lasso(string id, int startup, int recovery, int ropeCm, int damage) =>
            MultiHit(id, MoveKind.Special, Posture.Standing, startup + 2 + recovery, new[]
            {
                new HitWindow(startup, startup + 2, BoxSpec.Cm(40, 20, ropeCm, 70), new HitProperties
                {
                    Damage = damage, Strength = HitStrength.Heavy, Knockdown = true,
                    LaunchVx = -150, LaunchVy = 1400, MeterGain = 150,
                }),
            }) with { IsThrow = true };

        // 一丈青·日月双刀舞 — super: six alternating saber cuts and a leaping finisher.
        private static MoveData Super()
        {
            var cut = new HitProperties
            {
                Damage = 240, ChipDamage = 30, Hitstun = 30, Blockstun = 20, Pushback = 80,
                Strength = HitStrength.Medium,
            };
            var box = BoxSpec.Cm(10, 50, 100, 100);
            var hits = new List<HitWindow>();
            for (int i = 0; i < 6; i++) hits.Add(new HitWindow(8 + i * 4, 9 + i * 4, box, cut, i));
            hits.Add(new HitWindow(36, 38, BoxSpec.Cm(10, 60, 100, 130), new HitProperties
            {
                Damage = 1500, ChipDamage = 150, Blockstun = 24, Pushback = 800, Strength = HitStrength.Super,
                Knockdown = true, LaunchVx = 600, LaunchVy = 1500,
            }, 6));
            return MultiHit("husanniang.super", MoveKind.Super, Posture.Standing, 66, hits) with
            {
                MeterCost = CombatTuning.MeterPerBar,
                SuperFreezeFrames = 45,
                Invulnerable = new FrameRange(1, 9),
                Steps = new[] { new MoveStep(1, 8, 1600) },
            };
        }
    }
}
