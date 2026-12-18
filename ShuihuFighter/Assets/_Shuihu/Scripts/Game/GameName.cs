namespace Shuihu.Game
{
    /// <summary>Which storefront the game is built for; only the name and logo differ.</summary>
    public enum Edition { Standard, WeChat }

    /// <summary>
    /// The game's name: 街头水浒 on the App Store and the web (PlayerSettings.productName and the title
    /// text in Loc match it), 街头水浒斗 as a WeChat mini game.
    /// </summary>
    public static class GameName
    {
        public const string App = "街头水浒";
        public const string WeChat = "街头水浒斗";

        /// <summary>
        /// The running edition. WeChat builds define SHUIHU_WECHAT; editor tools may switch it to
        /// take WeChat screenshots.
        /// </summary>
        public static Edition Edition { get; set; } = DefaultEdition;

#if SHUIHU_WECHAT
        public const Edition DefaultEdition = Edition.WeChat;
#else
        public const Edition DefaultEdition = Edition.Standard;
#endif

        /// <summary>Loc key of the title text for the running edition.</summary>
        public static string TitleKey => Edition == Edition.WeChat ? "game.title.wechat" : "game.title";

        /// <summary>Resources path of the title logo for the running edition.</summary>
        public static string LogoResource => Edition == Edition.WeChat ? "Branding/logo_wechat" : "Branding/logo";
    }
}
