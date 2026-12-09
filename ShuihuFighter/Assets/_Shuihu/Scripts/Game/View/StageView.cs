using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>
    /// Grey-box 景阳冈 (Jingyang Ridge): rice-paper ground, ink-wash mountain layers for 2.5D
    /// parallax depth, a red sun seal, and dark posts marking the stage walls (corners).
    /// </summary>
    public static class StageView
    {
        private static readonly Color Paper = new Color(0.88f, 0.84f, 0.74f);
        private static readonly Color Sky = new Color(0.93f, 0.91f, 0.85f);
        private static readonly Color InkNear = new Color(0.22f, 0.24f, 0.24f);
        private static readonly Color InkMid = new Color(0.45f, 0.48f, 0.47f);
        private static readonly Color InkFar = new Color(0.68f, 0.70f, 0.68f);
        private static readonly Color Seal = new Color(0.72f, 0.12f, 0.10f);

        public static Transform Build(Transform parent, MatchConfig config)
        {
            var root = new GameObject("Stage (景阳冈)").transform;
            root.SetParent(parent, false);
            float half = ViewUtil.Meters(config.StageHalfWidth);

            ViewUtil.Prim(PrimitiveType.Cube, root, "Ground", new Vector3(0f, -0.05f, 2f), new Vector3(half * 2f + 30f, 0.1f, 12f), Paper);
            ViewUtil.Prim(PrimitiveType.Quad, root, "Sky", new Vector3(0f, 6f, 30f), new Vector3(120f, 40f, 1f), Sky);

            MountainRange(root, 26f, 9f, InkFar, 7);
            MountainRange(root, 18f, 6f, InkMid, 6);
            MountainRange(root, 10f, 3.2f, InkNear, 5);

            var sun = ViewUtil.Prim(PrimitiveType.Sphere, root, "Sun", new Vector3(-7f, 9f, 28f), Vector3.one * 3f, Seal);
            sun.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            foreach (float side in new[] { -1f, 1f })
            {
                ViewUtil.Prim(PrimitiveType.Cube, root, "WallPost", new Vector3(side * (half + 0.15f), 1.5f, 0.6f), new Vector3(0.3f, 3f, 0.3f), InkNear);
                ViewUtil.Prim(PrimitiveType.Cube, root, "WallBanner", new Vector3(side * (half + 0.15f), 2.6f, 0.6f), new Vector3(0.5f, 0.9f, 0.05f), Seal);
            }
            return root;
        }

        /// <summary>Rotated cubes read as mountain silhouettes from the side camera.</summary>
        private static void MountainRange(Transform root, float z, float height, Color color, int count)
        {
            float span = 80f;
            for (int i = 0; i < count; i++)
            {
                float x = -span / 2f + span * (i + 0.5f) / count + ((i * 37) % 11 - 5) * 0.6f;
                float h = height * (0.7f + ((i * 53) % 7) / 10f);
                var m = ViewUtil.Prim(PrimitiveType.Cube, root, "Mountain", new Vector3(x, 0f, z), new Vector3(h, h, 1f), color);
                m.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                m.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
