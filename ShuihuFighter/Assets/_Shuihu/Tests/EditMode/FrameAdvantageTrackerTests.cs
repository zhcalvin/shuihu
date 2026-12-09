using NUnit.Framework;
using Shuihu.Core.Input;
using Shuihu.Core.Sim;

namespace Shuihu.Core.Tests
{
    [TestFixture]
    public class FrameAdvantageTrackerTests
    {
        private static FrameAdvantageTracker Track(Buttons p1First, Buttons p2Hold, int frames)
        {
            var tracker = new FrameAdvantageTracker();
            var s = TestDriver.Create();
            for (int i = 0; i < frames; i++)
            {
                s = TestDriver.Step(s, i == 0 ? p1First : Buttons.None, p2Hold);
                tracker = tracker.Observe(s);
            }
            return tracker;
        }

        [Test]
        public void ReportsSameAdvantageAsFrameData()
        {
            var onHit = Track(Buttons.Light, Buttons.None, 60);
            Assert.That(onHit.HasResult, Is.True);
            Assert.That(onHit.LastAdvantage, Is.EqualTo(4));
            Assert.That(onHit.LastWasBlock, Is.False);

            var onBlock = Track(Buttons.Light, Buttons.Right, 60);
            Assert.That(onBlock.LastAdvantage, Is.EqualTo(2));
            Assert.That(onBlock.LastWasBlock, Is.True);
        }

        [Test]
        public void NoResultWithoutContact()
        {
            var tracker = Track(Buttons.None, Buttons.None, 30);
            Assert.That(tracker.HasResult, Is.False);
            Assert.That(tracker.Tracking, Is.False);
        }
    }
}
