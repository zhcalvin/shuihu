using UnityEngine;

namespace Shuihu.Game.Input
{
    /// <summary>
    /// Whether the game shows its touch-screen UI: on-screen controls instead of keyboard hints. On by default
    /// on phones and tablets; the Editor can switch it on to record App Store media that looks like the iOS game.
    /// </summary>
    public static class TouchUi
    {
        public static bool Default => Application.isMobilePlatform;

        public static bool Enabled { get; set; } = Default;

        /// <summary>Keyboard hints ("J / 回车 确定", "F5 关闭") only make sense without the touch UI.</summary>
        public static bool KeyboardHints => !Enabled;
    }
}
