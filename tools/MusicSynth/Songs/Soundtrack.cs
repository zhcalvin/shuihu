using MusicSynth.Score;

namespace MusicSynth.Songs;

/// <summary>The game's soundtrack, all original compositions in the style of 京剧武场 and northern folk bands.</summary>
public static class Soundtrack
{
    public static IReadOnlyList<Song> All => new[] { Juyi.Song, Titian.Song, Jingyang.Song, Victory.Song };
}

/// <summary>Shorthand for writing sections.</summary>
internal static class Write
{
    public static Dictionary<Voice, string> Parts(params (Voice Voice, string Text)[] parts) =>
        parts.ToDictionary(p => p.Voice, p => p.Text);

    public static Dictionary<Drum, string> Drums(params (Drum Drum, string Grid)[] grids) =>
        grids.ToDictionary(g => g.Drum, g => g.Grid);

    /// <summary>Bars of 简谱 joined into one line ("|" between bars).</summary>
    public static string Bars(params string[] bars) => "| " + string.Join(" | ", bars) + " |";

    public static string Repeat(int count, string bars) => string.Join(" ", Enumerable.Repeat(bars, count));
}
