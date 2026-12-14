using NUnit.Framework;
using Shuihu.Game.Hud;

namespace Shuihu.PlayMode.Tests
{
    /// <summary>
    /// The training move list and the recommended combos sit side by side; both must stay on screen from
    /// iPad 4:3 (1440 reference units wide) to wide iPhones (about 2350).
    /// </summary>
    public class MoveListLayoutTests
    {
        [TestCase(1440f)] // iPad 4:3
        [TestCase(1535f)] // iPhone Duo inner display
        [TestCase(1571f)] // iPhone Duo outer display
        [TestCase(1920f)] // 16:9
        [TestCase(2347f)] // iPhone with Dynamic Island
        public void BothPanels_StayOnScreen_AndApart(float width)
        {
            var l = MoveListLayout.For(width);
            Assert.That(l.CombosX - MoveListLayout.Pad, Is.GreaterThanOrEqualTo(0f), "combos panel starts off the left edge");
            Assert.That(l.ListX + l.ListW + MoveListLayout.Pad, Is.LessThanOrEqualTo(width), "move list ends off the right edge");
            Assert.That(l.CombosX + l.CombosW + MoveListLayout.Pad, Is.LessThan(l.ListX - MoveListLayout.Pad), "panels overlap");
            Assert.That(l.NameW, Is.LessThan(l.ListW - 200f), "no room left for the inputs");
        }

        [Test]
        public void At16By9_KeepsTheOriginalLayout()
        {
            var l = MoveListLayout.For(1920f);
            Assert.That((l.ListX, l.ListW, l.CombosX, l.CombosW, l.NameW), Is.EqualTo((1060f, 820f, 360f, 640f, 400f)));
        }
    }
}
