using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// App Store settings for the exported Xcode project. The build number starts at 1 (App Store Connect
    /// rejects 0; raise it for every upload). The game makes no network calls and uses no encryption of its
    /// own, so Info.plist declares that and App Store Connect stops asking about export compliance.
    /// Unity's UnityRuntime.framework is a static library; Xcode embeds it as a stub dylib that has no dSYM,
    /// so a build phase makes one, or App Store Connect reports the archive lacks a dSYM for it.
    /// </summary>
    public static class IosStoreSettings
    {
        public const string FirstBuildNumber = "1";
        public const string EncryptionKey = "ITSAppUsesNonExemptEncryption";
        public const string RuntimeDsymPhase = "Generate UnityRuntime dSYM";
        private const string RuntimeBinary = "${TARGET_BUILD_DIR}/${FRAMEWORKS_FOLDER_PATH}/UnityRuntime.framework/UnityRuntime";

        /// <summary>Runs after Embed Frameworks: the stub's dSYM goes where Xcode collects dSYMs for the archive.</summary>
        public static readonly string RuntimeDsymScript = string.Join("\n",
            "# Xcode embeds Unity's static UnityRuntime.framework as a stub dylib; App Store Connect wants its dSYM.",
            "[ \"${DEBUG_INFORMATION_FORMAT}\" = \"dwarf-with-dsym\" ] || exit 0",
            "BIN=\"" + RuntimeBinary + "\"",
            "[ -f \"$BIN\" ] || exit 0",
            "if ! xcrun dsymutil \"$BIN\" -o \"${DWARF_DSYM_FOLDER_PATH}/UnityRuntime.framework.dSYM\" 2>/dev/null; then",
            "  echo \"error: dsymutil could not make the UnityRuntime.framework dSYM\"",
            "  exit 1",
            "fi",
            "");

        /// <summary>The build number to export with: the project's, or 1 if it was never set.</summary>
        public static string BuildNumber(string current) =>
            string.IsNullOrWhiteSpace(current) || current.Trim() == "0" ? FirstBuildNumber : current.Trim();

        public static void Apply(PlistDocument plist) => plist.root.SetBoolean(EncryptionKey, false);

        /// <summary>Adds the dSYM phase to the app target, last; false if it is already there.</summary>
        public static bool AddRuntimeDsym(PBXProject project)
        {
            string target = project.GetUnityMainTargetGuid();
            bool present = project.GetAllBuildPhasesForTarget(target)
                .Any(phase => project.GetBuildPhaseName(phase) == RuntimeDsymPhase);
            if (present) return false;
            project.AddShellScriptBuildPhase(target, RuntimeDsymPhase, "/bin/sh", RuntimeDsymScript,
                new List<string> { RuntimeBinary });
            return true;
        }

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistFile = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistFile);
            Apply(plist);
            plist.WriteToFile(plistFile);

            string projectFile = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectFile);
            if (AddRuntimeDsym(project)) project.WriteToFile(projectFile);
        }
    }
}
