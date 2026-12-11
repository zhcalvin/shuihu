using System.IO;
using UnityEditor;

namespace Shuihu.Editor
{
    /// <summary>
    /// Import rules for Mixamo clips dropped into Resources/Animations (FBX, "Without Skin"):
    /// Humanoid rig so they retarget onto any of our characters, in place (the simulation moves the
    /// fighter, so horizontal root motion is not applied), loops for idle/walk-type clips.
    /// </summary>
    public sealed class MocapImport : AssetPostprocessor
    {
        public const string AnimationsDir = "Assets/_Shuihu/Resources/Animations/";
        private static readonly string[] LoopingClips = { "idle", "walk", "crouch" };
        /// <summary>Airborne clips: the simulation owns the height, so the clip's own rise and fall is dropped.</summary>
        private static readonly string[] SimHeightClips = { "jump", "kick_flying", "kick_bicycle" };

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(AnimationsDir)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
        }

        private void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(AnimationsDir)) return;
            var importer = (ModelImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool loop = false;
            foreach (var key in LoopingClips) loop |= name.EndsWith(key);
            bool simHeight = false;
            foreach (var key in SimHeightClips) simHeight |= name.Contains(key);

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = name;
                clip.loopTime = loop;
                // Facing and height stay as captured (spins, falls, jumps read correctly);
                // horizontal travel is left as root motion, which the fighter views never apply.
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                // Falls and knockdowns keep their height in the pose; jumps leave it to the simulation.
                clip.lockRootHeightY = !simHeight;
                clip.keepOriginalPositionY = !simHeight;
                clip.heightFromFeet = simHeight;
                clip.lockRootPositionXZ = false;
            }
            importer.clipAnimations = clips;
        }
    }
}
