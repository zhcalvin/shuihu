using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// 简易出招: no command needs more than one direction, so a virtual stick never has to roll.
    /// 绝 / →+绝 / ←+绝 pick a special, adding 重 gives its heavy version, ↓+绝+重 is the super and
    /// 怒 throws the super in one press.
    /// </summary>
    [TestFixture]
    public class SimpleCommandTests
    {
        // Each hero's specials by direction (numpad move ids). 鲁智深 has two specials, so ← falls back to 绝.
        private static readonly (string Id, string Neutral, string Forward, string Back)[] Specials =
        {
            (CharacterIds.WuSong, "236", "623", "214"),
            (CharacterIds.LinChong, "236", "623", "214"),
            (CharacterIds.LuZhishen, "236", "214", "236"),
            (CharacterIds.LiKui, "236", "623", "214"),
            (CharacterIds.HuSanniang, "236", "623", "214"),
            (CharacterIds.YanQing, "236", "623", "214"),
        };

        private static IEnumerable<TestCaseData> Heroes() =>
            Specials.Select(s => new TestCaseData(s.Id, s.Neutral, s.Forward, s.Back).SetName("Simple_" + s.Id));

        private static IEnumerable<TestCaseData> Ids() => Specials.Select(s => new TestCaseData(s.Id).SetName("Hero_" + s.Id));

        private static string Match(string id, Buttons press, bool meter = true, int facing = 1)
        {
            var def = CharacterRegistry.Get(id);
            var h = InputHistory.Empty.Push(Buttons.None, false).Push(press, false);
            var match = CommandMatcher.Find(def.Commands, h, facing, h.Count, -1,
                c => c.Context == CommandContext.Ground && !c.IsFollowUp && (meter || def.Move(c.MoveId).Kind != MoveKind.Super));
            return match?.Command.MoveId;
        }

        [TestCaseSource(nameof(Ids))]
        public void EveryCommand_UsesAtMostOneDirection(string id)
        {
            foreach (var c in CharacterRegistry.Get(id).Commands)
            {
                Assert.That(MotionInputs.Directions(c.Motion).Length, Is.LessThanOrEqualTo(1), c.MoveId);
            }
        }

        [TestCaseSource(nameof(Heroes))]
        public void SpecialButton_PicksTheSpecialByDirection(string id, string neutral, string forward, string back)
        {
            Assert.That(Match(id, In.S), Is.EqualTo($"{id}.{neutral}L"));
            Assert.That(Match(id, In.Fwd | In.S), Is.EqualTo($"{id}.{forward}L"));
            Assert.That(Match(id, In.Back | In.S), Is.EqualTo($"{id}.{back}L"));
            Assert.That(Match(id, In.Down | In.S), Is.EqualTo($"{id}.{neutral}L"), "↓+绝 is plain 绝");
        }

        [TestCaseSource(nameof(Heroes))]
        public void AddingHeavy_GivesTheHeavyVersion(string id, string neutral, string forward, string back)
        {
            Assert.That(Match(id, In.SH), Is.EqualTo($"{id}.{neutral}H"));
            Assert.That(Match(id, In.Fwd | In.SH), Is.EqualTo($"{id}.{forward}H"));
            Assert.That(Match(id, In.Back | In.SH), Is.EqualTo($"{id}.{back}H"));
        }

        [TestCaseSource(nameof(Heroes))]
        public void Super_IsDownSpecialHeavy_OrTheSuperKey(string id, string neutral, string forward, string back)
        {
            Assert.That(Match(id, In.Down | In.SH), Is.EqualTo(id + ".super"));
            Assert.That(Match(id, In.P), Is.EqualTo(id + ".super"));
            Assert.That(Match(id, In.Down | In.SH, meter: false), Is.EqualTo($"{id}.{neutral}H"), "no rage: the heavy special");
            Assert.That(Match(id, In.P, meter: false), Is.Null);
        }

        [Test]
        public void DiagonalDown_IsForwardOrBack_NotTheSuper()
        {
            Assert.That(Match(CharacterIds.WuSong, In.DownFwd | In.SH), Is.EqualTo("wusong.623H"));
            Assert.That(Match(CharacterIds.WuSong, In.DownBack | In.SH), Is.EqualTo("wusong.214H"));
        }

        [Test]
        public void Directions_AreRelativeToFacing() =>
            Assert.That(Match(CharacterIds.WuSong, Buttons.Left | In.S, facing: -1), Is.EqualTo("wusong.623L"));

        [Test]
        public void HeavyAndDirection_StayNormals()
        {
            Assert.That(Match(CharacterIds.WuSong, In.H), Is.EqualTo("wusong.5H"));
            Assert.That(Match(CharacterIds.WuSong, In.Fwd | In.H), Is.EqualTo("wusong.6H"));
            Assert.That(Match(CharacterIds.WuSong, In.Down | In.H), Is.EqualTo("wusong.2H"));
        }

        [TestCaseSource(nameof(Ids))]
        public void MoveList_ShowsDownSpecialHeavy_ForTheSuper(string id)
        {
            var def = CharacterRegistry.Get(id);
            var super = MoveList.For(def).Single(c => c.MoveId == id + ".super");
            Assert.That((super.Motion, super.Combo), Is.EqualTo((Motion.Down, ButtonCombo.SpecialHeavy)));
            Assert.That(MoveList.For(def).Any(c => c.Shortcut), Is.False, "the 怒 key is a shortcut, not a list entry");
        }

        [TestCaseSource(nameof(Ids))]
        public void CpuSuperPlan_PerformsTheSuper(string id)
        {
            var def = CharacterRegistry.Get(id);
            var h = InputHistory.Empty;
            foreach (var b in InputPlan.Parse(CpuPlaybook.For(id).Super, 1)) h = h.Push(b, false);
            var match = CommandMatcher.Find(def.Commands, h, 1, h.Count, -1, c => c.Context == CommandContext.Ground);
            Assert.That(match?.Command.MoveId, Is.EqualTo(id + ".super"));
        }
    }
}
