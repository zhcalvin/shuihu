using System;
using System.Collections.Generic;
using Shuihu.Core.Input;

namespace Shuihu.Core.Data
{
    public static class CharacterIds
    {
        public const string WuSong = "wusong";
        public const string LuZhishen = "luzhishen";
        public const string LinChong = "linchong";
        public const string LiKui = "likui";
        public const string HuSanniang = "husanniang";
        public const string YanQing = "yanqing";
    }

    public enum ButtonCombo { Light, Heavy, Special, LightHeavy, SpecialHeavy }

    public enum CommandContext { Ground, Air }

    /// <summary>
    /// Maps an input to a move. Assisted commands use the one-button 绝 (Special) key for
    /// touch players and deal reduced damage (see CombatTuning.AssistedDamagePercent).
    /// A command with <see cref="After"/> is a follow-up (target combo): it only comes out as a
    /// cancel from that move after it made contact, never from neutral.
    /// </summary>
    public sealed record CommandSpec(
        string MoveId,
        Motion Motion,
        ButtonCombo Combo,
        CommandContext Context = CommandContext.Ground,
        bool Assisted = false,
        string After = null)
    {
        public bool IsFollowUp => After != null;
    }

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

        // Dashes (66 / 44). The back dash is invulnerable for its first frames.
        public int DashFrames { get; init; } = 16;
        public int DashSpeed { get; init; } = 900;
        public int BackDashFrames { get; init; } = 22;
        public int BackDashSpeed { get; init; } = 750;
        public int BackDashInvulnFrames { get; init; } = 7;
        /// <summary>Last frames of the back dash spent landing in place (punishable).</summary>
        public int BackDashRecoveryFrames { get; init; } = 7;

        public BoxSpec StandHurtbox { get; init; }
        public BoxSpec CrouchHurtbox { get; init; }
        public BoxSpec AirHurtbox { get; init; }
        public BoxSpec GroundPushbox { get; init; }
        public BoxSpec AirPushbox { get; init; }

        public IReadOnlyDictionary<string, MoveData> Moves { get; init; } = new Dictionary<string, MoveData>();

        /// <summary>Checked in order: first match wins, so list supers and specials first.</summary>
        public IReadOnlyList<CommandSpec> Commands { get; init; } = Array.Empty<CommandSpec>();

        public bool HasFollowUp(string moveId)
        {
            foreach (var c in Commands)
            {
                if (c.After == moveId) return true;
            }
            return false;
        }

        public MoveData Move(string moveId)
        {
            if (moveId != null && Moves.TryGetValue(moveId, out var move)) return move;
            throw new ArgumentException($"Character '{Id}' has no move '{moveId}'", nameof(moveId));
        }
    }
}
