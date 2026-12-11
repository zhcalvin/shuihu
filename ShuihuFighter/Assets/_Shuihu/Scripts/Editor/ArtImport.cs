using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shuihu.Editor
{
    /// <summary>
    /// Imports Tripo models (FBX with embedded textures) placed under Resources/Characters and
    /// Resources/Props: extracts the textures, builds one URP Lit material per model, and remaps
    /// the FBX's material onto it. Re-run after replacing a model: Shuihu → 导入美术资源.
    /// </summary>
    public static class ArtImport
    {
        private const string ResourcesRoot = "Assets/_Shuihu/Resources";
        private const string ArtRoot = "Assets/_Shuihu/Art";
        private static readonly string[] ModelFolders = { "Characters", "Props" };

        [MenuItem("Shuihu/导入美术资源 (Import Art)")]
        public static void ImportAll()
        {
            int count = 0;
            foreach (var folder in ModelFolders)
            {
                string dir = $"{ResourcesRoot}/{folder}";
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "*.fbx"))
                {
                    ImportModel(file.Replace('\\', '/'), folder == "Characters");
                    count++;
                }
            }
            ConfigureStageTextures();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Shuihu] Imported {count} models");
        }

        private static void ImportModel(string fbxPath, bool isCharacter)
        {
            string name = Path.GetFileNameWithoutExtension(fbxPath);
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[Shuihu] Not a model: {fbxPath}");
                return;
            }

            string texDir = $"{ArtRoot}/Textures/{name}";
            Directory.CreateDirectory(texDir);
            importer.ExtractTextures(texDir);
            AssetDatabase.Refresh();

            var material = BuildMaterial(name, texDir);
            importer.importAnimation = false;
            // Characters are Humanoid so Mixamo clips (Resources/Animations) retarget onto them.
            importer.animationType = isCharacter ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
            if (isCharacter) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var source in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (source is Material m) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(m), material);
            }
            importer.SaveAndReimport();
        }

        private static Material BuildMaterial(string name, string texDir)
        {
            string matDir = $"{ArtRoot}/Materials";
            Directory.CreateDirectory(matDir);
            string path = $"{matDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetTexture("_BaseMap", FindTexture(texDir, "color", "basecolor"));
            var normal = FindTexture(texDir, "normal");
            if (normal != null)
            {
                MarkAsNormalMap(AssetDatabase.GetAssetPath(normal));
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D FindTexture(string dir, params string[] keys)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                foreach (var key in keys)
                {
                    if (file.StartsWith(key) || file.EndsWith("_" + key)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }
            }
            return null;
        }

        /// <summary>The painted backdrop is wide (3072 px); keep its resolution and avoid seams on the tiled floor.</summary>
        private static void ConfigureStageTextures()
        {
            string dir = $"{ResourcesRoot}/Stage";
            if (!Directory.Exists(dir)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (ti == null) continue;
                bool backdrop = ti.assetPath.Contains("backdrop");
                ti.maxTextureSize = backdrop ? 4096 : 1024;
                ti.npotScale = backdrop ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToNearest;
                ti.mipmapEnabled = !backdrop;
                ti.wrapMode = backdrop ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.SaveAndReimport();
            }
        }

        private static void MarkAsNormalMap(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.textureType == TextureImporterType.NormalMap) return;
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
    }
}
