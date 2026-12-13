using NUnit.Framework;
using Trailer.Audio;

namespace Trailer.Tests;

/// <summary>The rebuilt sound must match what the game plays (HitFeelDirector + ProceduralSfx).</summary>
public class SfxMapTests
{
    private static FightEvent E(string type, string strength = "Light", bool counter = false) => new(type, 0, strength, counter);

    [Test]
    public void Hits_ByStrength_WithACounterTing()
    {
        Assert.That(SfxMap.For(E("Hit")), Is.EqualTo(new[] { new Play(Sfx.HitLight, 1, 0.06) }));
        Assert.That(SfxMap.For(E("Hit", "Super")), Is.EqualTo(new[] { new Play(Sfx.HitSuper, 1, 0.06) }));
        Assert.That(SfxMap.For(E("Hit", "Medium", counter: true)),
            Is.EqualTo(new[] { new Play(Sfx.HitMedium, 1, 0.06), new Play(Sfx.Block, 0.5, 0) }));
    }

    [Test]
    public void OtherEvents()
    {
        Assert.That(SfxMap.For(E("Block")), Is.EqualTo(new[] { new Play(Sfx.Block, 0.8, 0.06) }));
        Assert.That(SfxMap.For(E("SuperFreeze")), Is.EqualTo(new[] { new Play(Sfx.Gong, 0.9, 0) }));
        Assert.That(SfxMap.For(E("KO")), Is.EqualTo(new[] { new Play(Sfx.Ko, 1, 0) }));
        Assert.That(SfxMap.For(E("GroundBounce")), Is.EqualTo(new[] { new Play(Sfx.Thud, 1, 0), new Play(Sfx.HitHeavy, 0.5, 0.06) }));
        Assert.That(SfxMap.For(E("MoveStart", "Heavy")), Is.EqualTo(new[] { new Play(Sfx.Whoosh, 0.6, 0.12) }));
        Assert.That(SfxMap.For(E("MoveStart")), Is.Empty);
        Assert.That(SfxMap.For(E("Jump")), Is.Empty);
    }

    [Test]
    public void Layers_RecordedWithSynthUnderneath()
    {
        var heavy = SfxMap.Layers(Sfx.HitHeavy);
        Assert.That(heavy.Recorded, Is.EqualTo(new[] { ("hit_heavy", 1.0), ("body_heavy", 0.6) }));
        Assert.That(heavy.Synth, Is.EqualTo(0.5));
        Assert.That(SfxMap.Layers(Sfx.Whoosh).Recorded, Is.Empty);
        Assert.That(SfxMap.Layers(Sfx.Whoosh).Synth, Is.EqualTo(1.0));
    }
}

public class SfxTrackTests
{
    private const int Rate = 1000;

    [Test]
    public void Events_ArePlacedOnTheTimeline_InsideTheShotOnly()
    {
        var events = new[] { (90, new FightEvent("KO", 0, "Light", false)), (130, new FightEvent("KO", 0, "Light", false)), (250, new FightEvent("KO", 0, "Light", false)) };
        var placed = SfxTrack.Place(events, inFrame: 100, seconds: 2.0, start: 3.0, fps: 60);
        Assert.That(placed.Select(p => p.Seconds), Is.EqualTo(new[] { 3.5 }));
        Assert.That(placed[0].Play.Sound, Is.EqualTo(Sfx.Ko));
    }

    [Test]
    public void Mix_AddsEachLayerAtItsVolume()
    {
        var bank = new Dictionary<string, float[][]>
        {
            ["rec:hit_heavy"] = new[] { new[] { 1f } },
            ["rec:body_heavy"] = new[] { new[] { 1f } },
            ["synth:HitHeavy"] = new[] { new[] { 1f } },
            ["synth:Whoosh"] = new[] { new[] { 1f, 0.5f } },
        };
        var placed = new[] { new Placement(0.5, new Play(Sfx.Whoosh, 0.9, 0)), new Placement(0.2, new Play(Sfx.HitHeavy, 1, 0)) };
        var track = SfxTrack.Mix(placed, bank, lengthSeconds: 1.0, rate: Rate, seed: 1);
        Assert.That(track, Has.Length.EqualTo(Rate));
        Assert.That(track[500], Is.EqualTo(0.9f).Within(1e-6));
        Assert.That(track[501], Is.EqualTo(0.45f).Within(1e-6));
        Assert.That(track[200], Is.EqualTo(2.1f).Within(1e-6));
    }

    [Test]
    public void Mix_PitchShiftsByResampling()
    {
        var bank = new Dictionary<string, float[][]> { ["synth:Whoosh"] = new[] { Enumerable.Range(0, 100).Select(i => (float)i).ToArray() } };
        var track = SfxTrack.Mix(new[] { new Placement(0, new Play(Sfx.Whoosh, 1, 0)) }, bank, 0.2, Rate, 1, pitchOverride: 2.0);
        Assert.That(track[10], Is.EqualTo(20f).Within(1e-4), "twice the pitch reads the clip twice as fast");
        Assert.That(track[60], Is.EqualTo(0f), "and ends in half the time");
    }

    [Test]
    public void TakeLog_ReadsFramesAndEvents()
    {
        var lines = new[]
        {
            """{"f":0,"sim":5,"ev":[]}""",
            """{"f":1,"sim":6,"ev":[{"t":"Hit","p":1,"s":"Heavy","c":true,"d":900,"n":2,"m":"wusong.5H"}]}""",
        };
        var log = TakeLog.Parse(lines);
        Assert.That(log, Has.Count.EqualTo(1));
        Assert.That(log[0], Is.EqualTo((1, new FightEvent("Hit", 1, "Heavy", true, "wusong.5H"))));
    }
}
