using System.Collections.Generic;
using System.IO;
using Shuihu.Core.Data;
using Shuihu.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shuihu.EditorTools
{
    /// <summary>One-click setup so the prototype runs without hand-authoring scenes or settings.</summary>
    public static class ShuihuEditorMenu
    {
        private const string ScenePath = "Assets/_Shuihu/Scenes/Prototype.unity";

        [MenuItem("Shuihu/1. 创建原型场景 (Create Prototype Scene)")]
        public static void CreatePrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Shuihu Fight").AddComponent<FightController>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[Shuihu] Failed to save " + ScenePath);
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Shuihu] Prototype scene created at " + ScenePath + ". Press Play.");
        }

        [MenuItem("Shuihu/2. 配置 iOS 设置 (Configure iOS Player Settings)")]
        public static void ConfigureIos()
        {
            PlayerSettings.companyName = string.IsNullOrEmpty(PlayerSettings.companyName) ? "Shuihu" : PlayerSettings.companyName;
            PlayerSettings.productName = GameName.App;
            var ios = NamedBuildTarget.iOS;
            if (PlayerSettings.GetApplicationIdentifier(ios).StartsWith("com.DefaultCompany"))
            {
                PlayerSettings.SetApplicationIdentifier(ios, "com.example.shuihu");
                Debug.LogWarning("[Shuihu] Bundle id set to com.example.shuihu — change it to your own before shipping.");
            }
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.hideHomeButton = true;
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
            Debug.Log("[Shuihu] iOS player settings applied (landscape, iOS 15+, IL2CPP).");
        }

        [MenuItem("Shuihu/3. 校验角色数据 (Validate Frame Data)")]
        public static void ValidateFrameData()
        {
            int problems = 0;
            foreach (var def in CharacterRegistry.All)
            {
                foreach (var error in MoveValidator.Validate(def))
                {
                    Debug.LogError($"[Shuihu] {def.Id}: {error}");
                    problems++;
                }
            }
            if (problems == 0) Debug.Log($"[Shuihu] Frame data OK ({CharacterRegistry.All.Count} characters).");
        }
    }
}
