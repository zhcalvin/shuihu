using Trailer.Edl;

namespace Trailer.Tests;

internal static class Fixtures
{
    /// <summary>120 BPM: a beat is half a second.</summary>
    public const string Json = """
    {
      "bpm": 120, "fps": 60,
      "music": "m.wav", "raw": "raw", "out": "out",
      "images": { "lake": "lake.png" },
      "shots": [
        { "at": 0, "beats": 4, "still": "lake", "move": { "from": [0.5, 0.5, 1.0], "to": [0.5, 0.4, 0.8] }, "fx": "mist", "label": "ai" },
        { "at": 4, "beats": 2, "card": "title", "dissolve": 0.5 },
        { "at": 6, "beats": 4, "take": "f1", "in": 100, "label": "live" }
      ],
      "captions": [ { "at": 0.5, "beats": 3, "style": "story", "text": "水泊梁山", "sub": "八百里" } ]
    }
    """;

    public static Cut Cut() => EdlFile.Parse(Json);
}
