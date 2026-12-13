namespace Trailer.Edl;

/// <summary>A shot in seconds. It shows from <see cref="Start"/> for <see cref="Seconds"/>, fading in over
/// <see cref="FadeIn"/>; its source runs <see cref="SourceSeconds"/> (longer when the next shot dissolves over it).</summary>
public sealed record TimedShot(Shot Shot, double Start, double Seconds, double FadeIn, double SourceSeconds);

public sealed record TimedCaption(Caption Caption, double Start, double Seconds);

/// <summary>A run of shots sharing a label.</summary>
public sealed record Span(string Label, double Start, double End);

public sealed record Timeline(IReadOnlyList<TimedShot> Shots, IReadOnlyList<TimedCaption> Captions, IReadOnlyList<Span> Labels, double Length, double Fps)
{
    public static Timeline Of(Cut cut)
    {
        double b = cut.BeatSeconds;
        var shots = cut.Shots.Select((s, i) =>
        {
            double next = i + 1 < cut.Shots.Count ? cut.Shots[i + 1].Dissolve * b : 0;
            return new TimedShot(s, s.At * b, s.Beats * b, s.Dissolve * b, s.Beats * b + next);
        }).ToList();
        var captions = cut.Captions.Select(c => new TimedCaption(c, c.At * b, c.Beats * b)).ToList();
        double length = shots.Count == 0 ? 0 : shots[^1].Start + shots[^1].Seconds;
        return new Timeline(shots, captions, LabelSpans(shots), length, cut.Fps);
    }

    private static List<Span> LabelSpans(IReadOnlyList<TimedShot> shots)
    {
        var spans = new List<Span>();
        foreach (var s in shots)
        {
            string? label = s.Shot.Label;
            if (label == null) continue;
            var last = spans.Count > 0 ? spans[^1] : null;
            if (last != null && last.Label == label && Math.Abs(last.End - s.Start) < 1e-9)
                spans[^1] = last with { End = s.Start + s.Seconds };
            else
                spans.Add(new Span(label, s.Start, s.Start + s.Seconds));
        }
        return spans;
    }
}
