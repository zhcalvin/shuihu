using System.Collections.Generic;
using UnityEngine;

namespace Shuihu.Game.Flow
{
    /// <summary>
    /// Select-screen art baked from the in-game fighters (Resources/Portraits/&lt;id&gt;_face / _full,
    /// see PortraitBaker). Missing art returns null and the screen falls back to names only.
    /// </summary>
    public static class Portraits
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Face(string characterId) => Load(characterId + "_face");

        public static Texture2D Full(string characterId) => Load(characterId + "_full");

        private static Texture2D Load(string name)
        {
            if (Cache.TryGetValue(name, out var tex)) return tex;
            tex = Resources.Load<Texture2D>("Portraits/" + name);
            Cache[name] = tex;
            return tex;
        }
    }
}
