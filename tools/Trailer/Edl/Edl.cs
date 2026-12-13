using System.Text.Json;
using System.Text.Json.Serialization;

namespace Trailer.Edl;

/// <summary>A slow camera move over a still: from / to are [centre x, centre y, visible width], all as fractions of the image.</summary>
public sealed record Move(double[] From, double[] To);

/// <summary>
/// One shot, timed in beats of the music. Exactly one source: a recorded take (from frame <see cref="In"/>),
/// a still (key into <see cref="Cut.Images"/>, with a <see cref="Move"/> and optional particle <see cref="Fx"/>),
/// or a text card. <see cref="Dissolve"/> beats fade it in over the previous shot; <see cref="Label"/> marks
/// footage ("live") or AI pictures ("ai") on screen. <see cref="Callouts"/> ("p1", "p2" or "both") pops up the
/// command of each special / super started in a take.
/// </summary>
public sealed record Shot(
    double At,
    double Beats,
    string? Take = null,
    int In = 0,
    string? Still = null,
    Move? Move = null,
    string? Fx = null,
    string? Card = null,
    string? Label = null,
    double Dissolve = 0,
    string? Callouts = null);

/// <summary>Text over the picture, timed in beats.</summary>
public sealed record Caption(double At, double Beats, string Style, string Text, string? Sub = null);

/// <summary>The video's cover: a frame of a take with the logo and three lines of text.</summary>
public sealed record Cover(string Take, int Frame, string Headline, string Url, string Note);

/// <summary>The whole edit (trailer.json). Paths are relative to the file.</summary>
public sealed record Cut(
    double Bpm,
    double Fps,
    string Music,
    string Raw,
    string Out,
    IReadOnlyDictionary<string, string> Images,
    IReadOnlyList<Shot> Shots,
    IReadOnlyList<Caption> Captions,
    Cover? Cover = null)
{
    public double BeatSeconds => 60.0 / Bpm;
}

public static class EdlFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static Cut Parse(string json) =>
        JsonSerializer.Deserialize<Cut>(json, Options) ?? throw new FormatException("empty edit");

    /// <summary>Loads the edit and makes its paths absolute.</summary>
    public static Cut Load(string path)
    {
        var cut = Parse(File.ReadAllText(path));
        string dir = Path.GetDirectoryName(Path.GetFullPath(path))!;
        string Abs(string p) => Path.GetFullPath(Path.Combine(dir, p));
        return cut with
        {
            Music = Abs(cut.Music),
            Raw = Abs(cut.Raw),
            Out = Abs(cut.Out),
            Images = cut.Images.ToDictionary(kv => kv.Key, kv => Abs(kv.Value)),
        };
    }
}
