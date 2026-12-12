namespace MusicSynth.Score;

/// <summary>Melodic voices (monophonic winds and bowed strings, or plucked strings).</summary>
public enum Voice { Suona, Dizi, Erhu, Pipa, Bass }

/// <summary>京剧武场 percussion: 堂鼓 (and a deeper one), 板鼓, 大锣, 小锣, 铙钹 (open / damped), 梆子.</summary>
public enum Drum { Tanggu, TangguLow, Bangu, Daluo, Xiaoluo, Nao, NaoMute, Bangzi }

/// <summary>A run of bars: each voice's 简谱 and each drum's grid must cover exactly <see cref="Bars"/> bars.</summary>
public sealed record Section(
    string Name,
    int Bars,
    IReadOnlyDictionary<Voice, string> Parts,
    IReadOnlyDictionary<Drum, string> Drums);

/// <param name="Id">Resource name in the game (Resources/Music/&lt;Id&gt;).</param>
/// <param name="KeyHz">Frequency of "1".</param>
/// <param name="Loop">Rendered as a seamless loop; otherwise a one-shot with a tail.</param>
public sealed record Song(
    string Id,
    string Title,
    double Bpm,
    double KeyHz,
    IReadOnlyList<Section> Sections,
    bool Loop,
    int BeatsPerBar = 4,
    double TailSeconds = 3.5)
{
    public double BeatSeconds => 60.0 / Bpm;
    public int TotalBars => Sections.Sum(s => s.Bars);
    public double LengthSeconds => TotalBars * BeatsPerBar * BeatSeconds;
}

public static class SongValidator
{
    /// <summary>Everything wrong with a song's notation (empty when it renders as written).</summary>
    public static IReadOnlyList<string> Problems(Song song)
    {
        var problems = new List<string>();
        foreach (var section in song.Sections)
        {
            int beats = section.Bars * song.BeatsPerBar;
            foreach (var (voice, text) in section.Parts)
            {
                try
                {
                    double got = Jianpu.Parse(text, song.BeatsPerBar).Beats;
                    if (Math.Abs(got - beats) > 1e-9) problems.Add($"{song.Id}/{section.Name}/{voice}: {got} beats, expected {beats}");
                }
                catch (FormatException e)
                {
                    problems.Add($"{song.Id}/{section.Name}/{voice}: {e.Message}");
                }
            }
            foreach (var (drum, grid) in section.Drums)
            {
                try
                {
                    Pattern.Parse(grid, beats);
                }
                catch (FormatException e)
                {
                    problems.Add($"{song.Id}/{section.Name}/{drum}: {e.Message}");
                }
            }
        }
        return problems;
    }
}
