using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Local builds into &lt;repo&gt;/Artifacts/build (git-ignored). Usable from the menu, from
    /// `unity run ... -executeMethod Shuihu.EditorTools.BuildScripts.BuildMac`, or from a running
    /// Editor. In batch mode a failed build exits with code 1.
    /// </summary>
    public static class BuildScripts
    {
        private const string ScenePath = "Assets/_Shuihu/Scenes/Prototype.unity";

        private static string OutputRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Artifacts", "build"));

        [MenuItem("Shuihu/Build/macOS (开发版)")]
        public static void BuildMac() =>
            Run(BuildTarget.StandaloneOSX, Path.Combine(OutputRoot, "mac", "ShuihuFighter.app"));

        /// <summary>
        /// Exports the Xcode project (IL2CPP) as a release build: no Development Console overlay, no
        /// profiler hooks, App Store settings from <see cref="IosStoreSettings"/>. Signing and upload happen in Xcode.
        /// </summary>
        [MenuItem("Shuihu/Build/iOS Xcode 工程")]
        public static void BuildIosXcode()
        {
            XcodeGuard.EnsureClosed(XcodeGuard.XcodeRunning());
            PlayerSettings.iOS.buildNumber = IosStoreSettings.BuildNumber(PlayerSettings.iOS.buildNumber);
            Run(BuildTarget.iOS, Path.Combine(OutputRoot, "ios-xcode"), development: false);
        }

        /// <summary>
        /// Web build for momoyu.ltd: gzip-precompressed player, crunch-compressed capped textures
        /// (<see cref="WebTextures"/>), no splash, the Momoyu page template, browser data caching.
        /// </summary>
        [MenuItem("Shuihu/Build/Web (WebGL, momoyu)")]
        public static void BuildWeb()
        {
            // Precompressed at build time; momoyu's Nginx serves the .gz files with Content-Encoding and a
            // real Content-Length, so the loading bar shows progress.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.SplashScreen.show = false;
            WebTextures.Apply();
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:Momoyu";
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.runInBackground = false;
            Run(BuildTarget.WebGL, Path.Combine(OutputRoot, "webgl"), development: false);
        }

        public static BuildSummary Run(BuildTarget target, string outputPath, bool development = true)
        {
            if (!File.Exists(ScenePath))
            {
                throw new InvalidOperationException($"Missing {ScenePath}. Run Shuihu → 1. 创建原型场景 first.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var summary = BuildPipeline.BuildPlayer(options).summary;
            string line = $"[Shuihu] Build {target}: {summary.result}, {summary.totalErrors} errors, " +
                          $"{summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:F0}s → {outputPath}";
            if (summary.result == BuildResult.Succeeded) Debug.Log(line);
            else Debug.LogError(line);

            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            return summary;
        }
    }
}
