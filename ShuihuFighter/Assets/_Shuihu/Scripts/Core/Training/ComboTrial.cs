using System;
using System.Collections.Generic;
using Shuihu.Core.Data;

namespace Shuihu.Core.Training
{
    /// <summary>A combo challenge (连段挑战): land these moves in order inside one combo.</summary>
    public sealed record ComboTrial
    {
        public string Id { get; }
        public string CharacterId { get; }
        public IReadOnlyList<string> Steps { get; }

        public ComboTrial(string id, string characterId, IReadOnlyList<string> steps)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Trial needs an id", nameof(id));
            if (string.IsNullOrEmpty(characterId)) throw new ArgumentException("Trial needs a character", nameof(characterId));
            if (steps == null || steps.Count == 0) throw new ArgumentException($"{id}: trial needs at least one step", nameof(steps));
            Id = id;
            CharacterId = characterId;
            Steps = steps;
        }
    }

    /// <summary>Shipped trials, easiest first. Every one is proven possible by a test that plays it.</summary>
    public static class ComboTrials
    {
        private static readonly Dictionary<string, IReadOnlyList<ComboTrial>> ById = new Dictionary<string, IReadOnlyList<ComboTrial>>
        {
            [CharacterIds.WuSong] = new[]
            {
                Wu("wusong.trial1", "5L", "5L", "236L"),
                Wu("wusong.trial2", "2L", "5H", "236H"),
                Wu("wusong.trial3", "5H", "5HH", "623L"),
                Wu("wusong.trial4", "2L", "2L", "5H", "214H"),
                Wu("wusong.trial5", "5L", "5H", "236L", "super"),
            },
            [CharacterIds.LinChong] = new[]
            {
                Lin("linchong.trial1", "5L", "236L"),
                Lin("linchong.trial2", "2L", "5L", "236H"),
                Lin("linchong.trial3", "5H", "5HH", "623L"),
                Lin("linchong.trial4", "5H", "236L", "super"),
            },
            [CharacterIds.LiKui] = new[]
            {
                Make("likui.trial1", CharacterIds.LiKui, new[] { "5L", "236L" }),
                Make("likui.trial2", CharacterIds.LiKui, new[] { "2L", "5H", "236H" }),
                Make("likui.trial3", CharacterIds.LiKui, new[] { "5H", "5HH", "623L" }),
                Make("likui.trial4", CharacterIds.LiKui, new[] { "5H", "236L", "super" }),
            },
            [CharacterIds.HuSanniang] = new[]
            {
                Make("husanniang.trial1", CharacterIds.HuSanniang, new[] { "5L", "5L", "236L" }),
                Make("husanniang.trial2", CharacterIds.HuSanniang, new[] { "2L", "5H", "236H" }),
                Make("husanniang.trial3", CharacterIds.HuSanniang, new[] { "5L", "5H", "5HH" }),
                Make("husanniang.trial4", CharacterIds.HuSanniang, new[] { "2L", "5L", "236L", "super" }),
            },
            [CharacterIds.YanQing] = new[]
            {
                Make("yanqing.trial1", CharacterIds.YanQing, new[] { "5L", "5L", "2H" }),
                Make("yanqing.trial2", CharacterIds.YanQing, new[] { "5H", "236H" }),
                Make("yanqing.trial3", CharacterIds.YanQing, new[] { "5L", "5H", "5HH" }),
                Make("yanqing.trial4", CharacterIds.YanQing, new[] { "2L", "5H", "236H" }),
            },
            [CharacterIds.LuZhishen] = new[]
            {
                Lu("luzhishen.trial1", "5L", "236L"),
                Lu("luzhishen.trial2", "2L", "5L", "236H"),
                Lu("luzhishen.trial3", "5H", "5HH"),
                Lu("luzhishen.trial4", "5H", "236L", "super"),
            },
        };

        public static IReadOnlyList<ComboTrial> For(string characterId)
        {
            if (characterId != null && ById.TryGetValue(characterId, out var trials)) return trials;
            throw new ArgumentException($"No combo trials for '{characterId}'", nameof(characterId));
        }

        private static ComboTrial Wu(string id, params string[] steps) => Make(id, CharacterIds.WuSong, steps);

        private static ComboTrial Lin(string id, params string[] steps) => Make(id, CharacterIds.LinChong, steps);

        private static ComboTrial Lu(string id, params string[] steps) => Make(id, CharacterIds.LuZhishen, steps);

        private static ComboTrial Make(string id, string character, string[] steps)
        {
            var full = new string[steps.Length];
            for (int i = 0; i < steps.Length; i++) full[i] = character + "." + steps[i];
            return new ComboTrial(id, character, full);
        }
    }
}
