using NUnit.Framework;
using Trailer.Edl;

namespace Trailer.Tests;

public class EdlTests
{
    [Test]
    public void Parses_ShotsCaptionsAndPaths()
    {
        var cut = Fixtures.Cut();
        Assert.That(cut.Bpm, Is.EqualTo(120));
        Assert.That(cut.Shots, Has.Count.EqualTo(3));
        Assert.That(cut.Shots[0].Still, Is.EqualTo("lake"));
        Assert.That(cut.Shots[0].Move!.To, Is.EqualTo(new[] { 0.5, 0.4, 0.8 }));
        Assert.That(cut.Shots[2].Take, Is.EqualTo("f1"));
        Assert.That(cut.Shots[2].In, Is.EqualTo(100));
        Assert.That(cut.Captions[0].Sub, Is.EqualTo("八百里"));
        Assert.That(cut.Images["lake"], Is.EqualTo("lake.png"));
    }

    [Test]
    public void Cover_IsOptional()
    {
        Assert.That(Fixtures.Cut().Cover, Is.Null);
        var cut = EdlFile.Parse(Fixtures.Json.Replace("\"fps\": 60,", "\"fps\": 60, \"cover\": { \"take\": \"f5\", \"frame\": 2056, \"headline\": \"h\", \"url\": \"u\", \"note\": \"n\" },"));
        Assert.That(cut.Cover, Is.EqualTo(new Cover("f5", 2056, "h", "u", "n")));
    }

    [Test]
    public void ValidCut_HasNoProblems() => Assert.That(EdlValidator.Problems(Fixtures.Cut()), Is.Empty);

    [Test]
    public void Gap_IsAProblem()
    {
        var cut = Fixtures.Cut();
        cut = cut with { Shots = new[] { cut.Shots[0], cut.Shots[1] with { At = 5 }, cut.Shots[2] } };
        Assert.That(EdlValidator.Problems(cut), Has.Some.Contains("shot 2 starts at beat 5, expected 4"));
    }

    [Test]
    public void ShotNeedsExactlyOneSource()
    {
        var cut = Fixtures.Cut();
        var both = cut.Shots[0] with { Take = "f1" };
        var none = cut.Shots[0] with { Still = null };
        Assert.That(EdlValidator.Problems(cut with { Shots = new[] { both, cut.Shots[1], cut.Shots[2] } }), Has.Some.Contains("exactly one"));
        Assert.That(EdlValidator.Problems(cut with { Shots = new[] { none, cut.Shots[1], cut.Shots[2] } }), Has.Some.Contains("exactly one"));
    }

    [Test]
    public void UnknownImage_StyleOrLongCaption_AreProblems()
    {
        var cut = Fixtures.Cut();
        var bad = cut with
        {
            Shots = new[] { cut.Shots[0] with { Still = "sea" }, cut.Shots[1], cut.Shots[2] },
            Captions = new[] { cut.Captions[0] with { Style = "comic" }, cut.Captions[0] with { At = 9, Beats = 2 } },
        };
        var problems = EdlValidator.Problems(bad);
        Assert.That(problems, Has.Some.Contains("unknown image 'sea'"));
        Assert.That(problems, Has.Some.Contains("unknown style 'comic'"));
        Assert.That(problems, Has.Some.Contains("runs past the end"));
    }

    [Test]
    public void DissolveLongerThanTheShot_IsAProblem()
    {
        var cut = Fixtures.Cut();
        var bad = cut with { Shots = new[] { cut.Shots[0], cut.Shots[1] with { Dissolve = 3 }, cut.Shots[2] } };
        Assert.That(EdlValidator.Problems(bad), Has.Some.Contains("dissolve"));
    }

    [Test]
    public void StillNeedsAMove() =>
        Assert.That(EdlValidator.Problems(Fixtures.Cut() is var c ? c with { Shots = new[] { c.Shots[0] with { Move = null }, c.Shots[1], c.Shots[2] } } : null!),
            Has.Some.Contains("needs a move"));
}
