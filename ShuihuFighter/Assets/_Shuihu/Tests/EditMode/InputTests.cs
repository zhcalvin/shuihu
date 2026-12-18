using NUnit.Framework;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class InputTests
    {
        private static InputHistory History(params Buttons[] chronological)
        {
            var h = InputHistory.Empty;
            foreach (var b in chronological) h = h.Push(b, false);
            return h;
        }

        private static string Match(InputHistory h, bool allowSuper = true, int facing = 1, int lastConsumed = -1)
        {
            var wu = CharacterRegistry.Get(CharacterIds.WuSong);
            var match = CommandMatcher.Find(wu.Commands, h, facing, h.Count, lastConsumed,
                c => c.Context == CommandContext.Ground && (allowSuper || wu.Move(c.MoveId).Kind != MoveKind.Super));
            return match?.Command.MoveId;
        }

        [Test]
        public void Numpad_IsRelativeToFacing()
        {
            Assert.That(Numpad.FromButtons(Buttons.Right, 1), Is.EqualTo(6));
            Assert.That(Numpad.FromButtons(Buttons.Right, -1), Is.EqualTo(4));
            Assert.That(Numpad.FromButtons(Buttons.Down | Buttons.Left, 1), Is.EqualTo(1));
            Assert.That(Numpad.FromButtons(Buttons.Up | Buttons.Left, -1), Is.EqualTo(9));
            Assert.That(Numpad.FromButtons(Buttons.None, 1), Is.EqualTo(5));
        }

        [Test]
        public void Numpad_OpposingDirectionsCancelOut()
        {
            Assert.That(Numpad.FromButtons(Buttons.Left | Buttons.Right, 1), Is.EqualTo(5));
            Assert.That(Numpad.FromButtons(Buttons.Up | Buttons.Down | Buttons.Right, 1), Is.EqualTo(6));
        }

        [Test]
        public void Numpad_ToButtonsRoundTrips([Values(1, -1)] int facing)
        {
            for (int n = 1; n <= 9; n++)
            {
                Assert.That(Numpad.FromButtons(Numpad.ToButtons(n, facing), facing), Is.EqualTo(n));
            }
        }

        [Test]
        public void InputHistory_PushDoesNotMutateOriginal()
        {
            var a = History(Buttons.Light);
            var b = a.Push(Buttons.Heavy, false);
            Assert.That(a.At(0), Is.EqualTo(Buttons.Light));
            Assert.That(b.At(0), Is.EqualTo(Buttons.Heavy));
            Assert.That(b.At(1), Is.EqualTo(Buttons.Light));
        }

        [Test]
        public void Commands_MatchExpectedMoves()
        {
            Assert.That(Match(History(In.L)), Is.EqualTo("wusong.5L"));
            Assert.That(Match(History(In.Down | In.L)), Is.EqualTo("wusong.2L"));
            Assert.That(Match(History(In.S)), Is.EqualTo("wusong.236L"));
            Assert.That(Match(History(In.Fwd | In.S)), Is.EqualTo("wusong.623L"));
        }

        [Test]
        public void PressBuffer_ExpiresAfterFourFrames()
        {
            Assert.That(Match(History(In.L, In.N, In.N, In.N)), Is.EqualTo("wusong.5L"));
            Assert.That(Match(History(In.L, In.N, In.N, In.N, In.N)), Is.Null);
        }

        [Test]
        public void PressBuffer_IsExtendedByFrozenHitstopFrames()
        {
            var h = InputHistory.Empty.Push(In.L, false);
            for (int i = 0; i < 10; i++) h = h.Push(In.N, true);
            h = h.Push(In.N, false);
            Assert.That(Match(h), Is.EqualTo("wusong.5L"));
        }

        [Test]
        public void ConsumedPress_IsNotReused()
        {
            var h = History(In.L);
            Assert.That(Match(h, lastConsumed: 1), Is.Null);
        }
    }
}
