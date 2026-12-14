using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace Shuihu.Core.Tests
{
    /// <summary>The installed app is called 街头水浒 and matches its App Store Connect record.</summary>
    public class AppNameTests
    {
        [Test]
        public void ProductName_IsStreetShuihu() =>
            Assert.That(PlayerSettings.productName, Is.EqualTo("街头水浒"));

        /// <summary>The bundle id registered in App Store Connect (build 1 was uploaded under it).</summary>
        [Test]
        public void BundleId_MatchesAppStoreConnect() =>
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS), Is.EqualTo("ltd.momoyu.shuihu"));

        /// <summary>Build 1 is on App Store Connect; every upload needs a higher number.</summary>
        [Test]
        public void BuildNumber_IsAboveTheUploadedBuild() =>
            Assert.That(int.Parse(PlayerSettings.iOS.buildNumber), Is.GreaterThan(1));
    }
}
