using System;
using System.Collections.Generic;
using Shuihu.Core.Data;
using Shuihu.Core.Input;

namespace Shuihu.Core.Sim
{
    public enum FighterAction
    {
        Idle,
        WalkForward,
        WalkBack,
        Crouch,
        JumpSquat,
        Jump,
        Landing,
        Attack,
        Hitstun,
        Blockstun,
        Launched,
        Knockdown,
        Dash,
        BackDash,
    }

    public enum MatchPhase { Intro, Fight, RoundOver, MatchOver }

    /// <summary>
    /// Complete, immutable state of one fighter. Every frame produces a new instance, so any
    /// past frame can be kept as a snapshot for rollback, replays and debugging.
    /// </summary>
    public sealed record FighterState
    {
        public int Player { get; init; }
        public string CharacterId { get; init; }

        public int X { get; init; }
        public int Y { get; init; }
        public int Vx { get; init; }
        public int Vy { get; init; }
        public bool Airborne { get; init; }
        /// <summary>+1 = facing right, -1 = facing left.</summary>
        public int Facing { get; init; } = 1;

        public int Health { get; init; }
        public int Meter { get; init; }

        public FighterAction Action { get; init; }
        /// <summary>1-based frame counter inside the current action.</summary>
        public int ActionFrame { get; init; } = 1;
        /// <summary>Remaining hitstun / blockstun / knockdown / landing frames.</summary>
        public int StunFrames { get; init; }
        public int JumpDir { get; init; }

        public string MoveId { get; init; }
        public int HitGroupsMask { get; init; }
        public bool MoveContact { get; init; }
        public bool MoveHitConfirmed { get; init; }
        public int DamagePercent { get; init; } = 100;
        public bool AirAttackUsed { get; init; }
        public bool Crouching { get; init; }

        public int PushVelocity { get; init; }
        /// <summary>Hits taken in the current combo (drives scaling and the combo counter).</summary>
        public int ComboHits { get; init; }
        public int ComboDamage { get; init; }
        public int JuggleCount { get; init; }
        public bool HardKnockdown { get; init; }
        /// <summary>Launched by a 弹地 hit: the next landing bounces instead of knocking down.</summary>
        public bool PendingGroundBounce { get; init; }
        /// <summary>Launched by a 踢飞 hit: reaching the wall or screen edge bounces back.</summary>
        public bool PendingWallBounce { get; init; }

        public int LastConsumedPressFrame { get; init; } = -1;
        public InputHistory Inputs { get; init; } = InputHistory.Empty;

        public CharacterDef Def => CharacterRegistry.Get(CharacterId);
    }

    public sealed record MatchConfig
    {
        public int RoundsToWin { get; init; } = 2;
        public int RoundSeconds { get; init; } = 99;
        /// <summary>Training: no timer, no KO, health refills after each combo, full meter.</summary>
        public bool IsTraining { get; init; }
        public int StageHalfWidth { get; init; } = Units.Cm(750);
        /// <summary>Fighters can't be further apart than the camera can frame.</summary>
        public int MaxSeparation { get; init; } = Units.Cm(520);
        public int StartDistance { get; init; } = Units.Cm(300);
        public int IntroFrames { get; init; } = 100;
        public int RoundOverFrames { get; init; } = 210;
        /// <summary>Damage dealt by each side, in percent (challenge mode makes later CPUs hit harder).</summary>
        public int P1DamagePercent { get; init; } = 100;
        public int P2DamagePercent { get; init; } = 100;
        /// <summary>Health each side starts with; 0 = full (challenge mode carries wounds between stages).</summary>
        public int P1StartHealth { get; init; }
        public int P2StartHealth { get; init; }

        public int DamagePercentOf(int player) => player == 0 ? P1DamagePercent : P2DamagePercent;

        public int StartHealthOf(int player) => player == 0 ? P1StartHealth : P2StartHealth;

        public static MatchConfig Default { get; } = new MatchConfig();

        public static MatchConfig Training { get; } = new MatchConfig { IsTraining = true, IntroFrames = 0 };
    }

    public enum FightEventType
    {
        RoundStart,
        Fight,
        MoveStart,
        Jump,
        Land,
        Hit,
        Block,
        Throw,
        SuperFreeze,
        KnockdownLand,
        KO,
        TimeOver,
        MatchEnd,
        GroundBounce,
        WallBounce,
        /// <summary>Two missiles met in the air and destroyed each other.</summary>
        Clash,
        /// <summary>A missile was fired (X/Y = where it starts).</summary>
        Shot,
    }

    /// <summary>
    /// Something the presentation layer should react to (sparks, shake, sound, haptics).
    /// Player is the actor: the attacker for Hit/Block/Throw, the winner for KO/MatchEnd.
    /// </summary>
    public sealed record FightEvent(
        FightEventType Type,
        int Player,
        int X = 0,
        int Y = 0,
        HitStrength Strength = HitStrength.Light,
        bool Counter = false,
        int Damage = 0,
        int Combo = 0,
        string MoveId = null,
        int Value = 0);

    /// <summary>
    /// A missile in flight (燕青's crossbow bolt). Owner is the player who fired it; its spec is the
    /// firing move's <see cref="ProjectileSpec"/>. Age counts frames since it was fired, and
    /// DamagePercent is the shooter's at that moment (assisted inputs hit softer).
    /// </summary>
    public sealed record ProjectileState(int Owner, string MoveId, int X, int Y, int Vx, int Age, int DamagePercent = 100)
    {
        public int Facing => Vx >= 0 ? 1 : -1;
    }

    public sealed record MatchState
    {
        public const int NoWinner = -1;
        public const int DrawResult = 2;

        public MatchConfig Config { get; init; } = MatchConfig.Default;
        public int Frame { get; init; }
        public FighterState P1 { get; init; }
        public FighterState P2 { get; init; }
        public int Hitstop { get; init; }
        public int SuperFreeze { get; init; }
        public int SuperFreezeOwner { get; init; } = NoWinner;
        public int TimerFrames { get; init; }
        public int Round { get; init; } = 1;
        public int P1Wins { get; init; }
        public int P2Wins { get; init; }
        public MatchPhase Phase { get; init; }
        public int PhaseFrame { get; init; }
        public int RoundWinner { get; init; } = NoWinner;
        public int Winner { get; init; } = NoWinner;
        public IReadOnlyList<FightEvent> Events { get; init; } = Array.Empty<FightEvent>();
        /// <summary>Missiles in flight, oldest first.</summary>
        public IReadOnlyList<ProjectileState> Projectiles { get; init; } = Array.Empty<ProjectileState>();

        public FighterState Fighter(int index) => index == 0 ? P1 : P2;

        public MatchState WithFighter(int index, FighterState fighter) =>
            index == 0 ? this with { P1 = fighter } : this with { P2 = fighter };

        public int TimerSeconds => (TimerFrames + Units.FramesPerSecond - 1) / Units.FramesPerSecond;
    }
}
