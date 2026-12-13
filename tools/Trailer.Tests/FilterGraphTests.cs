using NUnit.Framework;
using Trailer.Edl;
using Trailer.Render;

namespace Trailer.Tests;

public class FilterGraphTests
{
    private static (IReadOnlyList<string> Args, string Graph) Build()
    {
        var timeline = Timeline.Of(Fixtures.Cut());
        var media = new CutMedia(
            Shots: new[] { "out/still0.mp4", "out/card_title.png", "raw/f1.mp4" },
            Captions: new[] { "out/cap0.png" },
            Labels: new[] { "out/label_ai.png", "out/label_live.png" },
            Music: "m.wav",
            Sfx: "out/sfx.wav");
        var args = FilterGraph.Arguments(timeline, media, "out/trailer.mp4");
        return (args, args[args.ToList().IndexOf("-filter_complex") + 1]);
    }

    [Test]
    public void OneInputPerLayer_PlusMusicAndSound()
    {
        var (args, _) = Build();
        Assert.That(args.Count(a => a == "-i"), Is.EqualTo(3 + 1 + 2 + 2));
    }

    [Test]
    public void Footage_SeeksToItsInPoint()
    {
        var list = Build().Args.ToList();
        int i = list.IndexOf("raw/f1.mp4");
        Assert.That(list.GetRange(i - 5, 5), Is.EqualTo(new[] { "-ss", "1.666667", "-t", "2.000000", "-i" }));
    }

    [Test]
    public void Images_Loop()
    {
        var list = Build().Args.ToList();
        int i = list.IndexOf("out/cap0.png");
        Assert.That(list.GetRange(i - 7, 7), Is.EqualTo(new[] { "-loop", "1", "-framerate", "60", "-t", "1.500000", "-i" }));
    }

    [Test]
    public void EveryLayerIsOverlaidOnABlackCanvas()
    {
        var graph = Build().Graph;
        StringAssert.Contains("color=c=black:s=1920x1080:r=60:d=5.000000", graph);
        Assert.That(graph.Split("overlay=").Length - 1, Is.EqualTo(3 + 1 + 2));
    }

    [Test]
    public void DissolvingShot_FadesInOverTheLastOne()
    {
        var graph = Build().Graph;
        StringAssert.Contains("fade=t=in:st=0:d=0.250000:alpha=1", graph);
        StringAssert.Contains("setpts=PTS-STARTPTS+2.000000/TB", graph);
    }

    [Test]
    public void SoundIsMusicPlusGameSound_AndBothAreMapped()
    {
        var (args, graph) = Build();
        StringAssert.Contains("amix=inputs=2", graph);
        Assert.That(args.ToList().IndexOf("[v]"), Is.GreaterThan(0));
        Assert.That(args.ToList().IndexOf("[a]"), Is.GreaterThan(0));
        Assert.That(args[^1], Is.EqualTo("out/trailer.mp4"));
    }
}
