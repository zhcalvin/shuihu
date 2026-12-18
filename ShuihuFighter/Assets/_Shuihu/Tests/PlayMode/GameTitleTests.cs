using NUnit.Framework;
using Shuihu.Game;
using Shuihu.Game.Hud;
using UnityEngine;

namespace Shuihu.PlayModeTests
{
    /// <summary>The title text names the game 街头水浒 (街头水浒斗 in WeChat) in every language and matches the app name.</summary>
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

        // In WeChat the game is called 街头水浒斗.
        [TestCase(Lang.Hans, "街头水浒斗")]
        [TestCase(Lang.Hant, "街頭水滸鬥")]
        [TestCase(Lang.En, "STREET WATER MARGIN")]
        public void WeChatTitle_NamesTheGame(Lang lang, string expected) =>
            Assert.That(Loc.T("game.title.wechat", lang), Is.EqualTo(expected));

        [Test]
        public void WeChatName_MatchesTheSimplifiedWeChatTitle() =>
            Assert.That(GameName.WeChat, Is.EqualTo(Loc.T("game.title.wechat", Lang.Hans)));

        [Test]
        public void StandardEdition_IsTheDefault()
        {
            Assert.That(GameName.Edition, Is.EqualTo(Edition.Standard));
            Assert.That(GameName.TitleKey, Is.EqualTo("game.title"));
            Assert.That(Resources.Load<Texture2D>(GameName.LogoResource), Is.Not.Null);
        }

        [Test]
        public void WeChatEdition_UsesItsOwnTitleAndLogo()
        {
            var before = GameName.Edition;
            try
            {
                GameName.Edition = Edition.WeChat;
                Assert.That(Loc.T(GameName.TitleKey, Lang.Hans), Is.EqualTo("街头水浒斗"));
                Assert.That(GameName.LogoResource, Is.Not.EqualTo("Branding/logo"));
                Assert.That(Resources.Load<Texture2D>(GameName.LogoResource), Is.Not.Null);
            }
            finally
            {
                GameName.Edition = before;
            }
        }
    }
}
