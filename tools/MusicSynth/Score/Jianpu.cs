using System.Globalization;

namespace MusicSynth.Score;

[Flags]
public enum Mark
{
    None = 0,
    /// <summary>"/5": slide up into the note (唢呐 上滑音).</summary>
    Scoop = 1,
    /// <summary>"5\": fall off at the end (下滑音).</summary>
    Fall = 2,
    /// <summary>"5!": accented.</summary>
    Accent = 4,
    /// <summary>"5%": 轮指 tremolo (plucked voices).</summary>
    Tremolo = 8,
    /// <summary>"5*": 扫弦 strum (plucked voices).</summary>
    Strum = 16,
}

/// <summary>One note (or rest) of a part; times in beats from the start of the phrase.</summary>
public sealed record Note(double Beat, double Beats, int Semitone, bool Rest, Mark Marks, int? Grace);

public sealed record Phrase(IReadOnlyList<Note> Notes, double Beats);

/// <summary>
/// Parses 简谱 written as space-separated tokens:
/// <c>5</c> quarter, <c>5_</c> eighth, <c>5__</c> sixteenth, <c>5.</c> dotted, <c>-</c> holds the previous
/// note one more beat, <c>0</c> rest, <c>'</c>/<c>,</c> octave up/down, <c>#</c>/<c>b</c> accidentals,
/// <c>[1']5</c> grace note, plus the marks of <see cref="Mark"/> (marks and durations in any order).
/// When the text has <c>|</c> bar lines, every bar must add up to the meter.
/// </summary>
public static class Jianpu
{
    public static Phrase Parse(string text, int beatsPerBar = 4)
    {
        var notes = new List<Note>();
        if (!text.Contains('|')) beatsPerBar = 0; // loose notes: nothing to check
        double beat = 0, barStart = 0;
        int bar = 1;
        foreach (var token in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (token == "|")
            {
                if (beat > barStart) CheckBar(beat - barStart, bar++, beatsPerBar);
                barStart = beat;
                continue;
            }
            if (token == "-")
            {
                if (notes.Count == 0) throw new FormatException("'-' needs a note before it");
                var last = notes[^1];
                notes[^1] = last with { Beats = last.Beats + 1 };
                beat += 1;
                continue;
            }
            var note = ParseToken(token, beat);
            notes.Add(note);
            beat += note.Beats;
        }
        if (beat > barStart) CheckBar(beat - barStart, bar, beatsPerBar);
        return new Phrase(notes, beat);
    }

    private static void CheckBar(double length, int bar, int beatsPerBar)
    {
        if (beatsPerBar > 0 && Math.Abs(length - beatsPerBar) > 1e-9)
            throw new FormatException(string.Format(CultureInfo.InvariantCulture, "bar {0}: {1} beats, expected {2}", bar, length, beatsPerBar));
    }

    private static Note ParseToken(string token, double beat)
    {
        int i = 0;
        int? grace = null;
        if (token[0] == '[')
        {
            int close = token.IndexOf(']');
            if (close < 0) throw new FormatException($"Unclosed grace note in '{token}'");
            grace = ParsePitch(token[1..close], token, out _);
            i = close + 1;
        }
        var marks = Mark.None;
        if (i < token.Length && token[i] == '/')
        {
            marks |= Mark.Scoop;
            i++;
        }
        int semitone = ParsePitch(token[i..], token, out int used);
        i += used;
        bool rest = semitone == int.MinValue, dotted = false;
        double beats = 1;
        for (; i < token.Length; i++)
        {
            if (token[i] == '_') beats /= 2;
            else if (token[i] == '.' && !dotted) dotted = true;
            else marks |= SuffixMark(token[i], token);
        }
        if (dotted) beats *= 1.5;
        return new Note(beat, beats, rest ? 0 : semitone, rest, marks, grace);
    }

    /// <summary>Reads accidental, digit and octave marks; returns int.MinValue for a rest.</summary>
    private static int ParsePitch(string s, string token, out int used)
    {
        int i = 0, accidental = 0;
        if (i < s.Length && (s[i] == '#' || s[i] == 'b'))
        {
            accidental = s[i] == '#' ? 1 : -1;
            i++;
        }
        if (i >= s.Length || s[i] < '0' || s[i] > '7') throw new FormatException($"Bad note '{token}'");
        int degree = s[i++] - '0';
        int octave = 0;
        while (i < s.Length && (s[i] == '\'' || s[i] == ','))
        {
            octave += s[i] == '\'' ? 1 : -1;
            i++;
        }
        used = i;
        return degree == 0 ? int.MinValue : Pitch.Semitone(degree, octave, accidental);
    }

    private static Mark SuffixMark(char c, string token) => c switch
    {
        '\\' => Mark.Fall,
        '!' => Mark.Accent,
        '%' => Mark.Tremolo,
        '*' => Mark.Strum,
        _ => throw new FormatException($"Unknown mark '{c}' in '{token}'"),
    };
}
