using NUnit.Framework;
using Shuihu.EditorTools;
using UnityEditor.iOS.Xcode;

namespace Shuihu.Core.Tests
{
    /// <summary>
    /// The exported Xcode project is ready for App Store Connect: a build number of at least 1 (0 is
    /// rejected), and Info.plist declaring no non-exempt encryption so uploads skip the compliance question.
    /// </summary>
    public class IosStoreSettingsTests
    {
        [TestCase("0", "1")]
        [TestCase("", "1")]
        [TestCase(null, "1")]
        [TestCase(" 7 ", "7")]
        [TestCase("12", "12")]
        public void BuildNumber_StartsAtOne_AndKeepsAHigherOne(string current, string expected) =>
            Assert.That(IosStoreSettings.BuildNumber(current), Is.EqualTo(expected));

        [Test]
        public void InfoPlist_DeclaresNoNonExemptEncryption()
        {
            var plist = new PlistDocument();
            plist.Create();
            IosStoreSettings.Apply(plist);
            Assert.That(plist.root[IosStoreSettings.EncryptionKey].AsBoolean(), Is.False);
        }
    }
}
