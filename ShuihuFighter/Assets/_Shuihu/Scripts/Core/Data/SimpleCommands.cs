using System;
using System.Collections.Generic;
using Shuihu.Core.Input;

namespace Shuihu.Core.Data
{
    /// <summary>
    /// 简易出招, the same for every hero: 绝, →+绝 and ←+绝 pick one of up to three specials, adding
    /// 重 gives the heavy version, ↓+绝+重 is the super and 怒 throws it in one press. No command
    /// needs more than one direction, so a virtual stick never has to roll.
    /// </summary>
    public static class SimpleCommands
    {
        /// <summary>
        /// The super and special commands, in matching order. Specials are numpad move names
        /// ("236" → "{id}.236L" and "{id}.236H"); <paramref name="back"/> may be null.
        /// </summary>
        public static IReadOnlyList<CommandSpec> For(string characterId, string neutral, string forward, string back)
        {
            if (string.IsNullOrEmpty(characterId)) throw new ArgumentException("Character id required", nameof(characterId));
            if (string.IsNullOrEmpty(neutral)) throw new ArgumentException("A neutral special is required", nameof(neutral));
            if (string.IsNullOrEmpty(forward)) throw new ArgumentException("A forward special is required", nameof(forward));

            string super = characterId + ".super";
            var list = new List<CommandSpec> { new CommandSpec(super, Motion.None, ButtonCombo.Super, Shortcut: true) };
            // ↘ and ↙ count as forward and back, so they come before the ↓ super: only a clean ↓ spends rage.
            AddSpecial(list, characterId, forward, Motion.Forward);
            if (back != null) AddSpecial(list, characterId, back, Motion.Back);
            list.Add(new CommandSpec(super, Motion.Down, ButtonCombo.SpecialHeavy));
            AddSpecial(list, characterId, neutral, Motion.None);
            return list;
        }

        // The 绝+重 command goes first, or 绝 alone would win whenever both land on one frame.
        private static void AddSpecial(List<CommandSpec> list, string characterId, string special, Motion motion)
        {
            list.Add(new CommandSpec($"{characterId}.{special}H", motion, ButtonCombo.SpecialHeavy));
            list.Add(new CommandSpec($"{characterId}.{special}L", motion, ButtonCombo.Special));
        }
    }
}
