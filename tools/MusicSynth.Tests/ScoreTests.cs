using MusicSynth.Score;
using NUnit.Framework;

namespace MusicSynth.Tests;

public class PitchTests
{
    [TestCase(1, 0, 0, 0)]
    [TestCase(6, -1, 0, -3)]
    [TestCase(4, 0, 1, 6)]
    [TestCase(3, 1, 0, 16)]
    [TestCase(7, 0, -1, 10)]
    public void Semitone_FromDegreeOctaveAndAccidental(int degree, int octave, int accidental, int expected) =>
        Assert.That(Pitch.Semitone(degree, octave, accidental), Is.EqualTo(expected));

    [TestCase("A4", 440.0)]
    [TestCase("D4", 293.665)]
    [TestCase("C4", 261.626)]
    [TestCase("G4", 391.995)]
    [TestCase("A2", 110.0)]
    public void Key_NamesEqualTemperedFrequencies(string name, double hz) =>
        Assert.That(Pitch.Key(name), Is.EqualTo(hz).Within(0.01));

    [Test]
    public void Hz_IsEqualTemperament() =>
        Assert.That(Pitch.Hz(440.0, 12), Is.EqualTo(880.0).Within(1e-9));

    [TestCase(0, new[] { 0, 7, 12 })]
    [TestCase(4, new[] { 0, 5, 12 })] // mi + fifth = ti (not pentatonic): use the fourth
    [TestCase(9, new[] { 0, 7, 12 })]
    [TestCase(-3, new[] { 0, 7, 12 })]
    [TestCase(2, new[] { 0, 7, 12 })]
    public void Strum_StaysPentatonic(int semitone, int[] expected) =>
        Assert.That(Pitch.StrumIntervals(semitone), Is.EqualTo(expected));
}

public class JianpuTests
{
    [Test]
    public void Quarters_AreOneBeatEach()
    {
        var p = Jianpu.Parse("1 2 3 4");
        Assert.That(p.Beats, Is.EqualTo(4));
        Assert.That(p.Notes.Select(n => n.Beat), Is.EqualTo(new[] { 0.0, 1, 2, 3 }));
        Assert.That(p.Notes.Select(n => n.Semitone), Is.EqualTo(new[] { 0, 2, 4, 5 }));
    }

    [Test]
    public void Underscores_Dots_AndOctaveMarks()
    {
        var p = Jianpu.Parse("5. 6_ 1' 2'");
        Assert.That(p.Notes.Select(n => n.Beats), Is.EqualTo(new[] { 1.5, 0.5, 1, 1 }));
        Assert.That(p.Notes.Select(n => n.Semitone), Is.EqualTo(new[] { 7, 9, 12, 14 }));
    }

    [Test]
    public void Sixteenths_AndDottedEighths()
    {
        var p = Jianpu.Parse("6,__ 5_. 1''");
        Assert.That(p.Notes.Select(n => n.Beats), Is.EqualTo(new[] { 0.25, 0.75, 1 }));
        Assert.That(p.Notes.Select(n => n.Semitone), Is.EqualTo(new[] { -3, 7, 24 }));
    }

    [Test]
    public void Dash_ExtendsThePreviousNoteByABeat()
    {
        var p = Jianpu.Parse("3' - 2'_ 1'_ 0");
        Assert.That(p.Notes[0].Beats, Is.EqualTo(2));
        Assert.That(p.Notes[1].Beat, Is.EqualTo(2));
        Assert.That(p.Notes[3].Rest, Is.True);
        Assert.That(p.Beats, Is.EqualTo(4));
    }

    [Test]
    public void Accidentals()
    {
        var p = Jianpu.Parse("#4 b7");
        Assert.That(p.Notes.Select(n => n.Semitone), Is.EqualTo(new[] { 6, 10 }));
    }

    [Test]
    public void Marks_AreParsed()
    {
        var p = Jianpu.Parse(@"/5 5\ 5! 5% 5*");
        Assert.That(p.Notes.Select(n => n.Marks), Is.EqualTo(new[] { Mark.Scoop, Mark.Fall, Mark.Accent, Mark.Tremolo, Mark.Strum }));
    }

    [Test]
    public void GraceNote_IsKeptOnTheMainNote()
    {
        var p = Jianpu.Parse("[1'']6'_ 5'_");
        Assert.That(p.Notes[0].Grace, Is.EqualTo(24));
        Assert.That(p.Notes[0].Semitone, Is.EqualTo(21));
        Assert.That(p.Notes[0].Beats, Is.EqualTo(0.5));
        Assert.That(p.Notes[1].Grace, Is.Null);
    }

    [Test]
    public void Bars_MustAddUp()
    {
        var ex = Assert.Throws<FormatException>(() => Jianpu.Parse("| 1 2 3 | 4 |"));
        Assert.That(ex!.Message, Does.Contain("bar 1"));
        Assert.That(Jianpu.Parse("| 1 2 3 4 | 5 - - - |").Beats, Is.EqualTo(8));
    }

    [Test]
    public void LastBarIsCheckedWithoutAClosingBarLine() =>
        Assert.Throws<FormatException>(() => Jianpu.Parse("| 1 2 3 4 | 5 -"));

    [Test]
    public void DashWithoutANote_Throws() => Assert.Throws<FormatException>(() => Jianpu.Parse("- 1"));

    [TestCase("8")]
    [TestCase("5x")]
    [TestCase("[5")]
    public void BadTokens_Throw(string text) => Assert.Throws<FormatException>(() => Jianpu.Parse(text, 0));
}

public class PatternTests
{
    [Test]
    public void Steps_AreSixteenths()
    {
        var hits = Pattern.Parse("X...x...", 2);
        Assert.That(hits.Select(h => h.Beat), Is.EqualTo(new[] { 0.0, 1.0 }));
        Assert.That(hits.Select(h => h.Velocity), Is.EqualTo(new[] { 1.0, 0.7 }));
    }

    [Test]
    public void ShortPatterns_Tile()
    {
        var hits = Pattern.Parse("X...", 4);
        Assert.That(hits.Select(h => h.Beat), Is.EqualTo(new[] { 0.0, 1, 2, 3 }));
    }

    [Test]
    public void SpacesAndBarLines_AreIgnored() =>
        Assert.That(Pattern.Parse("X... ....|x... ....", 4).Count, Is.EqualTo(2));

    [Test]
    public void GhostsAndRolls()
    {
        var hits = Pattern.Parse("o.r.", 1);
        Assert.That(hits.Select(h => h.Beat), Is.EqualTo(new[] { 0.0, 0.5, 0.625 }));
        Assert.That(hits[0].Velocity, Is.EqualTo(0.4));
    }

    [Test]
    public void LengthMustTileTheSection() => Assert.Throws<FormatException>(() => Pattern.Parse("X..", 4));

    [Test]
    public void UnknownCharacters_Throw() => Assert.Throws<FormatException>(() => Pattern.Parse("X..?", 1));

    [Test]
    public void BarHelpers()
    {
        Assert.That(Pattern.Rest(2).Length, Is.EqualTo(32));
        Assert.That(Pattern.Bars(3, "X...............").Length, Is.EqualTo(48));
    }
}
