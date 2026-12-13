using NUnit.Framework;
using Trailer.Audio;
using Trailer.Edl;

namespace Trailer.Tests;

/// <summary>KOF-style input callouts: a special or super starting in a shot pops up its command and name.</summary>
public class CalloutTests
{
    private static readonly MoveBook Book = MoveBook.Parse("""
        {
          "wusong.236H": { "name": "醉步冲拳", "input": "↓↘→+重", "kind": "Special" },
          "wusong.super": { "name": "景阳冈打虎", "input": "↓↘→↓↘→+重", "kind": "Super" },
          "wusong.5L": { "name": "冲拳", "input": "轻", "kind": "Normal" },
          "likui.236L": { "name": "黑旋风", "input": "↓↘→+轻", "kind": "Special" }
        }
        """);

    private static (int, FightEvent) Start(int frame, int player, string move) => (frame, new FightEvent("MoveStart", player, "Light", false, move));

    [Test]
    public void Book_ReadsNamesInputsAndKinds()
    {
        Assert.That(Book.Get("wusong.super"), Is.EqualTo(new MoveInfo("景阳冈打虎", "↓↘→↓↘→+重", "Super")));
        Assert.That(Book.Get("nobody.5L"), Is.Null);
    }

    [Test]
    public void SpecialsAndSupers_BecomeCallouts_OnTheirSide()
    {
        var events = new[] { Start(110, 0, "wusong.236H"), Start(130, 0, "wusong.5L"), Start(170, 1, "likui.236L") };
        var callouts = Callouts.For(events, Book, inFrame: 100, seconds: 4, start: 10, fps: 60, players: "both");
        Assert.That(callouts.Select(c => (c.Caption.Style, c.Caption.Text, c.Caption.Sub)), Is.EqualTo(new[]
        {
            ("cmd1", "↓↘→+重", "醉步冲拳"),
            ("cmd2", "↓↘→+轻", "黑旋风"),
        }));
        Assert.That(callouts[0].Start, Is.EqualTo(10 + 10 / 60.0).Within(1e-9));
        Assert.That(callouts[0].Seconds, Is.EqualTo(Callouts.Hold));
    }

    [Test]
    public void OnlyTheChosenPlayer_AndNothingOutsideTheShot()
    {
        var events = new[] { Start(50, 0, "wusong.236H"), Start(120, 1, "likui.236L"), Start(150, 0, "wusong.super") };
        var callouts = Callouts.For(events, Book, 100, 2, 0, 60, players: "p1");
        Assert.That(callouts.Select(c => c.Caption.Sub), Is.EqualTo(new[] { "景阳冈打虎" }));
    }

    [Test]
    public void CalloutsOnOneSide_DoNotOverlap_AndEndWithTheShot()
    {
        var events = new[] { Start(100, 0, "wusong.236H"), Start(110, 0, "wusong.236H"), Start(190, 0, "wusong.236H") };
        var callouts = Callouts.For(events, Book, 100, 2, 0, 60, "p1");
        Assert.That(callouts, Has.Count.EqualTo(2));
        Assert.That(callouts[1].Start + callouts[1].Seconds, Is.EqualTo(2.0).Within(1e-9), "clipped to the shot");
    }

    [Test]
    public void ACalloutTooShortToRead_IsDropped()
    {
        var callouts = Callouts.For(new[] { Start(215, 0, "wusong.236H") }, Book, 100, 2, 0, 60, "p1");
        Assert.That(callouts, Is.Empty);
    }

    [Test]
    public void ShotsCanAskForCallouts() =>
        Assert.That(EdlFile.Parse(Fixtures.Json.Replace("\"in\": 100,", "\"in\": 100, \"callouts\": \"p1\",")).Shots[2].Callouts, Is.EqualTo("p1"));
}
