using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// 景阳冈 stage: a rocky clearing on the ridge top under a rising full moon, in front of a painted
    /// panorama (山神庙 among the pines, a sea of cloud in the valleys). The big 青石 where 武松 lay down
    /// and the magistrate's tiger-warning notice board stand at the edges. A low band of mist hides
    /// where the ground ends and the painting begins. Returns null if the assets are missing.
    /// </summary>
    public static class JingyangStage
    {
        private const float BackdropCenterY = -1.6f;
        private const float GroundFrontZ = -4f;
        private const float GroundBackZ = 7f;
        private const float GroundTileMeters = 5f;
        private static readonly Color GroundTint = new Color(0.6f, 0.58f, 0.62f);
        /// <summary>Warm tint and a matte finish turn the generated (too blue, glossy) rock into weathered 青石.</summary>
        private static readonly Color StoneTint = new Color(0.8f, 0.72f, 0.6f);
        private const float MistZ = 7.5f;
        private const float MistBottomY = -0.6f;
        private const float MistTopY = 1.6f;
        private static readonly Color MistColor = new Color(0.62f, 0.68f, 0.8f);

        public static Transform TryBuild(Transform parent, MatchConfig config)
        {
            var backdrop = Resources.Load<Texture2D>("Stage/jingyang_backdrop");
            var earth = Resources.Load<Texture2D>("Stage/jingyang_ground");
            if (backdrop == null || earth == null) return null;

            var root = StageKit.Root(parent, "Stage (景阳冈)");
            float half = ViewUtil.Meters(config.StageHalfWidth);

            StageKit.Backdrop(root, backdrop, BackdropCenterY);
            StageKit.Ground(root, "Ridge", earth, half * 2f + 40f, GroundFrontZ, GroundBackZ, GroundTileMeters, GroundTint, 0.05f);
            Mist(root);
            Stone(root, new Vector3(-half + 0.4f, 0f, 2.9f), 1.0f, 20f);
            StageKit.Prop(root, "Props/noticeboard", new Vector3(half - 1.1f, 0f, 3.0f), 2.3f, -15f);
            Stone(root, new Vector3(half + 3.4f, 0f, 3.6f), 1.3f, -60f);
            Stone(root, new Vector3(-half - 3.8f, 0f, 4.2f), 1.6f, 140f);
            return root;
        }

        private static void Stone(Transform root, Vector3 position, float height, float yaw) =>
            StageKit.Tint(StageKit.Prop(root, "Props/boulder", position, height, yaw), StoneTint, 0.08f);

        /// <summary>A card of mist rising from behind the ridge: opaque at the bottom, fading out upward.</summary>
        private static void Mist(Transform root)
        {
            var card = ViewUtil.Unlit(PrimitiveType.Quad, root, "Mist", Color.white);
            card.transform.localPosition = new Vector3(0f, (MistBottomY + MistTopY) * 0.5f, MistZ);
            card.transform.localScale = new Vector3(StageKit.BackdropWidth, MistTopY - MistBottomY, 1f);
            card.GetComponent<Renderer>().sharedMaterial.mainTexture = MistTexture();
        }

        private static Texture2D MistTexture()
        {
            const int height = 64;
            var tex = new Texture2D(1, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Mist" };
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                float alpha = Mathf.SmoothStep(0.85f, 0f, Mathf.InverseLerp(0.25f, 1f, t));
                tex.SetPixel(0, y, new Color(MistColor.r, MistColor.g, MistColor.b, alpha));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>Cold moonlight from the painted moon (right), deep blue twilight ambient.</summary>
        public static void ApplyLighting(Light sun) => StageKit.Light(sun,
            new Vector3(30f, -50f, 0f), new Color(0.78f, 0.85f, 1f), 1.3f,
            new Color(0.45f, 0.5f, 0.66f), new Color(0.4f, 0.4f, 0.48f), new Color(0.2f, 0.18f, 0.18f));
    }
}
