namespace MusicSynth.Score;

/// <summary>Equal-tempered pitch helpers for 简谱: degrees 1..7 of a major scale on the key note.</summary>
public static class Pitch
{
    private static readonly int[] DegreeSemitones = { 0, 0, 2, 4, 5, 7, 9, 11 };
    private static readonly int[] Pentatonic = { 0, 2, 4, 7, 9 };
    private static readonly Dictionary<char, int> Letters = new()
    {
        ['C'] = -9, ['D'] = -7, ['E'] = -5, ['F'] = -4, ['G'] = -2, ['A'] = 0, ['B'] = 2,
    };

    /// <summary>Semitones above the key note ("1" in octave 0).</summary>
    public static int Semitone(int degree, int octave, int accidental)
    {
        if (degree < 1 || degree > 7) throw new ArgumentOutOfRangeException(nameof(degree));
        return DegreeSemitones[degree] + 12 * octave + accidental;
    }

    public static double Hz(double keyHz, double semitones) => keyHz * Math.Pow(2.0, semitones / 12.0);

    /// <summary>Frequency of a note name like "D4" (A4 = 440).</summary>
    public static double Key(string name)
    {
        if (name.Length != 2 || !Letters.TryGetValue(name[0], out int fromA) || !char.IsDigit(name[1]))
            throw new FormatException($"Bad key name '{name}'");
        int octave = name[1] - '0';
        return Hz(440.0, fromA + 12 * (octave - 4));
    }

    /// <summary>
    /// A 琵琶 扫弦 chord on a note: the note, a fifth (or a fourth when the fifth would leave the
    /// pentatonic scale) and the octave.
    /// </summary>
    public static int[] StrumIntervals(int semitone)
    {
        int fifth = ((semitone + 7) % 12 + 12) % 12;
        return new[] { 0, Array.IndexOf(Pentatonic, fifth) >= 0 ? 7 : 5, 12 };
    }
}
