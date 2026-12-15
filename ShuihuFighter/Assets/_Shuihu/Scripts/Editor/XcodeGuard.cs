using System;
using System.Diagnostics;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Unity 6000.6.12f1's iOS export asks a running Xcode 27 whether the project is open and crashes the
    /// Editor (-[SBApplication workspaceDocuments]: unrecognized selector). Export only while Xcode is closed.
    /// </summary>
    public static class XcodeGuard
    {
        public const string Message =
            "Quit Xcode before exporting the iOS project: Unity 6000.6.12f1 crashes when it queries a running Xcode 27.";

        public static bool XcodeRunning() => Process.GetProcessesByName("Xcode").Length > 0;

        public static void EnsureClosed(bool xcodeRunning)
        {
            if (xcodeRunning) throw new InvalidOperationException(Message);
        }
    }
}
