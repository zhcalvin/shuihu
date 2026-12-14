using NUnit.Framework;
using Shuihu.Game.Input;
using UnityEngine;

namespace Shuihu.PlayMode.Tests
{
    /// <summary>
    /// Phones and tablets show the on-screen controls and no keyboard hints ("J / 回车 确定" means nothing on an
    /// iPhone). The Editor can switch the touch UI on to record App Store media that looks like the iOS game.
    /// </summary>
    public class TouchUiTests
    {
        private bool _saved;

        [SetUp]
        public void Save() => _saved = TouchUi.Enabled;

        [TearDown]
        public void Restore() => TouchUi.Enabled = _saved;

        [Test]
        public void IsOnExactlyOnMobilePlatforms_ByDefault() =>
            Assert.That(TouchUi.Default, Is.EqualTo(Application.isMobilePlatform));

        [Test]
        public void KeyboardHints_AreHiddenWithTheTouchUi()
        {
            TouchUi.Enabled = true;
            Assert.That(TouchUi.KeyboardHints, Is.False);
            TouchUi.Enabled = false;
            Assert.That(TouchUi.KeyboardHints, Is.True);
        }

        [Test]
        public void NewTouchControls_FollowTheTouchUi()
        {
            TouchUi.Enabled = true;
            Assert.That(new TouchControls().Visible, Is.True);
            TouchUi.Enabled = false;
            Assert.That(new TouchControls().Visible, Is.False);
        }
    }
}
