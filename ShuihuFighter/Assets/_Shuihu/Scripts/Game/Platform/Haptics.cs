#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Shuihu.Game.Platform
{
    public enum HapticStrength { Light = 0, Medium = 1, Heavy = 2 }

    /// <summary>
    /// iOS Taptic Engine impacts via a tiny native plugin (Assets/Plugins/iOS/ShuihuHaptics.mm).
    /// No-op on other platforms and in the editor. Players can turn it off in settings.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled { get; set; } = true;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ShuihuHaptics_Impact(int style);

        public static void Impact(HapticStrength strength)
        {
            if (Enabled) ShuihuHaptics_Impact((int)strength);
        }
#else
        public static void Impact(HapticStrength strength)
        {
        }
#endif
    }
}
