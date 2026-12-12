using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// 水泊梁山 stage: a wooden lakeside dock in front of a painted panorama of the marsh and the
    /// fortress (替天行道 banner), with a war drum and a weapon rack as 3D set dressing.
    /// Assets live in Resources/Stage and Resources/Props; returns null if they are missing.
    /// </summary>
    public static class LiangshanStage
    {
        private const float BackdropCenterY = -0.6f;
        private const float DockFrontZ = -4f;
        private const float DockBackZ = 3.6f;
        private const float WaterZ = 10f;
        private const float WaterBottomY = -1.2f;
        private const float WaterTopY = 0.55f;
        // The patch of the painting that is open water under the sun (no rocks, reeds or banner).
        private const float WaterUvLeft = 0.16f;
        private const float WaterUvRight = 0.52f;
        private const float WaterUvBottom = 0.13f;
        private const float WaterUvTop = 0.28f;
        private const float PlankTileMeters = 3f;

        public static Transform TryBuild(Transform parent, MatchConfig config)
        {
            var backdrop = Resources.Load<Texture2D>("Stage/backdrop");
            var planks = Resources.Load<Texture2D>("Stage/ground");
            if (backdrop == null || planks == null) return null;

            var root = StageKit.Root(parent, "Stage (水泊梁山)");
            float half = ViewUtil.Meters(config.StageHalfWidth);

            StageKit.Backdrop(root, backdrop, BackdropCenterY);
            StageKit.Ground(root, "Dock", planks, half * 2f + 40f, DockFrontZ, DockBackZ, PlankTileMeters, new Color(0.85f, 0.78f, 0.72f), 0.35f);
            BuildWater(root, backdrop);
            StageKit.Prop(root, "Props/wardrum", new Vector3(-half + 0.6f, 0f, 2.6f), 1.5f, 25f);
            StageKit.Prop(root, "Props/weaponrack", new Vector3(half - 0.9f, 0f, 2.8f), 2.3f, 75f); // model front faces +X
            StageKit.Prop(root, "Props/weaponrack", new Vector3(-half - 3.5f, 0f, 3.5f), 2.3f, 100f);
            StageKit.Prop(root, "Props/wardrum", new Vector3(half + 3.2f, 0f, 3.2f), 1.5f, -30f);
            return root;
        }

        /// <summary>
        /// Near lake: a strip of the painting's own water (sun glitter, reflections) stretched
        /// sideways on a vertical card just behind the dock, filling the gap up to the far shore.
        /// </summary>
        private static void BuildWater(Transform root, Texture2D painting)
        {
            var card = ViewUtil.Unlit(PrimitiveType.Quad, root, "Lake", Color.white);
            card.transform.localPosition = new Vector3(0f, (WaterBottomY + WaterTopY) * 0.5f, WaterZ);
            card.transform.localScale = new Vector3(StageKit.BackdropWidth, WaterTopY - WaterBottomY, 1f);
            var mat = card.GetComponent<Renderer>().sharedMaterial;
            mat.mainTexture = painting;
            mat.mainTextureOffset = new Vector2(WaterUvLeft, WaterUvBottom);
            mat.mainTextureScale = new Vector2(WaterUvRight - WaterUvLeft, WaterUvTop - WaterUvBottom);
        }

        /// <summary>Warm, low sunset key light from the painted sun (left), purple ambient from the sky.</summary>
        public static void ApplyLighting(Light sun) => StageKit.Light(sun,
            new Vector3(28f, 62f, 0f), new Color(1f, 0.80f, 0.62f), 1.35f,
            new Color(0.62f, 0.52f, 0.62f), new Color(0.55f, 0.45f, 0.42f), new Color(0.25f, 0.20f, 0.18f));
    }
}
