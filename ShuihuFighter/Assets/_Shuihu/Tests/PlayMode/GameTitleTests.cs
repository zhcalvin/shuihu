using NUnit.Framework;
using Shuihu.Game;
using Shuihu.Game.Hud;

namespace Shuihu.PlayModeTests
{
    /// <summary>The title text names the game 街头水浒 in every language and matches the app name.</summary>
    public class GameTitleTests
    {
        [TestCase(Lang.Hans, "街头水浒")]
        [TestCase(Lang.Hant, "街頭水滸")]
        [TestCase(Lang.En, "STREET WATER MARGIN")]
        public void Title_NamesTheGame(Lang lang, string expected) =>
            Assert.That(Loc.T("game.title", lang), Is.EqualTo(expected));

        [Test]
        public void AppName_MatchesTheSimplifiedTitle() =>
            Assert.That(GameName.App, Is.EqualTo(Loc.T("game.title", Lang.Hans)));
    }
}
