using System.Linq;
using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;
using Shuihu.Core.Training;

namespace Shuihu.Core.Tests
{
    /// <summary>What the select screen, move list and HUD teach: specials, the super command, a combo into it.</summary>
    [TestFixture]
    public class CommandGuideTests
    {
        private static readonly string[] Roster =
        {
            CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen,
            CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing,
        };

        [Test]
        public void Super_IsTheClassicCommand()
        {
            var super = CommandGuide.Super(CharacterRegistry.Get(CharacterIds.WuSong));
            Assert.That((super.MoveId, super.Motion, super.Combo, super.Assisted),
                Is.EqualTo(("wusong.super", Motion.DoubleQuarterCircleForward, ButtonCombo.Heavy, false)));
        }

        [Test]
        public void Specials_OneLinePerMotion_WithBothStrengths()
        {
            var lines = CommandGuide.Specials(CharacterRegistry.Get(CharacterIds.WuSong));
            Assert.That(lines.Select(l => l.Motion), Is.EquivalentTo(new[] { Motion.QuarterCircleForward, Motion.QuarterCircleBack, Motion.DragonPunch }));
            var qcf = lines.Single(l => l.Motion == Motion.QuarterCircleForward);
            Assert.That(qcf.MoveId, Is.EqualTo("wusong.236L"));
            Assert.That(qcf.Buttons, Is.EqualTo(new[] { ButtonCombo.Light, ButtonCombo.Heavy }));
        }

        [TestCase(CharacterIds.WuSong)]
        [TestCase(CharacterIds.LinChong)]
        [TestCase(CharacterIds.LuZhishen)]
        [TestCase(CharacterIds.LiKui)]
        [TestCase(CharacterIds.HuSanniang)]
        public void SuperCombo_IsAShippedTrialEndingInTheSuper(string id)
        {
            var combo = CommandGuide.SuperCombo(id);
            Assert.That(ComboTrials.For(id), Has.Member(combo), "trials are proven playable by ComboTrialTests");
            Assert.That(combo.Steps.Last(), Is.EqualTo(id + ".super"));
        }

        [Test]
        public void ThrowSuper_HasNoComboIntoIt() =>
            Assert.That(CommandGuide.SuperCombo(CharacterIds.YanQing), Is.Null);

        [Test]
        public void EveryHero_HasASuperAndSpecials()
        {
            foreach (var id in Roster)
            {
                var def = CharacterRegistry.Get(id);
                Assert.That(CommandGuide.Super(def), Is.Not.Null, id);
                Assert.That(CommandGuide.Specials(def), Is.Not.Empty, id);
            }
        }
    }
}
