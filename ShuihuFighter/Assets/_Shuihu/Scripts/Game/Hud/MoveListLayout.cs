using UnityEngine;

namespace Shuihu.Game.Hud
{
    /// <summary>
    /// Where the training move list (right) and the recommended-combos panel (left of it) go for a screen
    /// width in reference units: 16:9 keeps the roomy layout; narrower screens (iPad 4:3 is 1440 wide) slim
    /// the move list so both panels stay on screen.
    /// </summary>
    public readonly struct MoveListLayout
    {
        /// <summary>Each panel's background reaches this far past its text.</summary>
        public const float Pad = 20f;
        private const float Margin = 40f;
        private const float Gap = 60f;
        private const float ListMax = 820f;
        private const float ListMin = 640f;
        private const float CombosMax = 640f;
        private const float NameMax = 400f;

        public readonly float ListX, ListW, CombosX, CombosW, NameW;

        public MoveListLayout(float listX, float listW, float combosX, float combosW, float nameW)
        {
            ListX = listX;
            ListW = listW;
            CombosX = combosX;
            CombosW = combosW;
            NameW = nameW;
        }

        public static MoveListLayout For(float width)
        {
            float listW = Mathf.Clamp(width - 2f * Margin - Gap - CombosMax, ListMin, ListMax);
            float listX = width - listW - Margin;
            float combosW = Mathf.Min(CombosMax, listX - Gap - Margin);
            float combosX = listX - Gap - combosW;
            return new MoveListLayout(listX, listW, combosX, combosW, Mathf.Min(NameMax, listW * 0.5f));
        }
    }
}
