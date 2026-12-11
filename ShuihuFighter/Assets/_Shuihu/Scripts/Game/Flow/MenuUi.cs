using Shuihu.Game.Hud;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>
    /// Menu widgets in 1080p reference units (OnGUI): dark lacquer panels with gold and vermilion
    /// accents. Items react to mouse / touch; keyboard focus is drawn from the caller's cursor.
    /// </summary>
    public static class MenuUi
    {
        public static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        public static readonly Color Vermilion = new Color(0.78f, 0.14f, 0.1f);
        public static readonly Color Paper = new Color(0.96f, 0.92f, 0.84f);
        public static readonly Color Muted = new Color(0.78f, 0.74f, 0.68f);
        public static readonly Color Good = new Color(0.45f, 0.85f, 0.4f);
        private static readonly Color PanelColor = new Color(0.06f, 0.04f, 0.04f, 0.82f);
        private static readonly Color ItemColor = new Color(0.12f, 0.08f, 0.07f, 0.85f);
        private static readonly Color ItemFocus = new Color(0.55f, 0.1f, 0.07f, 0.95f);

        public static float Width => GuiKit.RefWidth;

        public static void Dim(float alpha) => GuiKit.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, alpha));

        public static void Panel(Rect r)
        {
            GuiKit.Fill(GuiKit.S(r), PanelColor);
            GuiKit.Fill(GuiKit.S(new Rect(r.x, r.y, r.width, 4f)), Gold);
            GuiKit.Fill(GuiKit.S(new Rect(r.x, r.yMax - 4f, r.width, 4f)), Gold);
        }

        /// <summary>Centered text across the screen width.</summary>
        public static void Title(string text, float y, int size, Color color) =>
            GuiKit.Text(new Rect(0f, y, Width, size * 1.4f), text, size, TextAnchor.MiddleCenter, color);

        public static void Label(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true) =>
            GuiKit.Text(r, text, size, anchor, color, bold);

        /// <summary>A menu row; returns true when clicked or tapped.</summary>
        public static bool Item(Rect r, string label, bool focused, int size = 40)
        {
            GuiKit.Fill(GuiKit.S(r), focused ? ItemFocus : ItemColor);
            if (focused)
            {
                GuiKit.Fill(GuiKit.S(new Rect(r.x, r.y, 8f, r.height)), Gold);
                GuiKit.Text(new Rect(r.x + 18f, r.y, 40f, r.height), "▶", size - 8, TextAnchor.MiddleLeft, Gold);
            }
            GuiKit.Text(r, label, size, TextAnchor.MiddleCenter, focused ? Gold : Paper);
            return Clicked(r);
        }

        /// <summary>A "◀ value ▶" selector row. Returns -1 / +1 when an arrow is clicked, else 0.</summary>
        public static int Selector(Rect r, string caption, string value, bool focused)
        {
            GuiKit.Fill(GuiKit.S(r), focused ? ItemFocus : ItemColor);
            if (focused) GuiKit.Fill(GuiKit.S(new Rect(r.x, r.y, 8f, r.height)), Gold);
            GuiKit.Text(new Rect(r.x + 30f, r.y, 260f, r.height), caption, 34, TextAnchor.MiddleLeft, Muted);
            var left = new Rect(r.x + 300f, r.y, 70f, r.height);
            var right = new Rect(r.xMax - 90f, r.y, 70f, r.height);
            GuiKit.Text(left, "◀", 34, TextAnchor.MiddleCenter, focused ? Gold : Muted);
            GuiKit.Text(right, "▶", 34, TextAnchor.MiddleCenter, focused ? Gold : Muted);
            GuiKit.Text(new Rect(left.xMax, r.y, right.x - left.xMax, r.height), value, 40, TextAnchor.MiddleCenter, focused ? Gold : Paper);
            if (Clicked(left)) return -1;
            if (Clicked(right)) return 1;
            return 0;
        }

        /// <summary>Horizontal bar, e.g. health. Turns orange when low.</summary>
        public static void Bar(Rect r, float pct, Color color)
        {
            GuiKit.Fill(GuiKit.S(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f)), new Color(0f, 0f, 0f, 0.7f));
            var fill = pct < 0.25f ? new Color(1f, 0.45f, 0.2f) : color;
            GuiKit.Fill(GuiKit.S(new Rect(r.x, r.y, r.width * Mathf.Clamp01(pct), r.height)), fill);
        }

        /// <summary>Row of five pips showing a 1..8 level as stars (★ filled, ☆ empty).</summary>
        public static string Stars(int level, int max)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i <= max; i++) sb.Append(i <= level ? '★' : '☆');
            return sb.ToString();
        }

        private static bool Clicked(Rect refRect) => GUI.Button(GuiKit.S(refRect), GUIContent.none, GUIStyle.none);
    }
}
