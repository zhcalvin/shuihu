using System.Text.Json;
using Trailer.Audio;

namespace Trailer.Edl;

/// <summary>A move as the game teaches it: name, command and kind (Normal, Special, Super...).</summary>
public sealed record MoveInfo(string Name, string Input, string Kind);

/// <summary>Move names and commands exported from the game (tools/Trailer/capture/ExportMoves.cs → moves.json).</summary>
public sealed class MoveBook
{
    private readonly IReadOnlyDictionary<string, MoveInfo> _moves;

    private MoveBook(IReadOnlyDictionary<string, MoveInfo> moves) => _moves = moves;

    public MoveInfo? Get(string moveId) => _moves.TryGetValue(moveId, out var m) ? m : null;

    public static MoveBook Parse(string json)
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var moves = JsonSerializer.Deserialize<Dictionary<string, MoveInfo>>(json, options) ?? new Dictionary<string, MoveInfo>();
        return new MoveBook(moves);
    }

    public static MoveBook Load(string path) => Parse(File.ReadAllText(path));
}

/// <summary>
/// KOF-style input callouts: each special or super started in a shot shows its command and name on the
/// attacker's side ("cmd1" left for 1P, "cmd2" right) for a moment, never overlapping on one side.
/// </summary>
public static class Callouts
{
    public const double Hold = 1.1;
    public const double MinRead = 0.5;

    public static IReadOnlyList<TimedCaption> For(IEnumerable<(int Frame, FightEvent Event)> events, MoveBook book,
        int inFrame, double seconds, double start, double fps, string players)
    {
        var list = new List<TimedCaption>();
        var free = new[] { double.NegativeInfinity, double.NegativeInfinity };
        int end = inFrame + (int)Math.Round(seconds * fps);
        foreach (var (frame, e) in events.OrderBy(e => e.Frame))
        {
            if (e.Type != "MoveStart" || frame < inFrame || frame >= end || e.Player is < 0 or > 1) continue;
            if ((players == "p1" && e.Player != 0) || (players == "p2" && e.Player != 1)) continue;
            var info = book.Get(e.MoveId);
            if (info == null || info.Kind is not ("Special" or "Super")) continue;
            double t = (frame - inFrame) / fps;
            double hold = Math.Min(Hold, seconds - t);
            if (t < free[e.Player] || hold < MinRead) continue;
            list.Add(new TimedCaption(new Caption(0, 0, e.Player == 0 ? "cmd1" : "cmd2", info.Input, info.Name), start + t, hold));
            free[e.Player] = t + hold;
        }
        return list;
    }
}
