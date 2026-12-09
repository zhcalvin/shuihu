using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Creates (or reuses) the project's URP asset with mobile-first defaults and makes it the active
    /// pipeline. Idempotent: running it again only re-applies the settings.
    /// </summary>
    public static class RenderPipelineSetup
    {
        private const string Folder = "Assets/_Shuihu/Settings";
        private const string RendererPath = Folder + "/Shuihu_URP_Renderer.asset";
        private const string PipelinePath = Folder + "/Shuihu_URP.asset";

        // Mobile-first: one shadowed main light, modest shadow range, 4x MSAA, no HDR buffer.
        private const float ShadowDistance = 30f;
        private const int Msaa = 4;

        [MenuItem("Shuihu/4. 配置 URP 渲染管线 (Configure URP)")]
        public static void Configure()
        {
            Directory.CreateDirectory(Folder);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            pipeline.shadowDistance = ShadowDistance;
            pipeline.msaaSampleCount = Msaa;
            pipeline.supportsHDR = false;
            pipeline.renderScale = 1f;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null; // every level falls back to the default above
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[Shuihu] URP configured: " + PipelinePath);
        }
    }
}
