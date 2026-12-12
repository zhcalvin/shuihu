using System.Collections.Generic;
using Shuihu.Core.Data;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>Grey-box costume colors and proportions. Replaced by real models in Phase 2.</summary>
    public sealed class FighterLook
    {
        public Color Robe, Trousers, Skin, Shoes, Sash, Weapon;
        /// <summary>Alpha 0 = no headband (鲁智深 is a shaven monk).</summary>
        public Color HeadbandColor;
        public float TorsoWidth, SkirtLength;

        private static readonly Dictionary<string, FighterLook> Looks = new Dictionary<string, FighterLook>
        {
            // 武松: dark red short robe, black trousers, black headband.
            [CharacterIds.WuSong] = new FighterLook
            {
                Robe = new Color(0.55f, 0.13f, 0.12f), Trousers = new Color(0.14f, 0.14f, 0.16f),
                Skin = new Color(0.86f, 0.70f, 0.55f), Shoes = new Color(0.08f, 0.08f, 0.09f),
                Sash = new Color(0.93f, 0.90f, 0.82f), Weapon = Color.clear,
                HeadbandColor = new Color(0.10f, 0.10f, 0.11f), TorsoWidth = 0.30f, SkirtLength = 0.40f,
            },
            // 林冲: navy martial robe, dark trousers, red-shafted 丈八蛇矛, dark blue head wrap.
            [CharacterIds.LinChong] = new FighterLook
            {
                Robe = new Color(0.16f, 0.22f, 0.38f), Trousers = new Color(0.14f, 0.14f, 0.16f),
                Skin = new Color(0.84f, 0.68f, 0.54f), Shoes = new Color(0.08f, 0.08f, 0.09f),
                Sash = new Color(0.40f, 0.25f, 0.15f), Weapon = new Color(0.55f, 0.10f, 0.10f),
                HeadbandColor = new Color(0.12f, 0.16f, 0.30f), TorsoWidth = 0.33f, SkirtLength = 0.55f,
            },
            // 李逵: black open vest, red sash, dark grey trousers, two iron axes.
            [CharacterIds.LiKui] = new FighterLook
            {
                Robe = new Color(0.10f, 0.10f, 0.11f), Trousers = new Color(0.25f, 0.25f, 0.27f),
                Skin = new Color(0.62f, 0.44f, 0.32f), Shoes = new Color(0.55f, 0.45f, 0.30f),
                Sash = new Color(0.75f, 0.12f, 0.10f), Weapon = Color.clear,
                HeadbandColor = new Color(0.70f, 0.12f, 0.10f), TorsoWidth = 0.40f, SkirtLength = 0.30f,
            },
            // 扈三娘: red robe, green sash, silver armor plates, two steel sabers.
            [CharacterIds.HuSanniang] = new FighterLook
            {
                Robe = new Color(0.78f, 0.14f, 0.12f), Trousers = new Color(0.20f, 0.16f, 0.18f),
                Skin = new Color(0.92f, 0.78f, 0.68f), Shoes = new Color(0.08f, 0.08f, 0.09f),
                Sash = new Color(0.16f, 0.36f, 0.26f), Weapon = Color.clear,
                HeadbandColor = Color.clear, TorsoWidth = 0.30f, SkirtLength = 0.45f,
            },
            // 燕青: white silk vest and trousers, red cord sash, tan boots, white head scarf, tattooed arms.
            [CharacterIds.YanQing] = new FighterLook
            {
                Robe = new Color(0.92f, 0.91f, 0.88f), Trousers = new Color(0.88f, 0.87f, 0.84f),
                Skin = new Color(0.93f, 0.80f, 0.70f), Shoes = new Color(0.72f, 0.56f, 0.34f),
                Sash = new Color(0.80f, 0.12f, 0.10f), Weapon = Color.clear,
                HeadbandColor = new Color(0.95f, 0.95f, 0.93f), TorsoWidth = 0.32f, SkirtLength = 0.35f,
            },
            // 鲁智深: saffron monk robe, grey trousers, iron 水磨禅杖, bald.
            [CharacterIds.LuZhishen] = new FighterLook
            {
                Robe = new Color(0.86f, 0.50f, 0.14f), Trousers = new Color(0.32f, 0.30f, 0.28f),
                Skin = new Color(0.88f, 0.72f, 0.58f), Shoes = new Color(0.20f, 0.16f, 0.12f),
                Sash = new Color(0.38f, 0.22f, 0.12f), Weapon = new Color(0.22f, 0.22f, 0.24f),
                HeadbandColor = Color.clear, TorsoWidth = 0.40f, SkirtLength = 0.55f,
            },
        };

        public static FighterLook For(string characterId) =>
            characterId != null && Looks.TryGetValue(characterId, out var look) ? look : Looks[CharacterIds.WuSong];
    }
}
