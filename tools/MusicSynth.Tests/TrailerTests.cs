using MusicSynth.Score;
using MusicSynth.Songs;
using NUnit.Framework;

namespace MusicSynth.Tests;

/// <summary>The promo video's music: a one-shot cue whose sections are the video's acts.</summary>
public class TrailerTests
{
    [Test]
    public void FitsItsSections() => Assert.That(SongValidator.Problems(Trailer.Song), Is.Empty);

    [Test]
    public void IsNotPartOfTheGame() =>
        Assert.That(Soundtrack.All.Select(s => s.Id), Does.Not.Contain(Trailer.Song.Id));

    [Test]
    public void IsAOneShotOfAboutAMinute()
    {
        Assert.That(Trailer.Song.Loop, Is.False);
        Assert.That(Trailer.Song.LengthSeconds + Trailer.Song.TailSeconds, Is.InRange(55.0, 80.0));
    }

    [Test]
    public void AppPreviewCue_FitsTheAppStoresFifteenToThirtySeconds()
    {
        var song = Trailer.Preview;
        Assert.That(SongValidator.Problems(song), Is.Empty);
        Assert.That(song.Loop, Is.False);
        Assert.That(Soundtrack.All.Select(s => s.Id), Does.Not.Contain(song.Id));
        Assert.That(song.LengthSeconds, Is.InRange(15.0, 28.0));
        Assert.That(song.Sections.Select(s => s.Name), Is.EqualTo(new[] { "open", "climax", "finale" }));
    }

    [Test]
    public void CuesStartEachSection_InOrder()
    {
        var cues = Trailer.Cues(Trailer.Song);
        Assert.That(cues.Select(c => c.Name), Is.EqualTo(Trailer.Song.Sections.Select(s => s.Name)));
        Assert.That(cues[0].Seconds, Is.EqualTo(0.0));
        double bar = Trailer.Song.BeatsPerBar * Trailer.Song.BeatSeconds;
        for (int i = 1; i < cues.Count; i++)
            Assert.That(cues[i].Seconds, Is.EqualTo(cues[i - 1].Seconds + Trailer.Song.Sections[i - 1].Bars * bar).Within(1e-9));
    }

    [Test]
    public void CuesJson_ListsSecondsBarLengthAndEnd()
    {
        string json = Trailer.CuesJson(Trailer.Song);
        StringAssert.Contains("\"bpm\": 152", json);
        StringAssert.Contains("\"name\": \"open\"", json);
        StringAssert.Contains("\"name\": \"details\"", json);
        StringAssert.Contains($"\"end\": {Trailer.Song.LengthSeconds.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)}", json);
    }
}
