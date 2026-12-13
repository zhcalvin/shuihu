namespace Trailer.Edl;

public static class EdlValidator
{
    public static readonly IReadOnlySet<string> Styles = new HashSet<string> { "story", "feature", "name", "info", "url", "big", "logo", "say", "cmd1", "cmd2" };
    public static readonly IReadOnlySet<string> Labels = new HashSet<string> { "live", "ai" };

    /// <summary>Everything wrong with the edit (empty when it can be rendered).</summary>
    public static IReadOnlyList<string> Problems(Cut cut)
    {
        var problems = new List<string>();
        double expected = 0;
        for (int i = 0; i < cut.Shots.Count; i++)
        {
            var s = cut.Shots[i];
            string name = $"shot {i + 1}";
            if (Math.Abs(s.At - expected) > 1e-9) problems.Add($"{name} starts at beat {s.At}, expected {expected}");
            expected = s.At + s.Beats;
            if (s.Beats <= 0) problems.Add($"{name} has no length");
            int sources = (s.Take != null ? 1 : 0) + (s.Still != null ? 1 : 0) + (s.Card != null ? 1 : 0);
            if (sources != 1) problems.Add($"{name} needs exactly one of take, still or card");
            if (s.Still != null && !cut.Images.ContainsKey(s.Still)) problems.Add($"{name}: unknown image '{s.Still}'");
            if (s.Still != null && (s.Move == null || s.Move.From.Length != 3 || s.Move.To.Length != 3))
                problems.Add($"{name}: a still needs a move (from/to = [x, y, width])");
            if (s.Dissolve < 0 || s.Dissolve > s.Beats || (i == 0 && s.Dissolve > 0))
                problems.Add($"{name}: dissolve must fit the shot and follow another shot");
            if (s.Label != null && !Labels.Contains(s.Label)) problems.Add($"{name}: unknown label '{s.Label}'");
            if (s.In < 0) problems.Add($"{name}: negative in point");
            if (s.Callouts != null && (s.Take == null || s.Callouts is not ("p1" or "p2" or "both")))
                problems.Add($"{name}: callouts must be p1, p2 or both, on a take");
        }
        foreach (var (c, i) in cut.Captions.Select((c, i) => (c, i)))
        {
            string name = $"caption {i + 1}";
            if (!Styles.Contains(c.Style)) problems.Add($"{name}: unknown style '{c.Style}'");
            if (c.At < 0 || c.Beats <= 0 || c.At + c.Beats > expected + 1e-9) problems.Add($"{name} runs past the end or has no length");
            if (string.IsNullOrWhiteSpace(c.Text)) problems.Add($"{name} has no text");
        }
        return problems;
    }
}
