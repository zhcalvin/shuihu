using System;
using System.Collections.Generic;
using Shuihu.Core.Input;

namespace Shuihu.Core.Data
{
    public static class CharacterIds
    {
        public const string WuSong = "wusong";
        public const string LuZhishen = "luzhishen";
    }

    public enum ButtonCombo { Light, Heavy, Special, LightHeavy, SpecialHeavy }

    public enum CommandContext { Ground, Air }

    /// <summary>
    /// Maps an input to a move. Assisted commands use the one-button 绝 (Special) key for
    /// touch players and deal reduced damage (see CombatTuning.AssistedDamagePercent).
    /// </summary>
    public sealed record CommandSpec(
        string MoveId,
        Motion Motion,
        ButtonCombo Combo,
        CommandContext Context = CommandContext.Ground,
        bool Assisted = false);

    public sealed record CharacterDef
    {
        public string Id { get; init; }
        public int MaxHealth { get; init; }
        public int WalkForwardSpeed { get; init; }
        public int WalkBackSpeed { get; init; }
        public int JumpSquatFrames { get; init; }
        public int JumpVelocityY { get; init; }
        public int JumpVelocityX { get; init; }
        public int Gravity { get; init; }

        public BoxSpec StandHurtbox { get; init; }
        public BoxSpec CrouchHurtbox { get; init; }
        public BoxSpec AirHurtbox { get; init; }
        public BoxSpec GroundPushbox { get; init; }
        public BoxSpec AirPushbox { get; init; }

        public IReadOnlyDictionary<string, MoveData> Moves { get; init; } = new Dictionary<string, MoveData>();

        /// <summary>Checked in order: first match wins, so list supers and specials first.</summary>
        public IReadOnlyList<CommandSpec> Commands { get; init; } = Array.Empty<CommandSpec>();

        public MoveData Move(string moveId)
        {
            if (moveId != null && Moves.TryGetValue(moveId, out var move)) return move;
            throw new ArgumentException($"Character '{Id}' has no move '{moveId}'", nameof(moveId));
        }
    }
}
