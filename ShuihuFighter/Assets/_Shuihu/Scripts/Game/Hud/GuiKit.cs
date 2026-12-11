using System.Collections.Generic;
using UnityEngine;

namespace Shuihu.Game.Hud
{
    /// <summary>
    /// Immediate-mode GUI helpers for the grey-box HUD (OnGUI). Layout is authored at 1920×1080
    /// and scaled; the real HUD will move to UI Toolkit / uGUI with proper fonts in Phase 2.
    /// </summary>
    public static class GuiKit
    {
        public const float RefHeight = 1080f;

        private static Texture2D _white;
        private static Texture2D _disc;
        private static Texture2D _ring;
        private static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        private static Font _font;
        private static bool _fontLoaded;

        /// <summary>
        /// Source Han Sans CN Bold (SIL OFL, Resources/Fonts) — covers 简体 and the 繁體 strings we use.
        /// Null falls back to the platform font.
        /// </summary>
        public static Font UiFont
        {
            get
            {
                if (_fontLoaded) return _font;
                _fontLoaded = true;
                _font = Resources.Load<Font>("Fonts/SourceHanSansCN-Bold");
                if (_font == null) Debug.LogWarning("[Shuihu] Resources/Fonts/SourceHanSansCN-Bold missing; using the system font");
                return _font;
            }
        }

        public static float Scale => Screen.height / RefHeight;

        public static Texture2D White => _white != null ? _white : (_white = Solid());
        public static Texture2D Disc => _disc != null ? _disc : (_disc = Circle(128, 0f));
        public static Texture2D Ring => _ring != null ? _ring : (_ring = Circle(128, 0.78f));

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void Draw(Rect r, Texture2D tex, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// <summary>Label in reference pixels (scaled), with a drop shadow for readability.</summary>
        public static void Text(Rect refRect, string text, int refSize, TextAnchor anchor, Color color, bool bold = true)
        {
            var style = StyleFor(Mathf.Max(8, Mathf.RoundToInt(refSize * Scale)), anchor, bold);
            var r = S(refRect);
            var shadow = new Rect(r.x + 2 * Scale, r.y + 2 * Scale, r.width, r.height);
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.75f);
            GUI.Label(shadow, text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
        }

        public static bool Button(Rect refRect, string text, int refSize = 34)
        {
            var style = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(refSize * Scale) };
            if (UiFont != null) style.font = UiFont;
            return GUI.Button(S(refRect), text, style);
        }

        /// <summary>Reference-space rect (1080p tall, width follows the aspect ratio) → screen pixels.</summary>
        public static Rect S(Rect r) => new Rect(r.x * Scale, r.y * Scale, r.width * Scale, r.height * Scale);

        public static float RefWidth => Screen.width / Scale;

        private static GUIStyle StyleFor(int size, TextAnchor anchor, bool bold)
        {
            int key = size * 100 + (int)anchor * 2 + (bold ? 1 : 0);
            if (Styles.TryGetValue(key, out var style)) return style;
            style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = anchor,
                // The bundled font is already bold; synthesising bold on top of it smears the strokes.
                fontStyle = bold && UiFont == null ? FontStyle.Bold : FontStyle.Normal,
                wordWrap = false,
                clipping = TextClipping.Overflow,
            };
            if (UiFont != null) style.font = UiFont;
            Styles[key] = style;
            return style;
        }

        private static Texture2D Solid()
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            return t;
        }

        /// <summary>Anti-aliased disc, or ring when innerRatio &gt; 0.</summary>
        private static Texture2D Circle(int size, float innerRatio)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            float r = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float outer = Mathf.Clamp01(r - d);
                    float inner = innerRatio > 0f ? Mathf.Clamp01(d - r * innerRatio) : 1f;
                    byte a = (byte)(255 * Mathf.Min(outer, inner));
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }
    }
}
