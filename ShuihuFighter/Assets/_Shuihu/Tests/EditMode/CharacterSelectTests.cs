using System;
using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Modes;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// The KOF / SF-style select screen: a portrait grid with a 1P cursor and a CPU cursor. You pick
    /// your fighter, then the opponent, then confirm (difficulty is chosen on that last step).
    /// </summary>
    public class CharacterSelectTests
    {
        private static readonly string[] Six =
        {
            CharacterIds.WuSong, CharacterIds.LinChong, CharacterIds.LuZhishen,
            CharacterIds.LiKui, CharacterIds.HuSanniang, CharacterIds.YanQing,
        };

        private static CharacterSelect Start() => CharacterSelect.Start(Six, columns: 3, player: 0, opponent: 1);

        [Test]
        public void StartsOnYourPick_WithBothCursorsOnTheirDefaults()
        {
            var s = Start();
            Assert.That(s.Step, Is.EqualTo(SelectStep.Player));
            Assert.That(s.PlayerId, Is.EqualTo(CharacterIds.WuSong));
            Assert.That(s.OpponentId, Is.EqualTo(CharacterIds.LinChong));
            Assert.That(s.Rows, Is.EqualTo(2));
        }

        [Test]
        public void LeftRight_WrapWithinTheRow()
        {
            var s = Start();
            Assert.That(s.Move(-1, 0).Player, Is.EqualTo(2), "left from the first column wraps to the last");
            Assert.That(s.Move(1, 0).Move(1, 0).Move(1, 0).Player, Is.EqualTo(0));
            var second = s.Point(3);
            Assert.That(second.Move(-1, 0).Player, Is.EqualTo(5), "stays on the second row");
        }

        [Test]
        public void UpDown_SwitchRowsAndWrap()
        {
            var s = Start().Point(1);
            Assert.That(s.Move(0, 1).Player, Is.EqualTo(4));
            Assert.That(s.Move(0, 1).Move(0, 1).Player, Is.EqualTo(1));
            Assert.That(s.Move(0, -1).Player, Is.EqualTo(4));
        }

        [Test]
        public void PartialLastRow_LandsOnItsLastPortrait()
        {
            var seven = new[] { "a", "b", "c", "d", "e", "f", "g" };
            var s = CharacterSelect.Start(seven, 3, 2, 0);
            Assert.That(s.Rows, Is.EqualTo(3));
            Assert.That(s.Move(0, 1).Move(0, 1).Player, Is.EqualTo(6), "column 3 is empty on the last row");
            Assert.That(s.Point(6).Move(1, 0).Player, Is.EqualTo(6), "a one-portrait row wraps onto itself");
        }

        [Test]
        public void ConfirmGoesYouThenOpponentThenStart()
        {
            var (s, outcome) = Start().Move(0, 1).Move(-1, 0).Confirm(); // down, then left wraps to 燕青
            Assert.That(outcome, Is.EqualTo(SelectOutcome.None));
            Assert.That(s.Step, Is.EqualTo(SelectStep.Opponent));
            Assert.That(s.PlayerId, Is.EqualTo(CharacterIds.YanQing));

            s = s.Move(1, 0); // the opponent cursor moves now; yours stays
            Assert.That(s.PlayerId, Is.EqualTo(CharacterIds.YanQing));
            Assert.That(s.OpponentId, Is.EqualTo(CharacterIds.LuZhishen));

            (s, outcome) = s.Confirm();
            Assert.That(s.Step, Is.EqualTo(SelectStep.Ready));
            Assert.That(outcome, Is.EqualTo(SelectOutcome.None));
            Assert.That(s.Move(1, 0), Is.EqualTo(s), "cursors are locked once both are picked");

            (s, outcome) = s.Confirm();
            Assert.That(outcome, Is.EqualTo(SelectOutcome.Start));
        }

        [Test]
        public void BackUndoesOneStepAtATime_ThenLeaves()
        {
            var s = Start().Confirm().Next.Confirm().Next;
            Assert.That(s.Step, Is.EqualTo(SelectStep.Ready));
            var (back, outcome) = s.Back();
            Assert.That(back.Step, Is.EqualTo(SelectStep.Opponent));
            (back, outcome) = back.Back();
            Assert.That(back.Step, Is.EqualTo(SelectStep.Player));
            Assert.That(outcome, Is.EqualTo(SelectOutcome.None));
            (_, outcome) = back.Back();
            Assert.That(outcome, Is.EqualTo(SelectOutcome.Cancel));
        }

        [Test]
        public void MirrorMatchIsAllowed()
        {
            var s = Start().Confirm().Next.Point(0);
            Assert.That(s.OpponentId, Is.EqualTo(s.PlayerId));
        }

        [Test]
        public void TapOnAPortrait_PicksItForTheSideBeingChosen()
        {
            var (s, _) = Start().Pick(5);
            Assert.That(s.PlayerId, Is.EqualTo(CharacterIds.YanQing));
            Assert.That(s.Step, Is.EqualTo(SelectStep.Opponent));
            (s, _) = s.Pick(2);
            Assert.That(s.OpponentId, Is.EqualTo(CharacterIds.LuZhishen));
            Assert.That(s.Step, Is.EqualTo(SelectStep.Ready));
            var (again, outcome) = s.Pick(4);
            Assert.That(again.OpponentId, Is.EqualTo(CharacterIds.HuSanniang), "on the last step a tap swaps the opponent");
            Assert.That(outcome, Is.EqualTo(SelectOutcome.None));
        }

        [Test]
        public void RejectsBadInput()
        {
            Assert.Throws<ArgumentException>(() => CharacterSelect.Start(Array.Empty<string>(), 3, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CharacterSelect.Start(Six, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CharacterSelect.Start(Six, 3, 6, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Start().Point(-1));
        }
    }
}
