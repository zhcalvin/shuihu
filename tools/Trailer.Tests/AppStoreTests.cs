using NUnit.Framework;
using Trailer.Edl;
using Trailer.Render;

namespace Trailer.Tests;

/// <summary>
/// App Store app previews: 15–30 s of game footage only, at most 30 fps, H.264 High up to level 4.0 at
/// 10–12 Mbps, stereo AAC 256 kbps; 1920×886 for iPhones (Duo too), 1600×1200 for iPads.
/// </summary>
public class AppStoreTests
{
    /// <summary>120 BPM: 15 s of footage from two takes, rendered for iPhone and iPad.</summary>
    private const string Json = """
    {
      "bpm": 120, "fps": 60, "outFps": 30, "encoding": "appstore",
      "music": "m.wav", "raw": "raw", "out": "out",
      "images": {},
      "renditions": [
        { "raw": "raw_iphone", "file": "preview-iphone.mp4", "width": 1920, "height": 886 },
        { "raw": "raw_ipad", "file": "preview-ipad.mp4", "width": 1600, "height": 1200 }
      ],
      "shots": [
        { "at": 0, "beats": 14, "take": "s1", "in": 300 },
        { "at": 14, "beats": 16, "take": "s2", "in": 600 }
      ],
      "captions": []
    }
    """;

    private static Cut Preview() => EdlFile.Parse(Json);

    [Test]
    public void Defaults_AreTheBilibiliUpload()
    {
        var cut = Fixtures.Cut();
        Assert.That((cut.Width, cut.Height, cut.OutputFps, cut.Encoding, cut.File), Is.EqualTo((1920, 1080, 60.0, "upload", "shuihu-trailer.mp4")));
        Assert.That(cut.Versions(), Is.EqualTo(new[] { cut }));
    }

    [Test]
    public void Renditions_BecomeOneVersionEach_WithTheirOwnTakesAndSize()
    {
        var versions = Preview().Versions();
        Assert.That(versions.Select(v => (v.Raw, v.File, v.Width, v.Height)), Is.EqualTo(new[]
        {
            ("raw_iphone", "preview-iphone.mp4", 1920, 886),
            ("raw_ipad", "preview-ipad.mp4", 1600, 1200),
        }));
        Assert.That(versions.All(v => v.OutputFps == 30 && v.Encoding == "appstore" && v.Renditions == null), Is.True);
    }

    [Test]
    public void ValidPreview_HasNoProblems() => Assert.That(EdlValidator.Problems(Preview()), Is.Empty);

    [Test]
    public void Preview_MustBe15To30Seconds()
    {
        var cut = Preview();
        var tooShort = cut with { Shots = new[] { cut.Shots[0] } };
        var tooLong = cut with { Shots = new[] { cut.Shots[0], cut.Shots[1] with { Beats = 50 } } };
        Assert.That(EdlValidator.Problems(tooShort), Has.Some.Contains("15 to 30 seconds"));
        Assert.That(EdlValidator.Problems(tooLong), Has.Some.Contains("15 to 30 seconds"));
    }

    [Test]
    public void Preview_IsGameFootageOnly_AtMost30Fps()
    {
        var cut = Preview() with { OutFps = 60 };
        var withCard = cut with { Shots = new[] { cut.Shots[0], new Shot(14, 16, Card: "title") } };
        Assert.That(EdlValidator.Problems(cut), Has.Some.Contains("at most 30 fps"));
        Assert.That(EdlValidator.Problems(withCard), Has.Some.Contains("shot 2: an app preview shows only game footage"));
    }

    [Test]
    public void OddSizesAndUnknownEncodings_AreProblems()
    {
        var cut = Fixtures.Cut();
        Assert.That(EdlValidator.Problems(cut with { Height = 885 }), Has.Some.Contains("even"));
        Assert.That(EdlValidator.Problems(cut with { Encoding = "gif" }), Has.Some.Contains("unknown encoding 'gif'"));
    }

    [Test]
    public void Graph_UsesTheOutputSizeAndRate_AndAppStoreEncoding()
    {
        var cut = Preview().Versions()[1];
        var timeline = Timeline.Of(cut);
        var media = new CutMedia(new[] { "raw_ipad/s1.mp4", "raw_ipad/s2.mp4" }, Array.Empty<string>(), Array.Empty<string>(), "m.wav", "sfx.wav");
        var args = FilterGraph.Arguments(timeline, media, "out/preview-ipad.mp4", OutputFormat.Of(cut)).ToList();
        string graph = args[args.IndexOf("-filter_complex") + 1];
        StringAssert.Contains("color=c=black:s=1600x1200:r=30:", graph);
        StringAssert.Contains("fps=30,scale=1600:1200", graph);
        Assert.That(args.GetRange(args.IndexOf("raw_ipad/s1.mp4") - 5, 2), Is.EqualTo(new[] { "-ss", "5.000000" }), "in points count source frames (60 fps)");
        foreach (var (flag, value) in new[] { ("-profile:v", "high"), ("-level:v", "4.0"), ("-b:v", "11M"), ("-maxrate", "12M"), ("-r", "30"), ("-b:a", "256k"), ("-ac", "2"), ("-ar", "48000") })
            Assert.That(args[args.IndexOf(flag) + 1], Is.EqualTo(value), flag);
    }

    [Test]
    public void UploadFormat_KeepsTheTrailerEncoding()
    {
        var format = OutputFormat.Of(Fixtures.Cut());
        Assert.That(format, Is.EqualTo(new OutputFormat(1920, 1080, 60, AppStore: false)));
    }
}
