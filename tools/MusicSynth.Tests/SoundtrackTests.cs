using MusicSynth.Score;
using MusicSynth.Songs;
using NUnit.Framework;

namespace MusicSynth.Tests;

public class SoundtrackTests
{
    private static IEnumerable<Song> Songs => Soundtrack.All;

    [TestCaseSource(nameof(Songs))]
    public void EveryPartAndGridFitsItsSection(Song song) =>
        Assert.That(SongValidator.Problems(song), Is.Empty);

    [Test]
    public void IdsMatchTheGame() =>
        Assert.That(Soundtrack.All.Select(s => s.Id), Is.EquivalentTo(new[] { "juyi", "titian", "jingyang", "victory" }));

    [TestCaseSource(nameof(Songs))]
    public void LoopsAreAboutAMinute_StingsAreShort(Song song)
    {
        if (song.Loop) Assert.That(song.LengthSeconds, Is.InRange(40.0, 75.0));
        else Assert.That(song.LengthSeconds + song.TailSeconds, Is.LessThan(12.0));
    }

    /// <summary>
    /// Web builds re-encode music as AAC, which can smear the first samples of a loop: every loop
    /// ends with a silent last half beat for the tuned voices so the seam lands in a breath.
    /// </summary>
    [TestCaseSource(nameof(Songs))]
    public void LoopsBreatheBeforeTheSeam(Song song)
    {
        if (!song.Loop) return;
        var last = song.Sections[^1];
        double end = last.Bars * song.BeatsPerBar;
        foreach (var (voice, text) in last.Parts)
        {
            var sounding = Jianpu.Parse(text, song.BeatsPerBar).Notes.Where(n => !n.Rest);
            Assert.That(sounding.All(n => n.Beat + n.Beats <= end - 0.5 + 1e-9), $"{song.Id}/{voice} rings into the seam");
        }
    }
}
