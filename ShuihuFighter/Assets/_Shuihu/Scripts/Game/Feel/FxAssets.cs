using UnityEngine;
using UnityEngine.Rendering;

namespace Shuihu.Game.Feel
{
    /// <summary>
    /// Procedural textures and materials for impact effects (no image files to ship). Textures are
    /// white with the shape in alpha, so one texture serves every color.
    /// </summary>
    public static class FxAssets
    {
        private const int Size = 128;
        private static Shader _shader;
        private static Texture2D _glow;
        private static Texture2D _ring;
        private static Texture2D _spike;
        private static Texture2D _ink;

        /// <summary>Soft radial glow: bright center, smooth falloff.</summary>
        public static Texture2D Glow => _glow != null ? _glow : _glow = Build("FxGlow", (x, y) =>
        {
            float d = Mathf.Clamp01(Radius(x, y));
            return Mathf.Pow(1f - d, 2.2f);
        });

        /// <summary>Thin soft ring (shockwave).</summary>
        public static Texture2D Ring => _ring != null ? _ring : _ring = Build("FxRing", (x, y) =>
        {
            float d = Radius(x, y);
            float band = 1f - Mathf.Abs(d - 0.82f) / 0.14f;
            return Mathf.Clamp01(band) * Mathf.Clamp01(band) ;
        });

        /// <summary>Tapered streak pointing +X: thick and bright at the root, needle-thin at the tip.</summary>
        public static Texture2D Spike => _spike != null ? _spike : _spike = Build("FxSpike", (x, y) =>
        {
            float u = (x + 1f) * 0.5f;                 // 0 at root, 1 at tip
            float halfWidth = Mathf.Lerp(0.9f, 0.02f, Mathf.Pow(u, 0.7f));
            float across = Mathf.Abs(y) / Mathf.Max(halfWidth, 0.001f);
            float fadeEnds = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 3f);
            return Mathf.Clamp01(1f - across * across) * fadeEnds;
        });

        /// <summary>Irregular ink blot (水墨) with a soft edge.</summary>
        public static Texture2D Ink => _ink != null ? _ink : _ink = Build("FxInk", (x, y) =>
        {
            float angle = Mathf.Atan2(y, x);
            float wobble = 0.72f + 0.12f * Mathf.Sin(angle * 5f) + 0.07f * Mathf.Sin(angle * 11f + 1.3f);
            float d = Radius(x, y) / wobble;
            return Mathf.Clamp01((1f - d) * 4f);
        });

        public static Material Additive(Texture2D texture) => Make(texture, BlendMode.SrcAlpha, BlendMode.One);

        public static Material AlphaBlend(Texture2D texture) => Make(texture, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);

        private static Material Make(Texture2D texture, BlendMode src, BlendMode dst)
        {
            if (_shader == null)
            {
                _shader = Resources.Load<Shader>("Shaders/ShuihuFx");
                if (_shader == null)
                {
                    Debug.LogError("[Shuihu] Missing Resources/Shaders/ShuihuFx.shader; effects fall back to Sprites/Default");
                    _shader = Shader.Find("Sprites/Default");
                }
            }
            var m = new Material(_shader) { mainTexture = texture };
            m.SetFloat("_SrcBlend", (float)src);
            m.SetFloat("_DstBlend", (float)dst);
            return m;
        }

        private static float Radius(float x, float y) => Mathf.Sqrt(x * x + y * y);

        private static Texture2D Build(string name, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[Size * Size];
            for (int j = 0; j < Size; j++)
            {
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size * 2f - 1f;
                    float y = (j + 0.5f) / Size * 2f - 1f;
                    byte a = (byte)(Mathf.Clamp01(alpha(x, y)) * 255f);
                    pixels[j * Size + i] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
