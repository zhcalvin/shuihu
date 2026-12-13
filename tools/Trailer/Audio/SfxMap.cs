namespace Trailer.Audio;

/// <summary>The game's sound effects (Shuihu.Game.Feel.Sfx).</summary>
public enum Sfx { HitLight, HitMedium, HitHeavy, HitSuper, Block, Whoosh, Gong, Drum, Thud, Ko, Step }

/// <summary>A fight event as logged by the capture (type, actor, hit strength, counter hit, move).</summary>
public sealed record FightEvent(string Type, int Player, string Strength, bool Counter, string MoveId = "");

/// <summary>One sound played at a volume with a random pitch spread.</summary>
public sealed record Play(Sfx Sound, double Volume, double PitchJitter);

/// <summary>Recorded variation folders (Resources/Audio) and how loud the synthesized version plays under them.</summary>
public sealed record SfxLayers(IReadOnlyList<(string Folder, double Volume)> Recorded, double Synth);

/// <summary>
/// Mirrors the game: which sounds HitFeelDirector plays for each fight event, and how ProceduralSfx
/// layers recordings over its synthesized sounds. Keep in step with those two files.
/// </summary>
public static class SfxMap
{
    private const double Jitter = 0.06;

    public static IReadOnlyList<Play> For(FightEvent e) => e.Type switch
    {
        "Hit" => Hit(e),
        "Block" => new[] { new Play(Sfx.Block, 0.8, Jitter) },
        "Throw" => new[] { new Play(Sfx.HitHeavy, 1, Jitter) },
        "Shot" => new[] { new Play(Sfx.Whoosh, 0.9, 0.1), new Play(Sfx.Step, 0.5, 0.15) },
        "Clash" => new[] { new Play(Sfx.Block, 0.9, Jitter) },
        "SuperFreeze" => new[] { new Play(Sfx.Gong, 0.9, 0) },
        "MoveStart" => e.Strength is "Heavy" or "Super" ? new[] { new Play(Sfx.Whoosh, 0.6, 0.12) } : Array.Empty<Play>(),
        "KnockdownLand" => new[] { new Play(Sfx.Thud, 1, Jitter) },
        "GroundBounce" => new[] { new Play(Sfx.Thud, 1, 0), new Play(Sfx.HitHeavy, 0.5, Jitter) },
        "WallBounce" => new[] { new Play(Sfx.Thud, 1, 0), new Play(Sfx.HitHeavy, 0.6, Jitter) },
        "Land" => new[] { new Play(Sfx.Step, 0.8, 0.1) },
        "KO" => new[] { new Play(Sfx.Ko, 1, 0) },
        "RoundStart" => new[] { new Play(Sfx.Drum, 0.9, 0) },
        "Fight" => new[] { new Play(Sfx.Gong, 0.6, 0) },
        _ => Array.Empty<Play>(),
    };

    private static IReadOnlyList<Play> Hit(FightEvent e)
    {
        var sound = e.Strength switch
        {
            "Light" => Sfx.HitLight,
            "Medium" => Sfx.HitMedium,
            "Heavy" => Sfx.HitHeavy,
            _ => Sfx.HitSuper,
        };
        var hit = new Play(sound, 1, Jitter);
        return e.Counter ? new[] { hit, new Play(Sfx.Block, 0.5, 0) } : new[] { hit };
    }

    public static SfxLayers Layers(Sfx sound) => sound switch
    {
        Sfx.HitLight => new(new[] { ("hit_light", 0.8) }, 0),
        Sfx.HitMedium => new(new[] { ("hit_light", 1.0), ("hit_heavy", 0.45) }, 0),
        Sfx.HitHeavy => new(new[] { ("hit_heavy", 1.0), ("body_heavy", 0.6) }, 0.5),
        Sfx.HitSuper => new(new[] { ("hit_heavy", 1.0), ("body_heavy", 0.8) }, 0.7),
        Sfx.Block => new(new[] { ("block", 0.8) }, 0.25),
        Sfx.Thud => new(new[] { ("thud", 0.9) }, 0.4),
        Sfx.Gong => new(new[] { ("bell", 0.8) }, 0.4),
        Sfx.Ko => new(new[] { ("hit_heavy", 1.0), ("body_heavy", 1.0) }, 0.8),
        Sfx.Step => new(new[] { ("step", 0.7) }, 0),
        _ => new(Array.Empty<(string, double)>(), 1),
    };
}
