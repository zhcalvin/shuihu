using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shuihu.Core.AI;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// 超必杀 use KOF-style long commands + 重 (↓↘→↓↘→, ↓↙←↓↙←, ←↙↓↘→, →↘↓↙←); the one-button
    /// 绝+重 stays for touch players. The CPU must still be able to throw each super.
    /// </summary>
    [TestFixture]
    public class SuperCommandTests
    {
        private static readonly (string Id, Motion Motion)[] Supers =
        {
            (CharacterIds.WuSong, Motion.DoubleQuarterCircleForward),
            (CharacterIds.LinChong, Motion.DoubleQuarterCircleBack),
            (CharacterIds.LuZhishen, Motion.HalfCircleForward),
            (CharacterIds.LiKui, Motion.DoubleQuarterCircleForward),
            (CharacterIds.HuSanniang, Motion.DoubleQuarterCircleBack),
            (CharacterIds.YanQing, Motion.HalfCircleBack),
        };

        private static IEnumerable<TestCaseData> Heroes() => Supers.Select(s => new TestCaseData(s.Id, s.Motion).SetName("Super_" + s.Id));

        private static InputHistory History(IEnumerable<Buttons> chronological)
        {
            var h = InputHistory.Empty;
            foreach (var b in chronological) h = h.Push(b, false);
            return h;
        }

        /// <summary>The motion's directions one frame each, the last one with <paramref name="button"/>.</summary>
        private static Buttons[] Perform(Motion motion, Buttons button, int facing = 1, int holdFrames = 1)
        {
            var frames = new List<Buttons> { Buttons.None };
            foreach (int d in MotionInputs.Directions(motion))
            {
                for (int i = 0; i < holdFrames; i++) frames.Add(Numpad.ToButtons(d, facing));
            }
            frames[frames.Count - 1] |= button;
            return frames.ToArray();
        }

        [TestCase(Motion.DoubleQuarterCircleForward, new[] { 2, 3, 6, 2, 3, 6 })]
        [TestCase(Motion.DoubleQuarterCircleBack, new[] { 2, 1, 4, 2, 1, 4 })]
        [TestCase(Motion.HalfCircleForward, new[] { 4, 1, 2, 3, 6 })]
        [TestCase(Motion.HalfCircleBack, new[] { 6, 3, 2, 1, 4 })]
        [TestCase(Motion.QuarterCircleForward, new[] { 2, 3, 6 })]
        [TestCase(Motion.QuarterCircleBack, new[] { 2, 1, 4 })]
        [TestCase(Motion.DragonPunch, new[] { 6, 2, 3 })]
        [TestCase(Motion.Down, new[] { 2 })]
        [TestCase(Motion.None, new int[0])]
        public void Directions_AreTheTextbookSequence(Motion motion, int[] numpad) =>
            Assert.That(MotionInputs.Directions(motion), Is.EqualTo(numpad));

        [TestCase(Motion.DoubleQuarterCircleForward)]
        [TestCase(Motion.DoubleQuarterCircleBack)]
        [TestCase(Motion.HalfCircleForward)]
        [TestCase(Motion.HalfCircleBack)]
        public void LongMotions_AreRecognised_FacingEitherWay(Motion motion)
        {
            Assert.That(MotionDetector.Detect(History(Perform(motion, Buttons.Heavy)), 1, motion, 0), Is.True);
            Assert.That(MotionDetector.Detect(History(Perform(motion, Buttons.Heavy, facing: -1)), -1, motion, 0), Is.True);
        }

        [Test]
        public void DoubleQuarterCircle_NeedsBothHalves_DiagonalsOptional()
        {
            Assert.That(MotionDetector.Detect(History(Perform(Motion.QuarterCircleForward, Buttons.Heavy)), 1, Motion.DoubleQuarterCircleForward, 0), Is.False);
            var sloppy = new[] { Buttons.Down, Buttons.Right, Buttons.Down, Buttons.Right | Buttons.Heavy };
            Assert.That(MotionDetector.Detect(History(sloppy), 1, Motion.DoubleQuarterCircleForward, 0), Is.True);
        }

        [Test]
        public void HalfCircle_IsMoreThanAQuarterCircle() =>
            Assert.That(MotionDetector.Detect(History(Perform(Motion.QuarterCircleForward, Buttons.Heavy)), 1, Motion.HalfCircleForward, 0), Is.False);

        [Test]
        public void LongMotions_MustBeDoneInHalfASecond()
        {
            Assert.That(MotionDetector.Detect(History(Perform(Motion.DoubleQuarterCircleForward, Buttons.Heavy, holdFrames: 4)), 1, Motion.DoubleQuarterCircleForward, 0), Is.True);
            Assert.That(MotionDetector.Detect(History(Perform(Motion.DoubleQuarterCircleForward, Buttons.Heavy, holdFrames: 7)), 1, Motion.DoubleQuarterCircleForward, 0), Is.False);
        }

        [TestCaseSource(nameof(Heroes))]
        public void EachHero_HasAKofStyleSuperOnHeavy_AndKeepsTheOneButtonVersion(string id, Motion motion)
        {
            var def = CharacterRegistry.Get(id);
            var supers = def.Commands.Where(c => def.Move(c.MoveId).Kind == MoveKind.Super).ToList();
            var classic = supers.Single(c => !c.Assisted);
            Assert.That((classic.Motion, classic.Combo), Is.EqualTo((motion, ButtonCombo.Heavy)));
            Assert.That(supers.Any(c => c.Assisted && c.Combo == ButtonCombo.SpecialHeavy), Is.True);
        }

        [TestCaseSource(nameof(Heroes))]
        public void SuperCommand_BeatsTheSpecialInsideIt_ButNotWithoutMeter(string id, Motion motion)
        {
            var def = CharacterRegistry.Get(id);
            var h = History(Perform(motion, Buttons.Heavy));
            var withMeter = CommandMatcher.Find(def.Commands, h, 1, h.Count, -1, c => c.Context == CommandContext.Ground);
            var noMeter = CommandMatcher.Find(def.Commands, h, 1, h.Count, -1,
                c => c.Context == CommandContext.Ground && def.Move(c.MoveId).Kind != MoveKind.Super);
            Assert.That(def.Move(withMeter.Command.MoveId).Kind, Is.EqualTo(MoveKind.Super));
            Assert.That(noMeter, Is.Not.Null);
            Assert.That(def.Move(noMeter.Command.MoveId).Kind, Is.Not.EqualTo(MoveKind.Super));
        }

        [TestCaseSource(nameof(Heroes))]
        public void CpuSuperPlan_PerformsTheSuperCommand(string id, Motion motion)
        {
            var def = CharacterRegistry.Get(id);
            var h = History(InputPlan.Parse(CpuPlaybook.For(id).Super, 1));
            var match = CommandMatcher.Find(def.Commands, h, 1, h.Count, -1, c => c.Context == CommandContext.Ground && !c.Assisted);
            Assert.That(match?.Command.MoveId, Is.EqualTo(id + ".super"));
        }
    }
}
