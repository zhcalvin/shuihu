using System.Globalization;
using System.Text;
using MusicSynth.Score;
using static MusicSynth.Score.Pattern;
using static MusicSynth.Songs.Write;

namespace MusicSynth.Songs;

/// <summary>A section's start in the cue, for cutting the video to the music.</summary>
public sealed record Cue(string Name, int Bar, double Seconds);

/// <summary>
/// Music for the promo video (not shipped in the game): 152 BPM, 1 = C, 羽 mode, built from 替天行道.
/// It starts at full speed so the video can open on gameplay: open: the 急急风 roll; story: the battle
/// hook under the opening lines; title: 急急风 again under the logo; details: the 唢呐 / 笛子 call and
/// answer while the fighting system is explained; heroes: the hook with 笛子 for the six heroes;
/// climax: the build for the supers; finale: a broad 唢呐 tune and 大锣 for the end cards.
/// </summary>
public static class Trailer
{
    private static readonly Section Finale = new("finale", 6,
        Parts(
            (Voice.Suona, Bars("6' - - -", "5'_ 6'_ 1''_ 2''_ 3'' -", "2''_ 1''_ 6'_ 5'_ 6' -",
                "3'_ 5'_ 6'_ 1''_ 2'' -", "1''_ 6'_ 5'_ 3'_ 6' -", "6'! - - 0")),
            (Voice.Dizi, Bars("6' - - -", "5'_ 6'_ 1''_ 2''_ 3'' -", "2''_ 1''_ 6'_ 5'_ 6' -",
                "3'_ 5'_ 6'_ 1''_ 2'' -", "1''_ 6'_ 5'_ 3'_ 6' -", "6' - - 0")),
            (Voice.Erhu, Bars("6 - - -", "1' - - -", "6 - - -", "2' - - -", "3' - 5 -", "6 - - 0")),
            (Voice.Pipa, Bars("6,% - - -", "1% - - -", "6,% - - -", "2% - - -", "3% - - -", "6,* 0 0 0")),
            (Voice.Bass, Bars("6,, - - -", "1, - - -", "6,, - - -", "2, - - -", "3, - - -", "6,, 0 0 0"))),
        Drums(
            (Drum.Tanggu, Bars(5, "X...x...X...x.x.") + "X..............."),
            (Drum.Nao, Bars(5, "....X.......X...") + "X..............."),
            (Drum.Daluo, "X..............." + Rest(3) + "X......." + "X......." + "X...............")));

    public static readonly Song Song = new("trailer", "街头水浒 宣传片", 152, Pitch.Key("C4"),
        new[]
        {
            Titian.Intro with { Name = "open" },
            Titian.A("story", withDizi: false),
            Titian.Intro with { Name = "title" },
            Titian.B with { Name = "details" },
            Titian.A("heroes", withDizi: true),
            Titian.Build with { Name = "climax" },
            Finale,
        },
        Loop: false, TailSeconds: 4.0);

    /// <summary>
    /// The App Store app previews (15–30 s): the 急急风 roll, the build under the fights, and the finale's
    /// 大锣 — 16 bars, 25.3 s.
    /// </summary>
    public static readonly Song Preview = new("appstore-preview", "街头水浒 App 预览", 152, Pitch.Key("C4"),
        new[] { Titian.Intro with { Name = "open" }, Titian.Build with { Name = "climax" }, Finale },
        Loop: false, TailSeconds: 2.0);

    /// <summary>Where each section starts.</summary>
    public static IReadOnlyList<Cue> Cues(Song song)
    {
        var cues = new List<Cue>();
        int bar = 0;
        double barSeconds = song.BeatsPerBar * song.BeatSeconds;
        foreach (var s in song.Sections)
        {
            cues.Add(new Cue(s.Name, bar, bar * barSeconds));
            bar += s.Bars;
        }
        return cues;
    }

    /// <summary>The cues as JSON for the video editor.</summary>
    public static string CuesJson(Song song)
    {
        static string F(double x) => x.ToString("F4", CultureInfo.InvariantCulture);
        var sb = new StringBuilder();
        sb.Append("{\n  \"bpm\": ").Append(song.Bpm.ToString(CultureInfo.InvariantCulture))
          .Append(",\n  \"bar\": ").Append(F(song.BeatsPerBar * song.BeatSeconds))
          .Append(",\n  \"end\": ").Append(F(song.LengthSeconds))
          .Append(",\n  \"tail\": ").Append(F(song.TailSeconds))
          .Append(",\n  \"cues\": [\n");
        var cues = Cues(song);
        for (int i = 0; i < cues.Count; i++)
        {
            sb.Append("    { \"name\": \"").Append(cues[i].Name).Append("\", \"bar\": ").Append(cues[i].Bar)
              .Append(", \"seconds\": ").Append(F(cues[i].Seconds)).Append(" }").Append(i < cues.Count - 1 ? ",\n" : "\n");
        }
        return sb.Append("  ]\n}\n").ToString();
    }
}
