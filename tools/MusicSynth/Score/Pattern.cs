namespace MusicSynth.Score;

public sealed record Hit(double Beat, double Velocity);

/// <summary>
/// Drum grids in sixteenth steps: <c>X</c> accent, <c>x</c> normal, <c>o</c> ghost, <c>r</c> two quick
/// strokes (a 32nd roll), <c>.</c> nothing. Spaces and <c>|</c> are ignored; a short grid repeats.
/// </summary>
public static class Pattern
{
    public const int StepsPerBeat = 4;
    public const int StepsPerBar = 16;

    public static IReadOnlyList<Hit> Parse(string text, int totalBeats)
    {
        var steps = text.Where(c => c != ' ' && c != '|').ToArray();
        int total = totalBeats * StepsPerBeat;
        if (steps.Length == 0) return Array.Empty<Hit>();
        if (total % steps.Length != 0)
            throw new FormatException($"A {steps.Length}-step grid does not tile {totalBeats} beats");
        const double step = 1.0 / StepsPerBeat;
        var hits = new List<Hit>();
        for (int s = 0; s < total; s++)
        {
            double beat = s * step;
            switch (steps[s % steps.Length])
            {
                case '.': break;
                case 'X': hits.Add(new Hit(beat, 1.0)); break;
                case 'x': hits.Add(new Hit(beat, 0.7)); break;
                case 'o': hits.Add(new Hit(beat, 0.4)); break;
                case 'r':
                    hits.Add(new Hit(beat, 0.55));
                    hits.Add(new Hit(beat + step / 2, 0.5));
                    break;
                default: throw new FormatException($"Unknown drum step '{steps[s % steps.Length]}'");
            }
        }
        return hits;
    }

    public static string Rest(int bars) => new string('.', bars * StepsPerBar);

    public static string Bars(int count, string bar) => string.Concat(Enumerable.Repeat(bar, count));
}
