using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// App Store settings for the exported Xcode project. The build number starts at 1 (App Store Connect
    /// rejects 0; raise it for every upload). The game makes no network calls and uses no encryption of its
    /// own, so Info.plist declares that and App Store Connect stops asking about export compliance.
    /// </summary>
    public static class IosStoreSettings
    {
        public const string FirstBuildNumber = "1";
        public const string EncryptionKey = "ITSAppUsesNonExemptEncryption";

        /// <summary>The build number to export with: the project's, or 1 if it was never set.</summary>
        public static string BuildNumber(string current) =>
            string.IsNullOrWhiteSpace(current) || current.Trim() == "0" ? FirstBuildNumber : current.Trim();

        public static void Apply(PlistDocument plist) => plist.root.SetBoolean(EncryptionKey, false);

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            Apply(plist);
            plist.WriteToFile(file);
        }
    }
}
