using NUnit.Framework;
using Trailer.Edl;

namespace Trailer.Tests;

public class TimelineTests
{
    [Test]
    public void ShotsBecomeSeconds()
    {
        var t = Timeline.Of(Fixtures.Cut());
        Assert.That(t.Shots.Select(s => s.Start), Is.EqualTo(new[] { 0.0, 2.0, 3.0 }));
        Assert.That(t.Shots.Select(s => s.Seconds), Is.EqualTo(new[] { 2.0, 1.0, 2.0 }));
        Assert.That(t.Length, Is.EqualTo(5.0));
    }

    [Test]
    public void ShotUnderADissolve_RunsLongerUnderTheNextShot()
    {
        var t = Timeline.Of(Fixtures.Cut());
        Assert.That(t.Shots[0].SourceSeconds, Is.EqualTo(2.25));
        Assert.That(t.Shots[1].FadeIn, Is.EqualTo(0.25));
        Assert.That(t.Shots[1].Start, Is.EqualTo(2.0), "fades in from its cut point while the last shot plays on");
    }

    [Test]
    public void LabelsSpanRunsOfShots()
    {
        var spans = Timeline.Of(Fixtures.Cut()).Labels;
        Assert.That(spans, Is.EqualTo(new[] { new Span("ai", 0.0, 2.0), new Span("live", 3.0, 5.0) }));
    }

    [Test]
    public void CaptionsBecomeSeconds()
    {
        var c = Timeline.Of(Fixtures.Cut()).Captions[0];
        Assert.That((c.Start, c.Seconds), Is.EqualTo((0.25, 1.5)));
    }
}
