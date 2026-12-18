using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    /// <summary>Helpers to script matches frame by frame. P1 = left side, facing right.</summary>
    internal static class TestDriver
    {
        public static readonly MatchConfig FightConfig = MatchConfig.Default with { IntroFrames = 0 };

        /// <summary>Frame-by-frame inputs of a move's listed command, P1 facing right.</summary>
        public static Buttons[] CommandInputs(CharacterDef def, string moveId)
        {
            foreach (var c in MoveList.For(def))
            {
                if (c.MoveId != moveId) continue;
                var button = ButtonsOf(c.Combo);
                var dirs = MotionInputs.Directions(c.Motion);
                if (dirs.Length == 0) return new[] { button };
                var frames = new Buttons[dirs.Length];
                for (int i = 0; i < dirs.Length; i++) frames[i] = Numpad.ToButtons(dirs[i], 1);
                frames[frames.Length - 1] |= button;
                return frames;
            }
            throw new ArgumentException("No command for " + moveId);
        }

        /// <summary>Inputs of the character's super (↓+绝+重), after a neutral frame.</summary>
        public static Buttons[] SuperInputs(string characterId)
        {
            var frames = new List<Buttons> { Buttons.None };
            frames.AddRange(CommandInputs(CharacterRegistry.Get(characterId), characterId + ".super"));
            return frames.ToArray();
        }

        /// <summary>The special button for a light (轻 → 绝) or heavy (重 → 绝+重) version.</summary>
        public static Buttons Special(Buttons strength) =>
            (strength & Buttons.Heavy) != 0 ? Buttons.Special | Buttons.Heavy : Buttons.Special;

        private static Buttons ButtonsOf(ButtonCombo combo)
        {
            switch (combo)
            {
                case ButtonCombo.Light: return Buttons.Light;
                case ButtonCombo.Heavy: return Buttons.Heavy;
                case ButtonCombo.Special: return Buttons.Special;
                case ButtonCombo.LightHeavy: return Buttons.Light | Buttons.Heavy;
                case ButtonCombo.SpecialHeavy: return Buttons.Special | Buttons.Heavy;
                case ButtonCombo.Super: return Buttons.Super;
                default: throw new ArgumentOutOfRangeException(nameof(combo));
            }
        }

        public static int MaxHealth(string characterId) => CharacterRegistry.Get(characterId).MaxHealth;

        public static MatchState Create(
            string p1 = CharacterIds.WuSong,
            string p2 = CharacterIds.LuZhishen,
            MatchConfig config = null,
            int p1XCm = -40,
            int p2XCm = 40)
        {
            var s = MatchFactory.Create(p1, p2, config ?? FightConfig);
            return s with
            {
                P1 = s.P1 with { X = Units.Cm(p1XCm) },
                P2 = s.P2 with { X = Units.Cm(p2XCm) },
            };
        }

        public static MatchState Step(MatchState s, Buttons p1 = Buttons.None, Buttons p2 = Buttons.None) =>
            FightSimulator.Step(s, p1, p2);

        /// <summary>Feeds one P1 input per frame while P2 holds <paramref name="p2Hold"/>.</summary>
        public static MatchState Feed(MatchState s, Buttons p2Hold, params Buttons[] p1Frames)
        {
            var current = s;
            foreach (var b in p1Frames) current = Step(current, b, p2Hold);
            return current;
        }

        public static MatchState Run(MatchState s, int frames, Buttons p1Hold = Buttons.None, Buttons p2Hold = Buttons.None)
        {
            var current = s;
            for (int i = 0; i < frames; i++) current = Step(current, p1Hold, p2Hold);
            return current;
        }

        public static MatchState RunUntil(
            MatchState s,
            Func<MatchState, bool> condition,
            int maxFrames = 600,
            Buttons p1Hold = Buttons.None,
            Buttons p2Hold = Buttons.None)
        {
            var current = s;
            for (int i = 0; i < maxFrames; i++)
            {
                current = Step(current, p1Hold, p2Hold);
                if (condition(current)) return current;
            }
            throw new InvalidOperationException($"Condition not reached within {maxFrames} frames");
        }

        public static MatchState RunUntilEvent(MatchState s, FightEventType type, int maxFrames = 600,
            Buttons p1Hold = Buttons.None, Buttons p2Hold = Buttons.None) =>
            RunUntil(s, st => HasEvent(st, type), maxFrames, p1Hold, p2Hold);

        public static bool HasEvent(MatchState s, FightEventType type) => FindEvent(s, type) != null;

        public static FightEvent FindEvent(MatchState s, FightEventType type)
        {
            foreach (var e in s.Events)
            {
                if (e.Type == type) return e;
            }
            return null;
        }

        /// <summary>
        /// Frame advantage of <paramref name="attacker"/> after the contact that just happened:
        /// positive means the attacker can act first. Counts frames until each side is neutral.
        /// </summary>
        public static int FrameAdvantage(MatchState s, int attacker, Buttons p2Hold = Buttons.None)
        {
            int defender = 1 - attacker;
            int attackerFree = -1;
            int defenderFree = -1;
            var current = s;
            for (int frame = 1; frame <= 300 && (attackerFree < 0 || defenderFree < 0); frame++)
            {
                current = Step(current, Buttons.None, p2Hold);
                if (attackerFree < 0 && FighterRules.IsGroundNeutral(current.Fighter(attacker))) attackerFree = frame;
                if (defenderFree < 0 && FighterRules.IsGroundNeutral(current.Fighter(defender))) defenderFree = frame;
            }
            if (attackerFree < 0 || defenderFree < 0) throw new InvalidOperationException("Fighters never recovered");
            return defenderFree - attackerFree;
        }

        public static List<FightEvent> CollectEvents(MatchState s, int frames, out MatchState end,
            Buttons p1Hold = Buttons.None, Buttons p2Hold = Buttons.None)
        {
            var all = new List<FightEvent>();
            var current = s;
            for (int i = 0; i < frames; i++)
            {
                current = Step(current, p1Hold, p2Hold);
                all.AddRange(current.Events);
            }
            end = current;
            return all;
        }
    }

    /// <summary>Readable input constants for P1 facing right.</summary>
    internal static class In
    {
        public const Buttons N = Buttons.None;
        public const Buttons Fwd = Buttons.Right;
        public const Buttons Back = Buttons.Left;
        public const Buttons Down = Buttons.Down;
        public const Buttons DownFwd = Buttons.Down | Buttons.Right;
        public const Buttons DownBack = Buttons.Down | Buttons.Left;
        public const Buttons Up = Buttons.Up;
        public const Buttons L = Buttons.Light;
        public const Buttons H = Buttons.Heavy;
        public const Buttons S = Buttons.Special;
        public const Buttons SH = Buttons.Special | Buttons.Heavy;
        public const Buttons P = Buttons.Super;
    }
}
