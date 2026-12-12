using System;
using System.Collections.Generic;
using Shuihu.Core.Data.Characters;

namespace Shuihu.Core.Data
{
    /// <summary>All playable characters. Add new 好汉 here.</summary>
    public static class CharacterRegistry
    {
        private static readonly IReadOnlyList<CharacterDef> Defs = new[] { WuSong.Create(), LinChong.Create(), LuZhishen.Create(), LiKui.Create(), HuSanniang.Create(), YanQing.Create() };
        private static readonly IReadOnlyDictionary<string, CharacterDef> ById = Index(Defs);

        public static IReadOnlyList<CharacterDef> All => Defs;

        public static bool Exists(string id) => id != null && ById.ContainsKey(id);

        public static CharacterDef Get(string id)
        {
            if (id != null && ById.TryGetValue(id, out var def)) return def;
            throw new ArgumentException($"Unknown character id '{id}'", nameof(id));
        }

        private static IReadOnlyDictionary<string, CharacterDef> Index(IReadOnlyList<CharacterDef> defs)
        {
            var dict = new Dictionary<string, CharacterDef>();
            foreach (var d in defs) dict.Add(d.Id, d);
            return dict;
        }
    }
}
