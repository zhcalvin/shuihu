using System;
using NUnit.Framework;
using Shuihu.EditorTools;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// Unity 6000.6.12f1 asks a running Xcode 27 whether the exported project is open and crashes the
    /// Editor (-[SBApplication workspaceDocuments]). The iOS export stops first, with a clear message.
    /// </summary>
    public class XcodeGuardTests
    {
        [Test]
        public void Export_StopsWhileXcodeIsRunning()
        {
            var e = Assert.Throws<InvalidOperationException>(() => XcodeGuard.EnsureClosed(xcodeRunning: true));
            StringAssert.Contains("Quit Xcode", e.Message);
        }

        [Test]
        public void Export_GoesAheadWhenXcodeIsClosed() =>
            Assert.DoesNotThrow(() => XcodeGuard.EnsureClosed(xcodeRunning: false));
    }
}
