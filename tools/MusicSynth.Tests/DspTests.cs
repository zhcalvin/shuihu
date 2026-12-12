using MusicSynth.Dsp;
using MusicSynth.Instruments;
using MusicSynth.Render;
using MusicSynth.Score;
using NUnit.Framework;

namespace MusicSynth.Tests;

public class InstrumentTests
{
    private const int Sr = 44100;

    [TestCase("suona", 440.0)]
    [TestCase("suona", 880.0)]
    [TestCase("dizi", 660.0)]
    [TestCase("erhu", 330.0)]
    public void Winds_PlayInTune(string name, double hz)
    {
        var spec = name switch { "suona" => Winds.Suona, "dizi" => Winds.Dizi, _ => Winds.Erhu };
        var buffer = new float[Sr * 2];
        Winds.Render(buffer, Sr, spec, new[] { new VoiceNote(0.1, 1.2, hz, Mark.None, null, 0.8) }, seed: 1);
        // Before the vibrato starts.
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.2, 0.3), Is.EqualTo(hz).Within(hz * 0.004));
    }

    [Test]
    public void Winds_GlideToTheNextNote()
    {
        var buffer = new float[Sr * 2];
        var notes = new[]
        {
            new VoiceNote(0.1, 0.5, 440, Mark.None, null, 0.8),
            new VoiceNote(0.6, 0.6, 660, Mark.None, null, 0.8),
        };
        Winds.Render(buffer, Sr, Winds.Suona, notes, seed: 1);
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.2, 0.32), Is.EqualTo(440).Within(3));
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.7, 0.8), Is.EqualTo(660).Within(4));
    }

    [Test]
    public void Winds_GraceNoteComesFirst()
    {
        var buffer = new float[Sr * 2];
        Winds.Render(buffer, Sr, Winds.Dizi, new[] { new VoiceNote(0.1, 1.0, 660, Mark.None, 880, 0.8) }, seed: 1);
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.11, 0.14), Is.EqualTo(880).Within(10));
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.25, 0.3), Is.EqualTo(660).Within(4));
    }

    [TestCase(82.4)]
    [TestCase(110.0)]
    [TestCase(220.0)]
    [TestCase(440.0)]
    [TestCase(880.0)]
    [TestCase(1318.5)]
    public void Pluck_IsInTune(double hz)
    {
        var buffer = new float[Sr];
        Plucked.Pluck(buffer, Sr, Plucked.Pipa, 0.0, hz, 0.8, 0.8, new Random(1));
        Assert.That(Signal.EstimateHz(buffer, Sr, 0.05, 0.2), Is.EqualTo(hz).Within(hz * 0.003));
    }

    [Test]
    public void Pluck_Decays()
    {
        var buffer = new float[Sr * 2];
        Plucked.Pluck(buffer, Sr, Plucked.Pipa, 0.0, 330, 0.8, 1.5, new Random(1));
        Assert.That(Signal.Rms(buffer, Sr, 1.0, 1.4), Is.LessThan(Signal.Rms(buffer, Sr, 0.0, 0.2) * 0.5));
    }

    [Test]
    public void Tremolo_RepeatsThePluck()
    {
        var buffer = new float[Sr * 2];
        Plucked.Render(buffer, Sr, Plucked.Pipa, new[] { new VoiceNote(0.0, 1.0, 440, Mark.Tremolo, null, 0.8) }, seed: 1);
        // Still ringing at the end of the note: re-plucked, not a single decaying pluck.
        Assert.That(Signal.Rms(buffer, Sr, 0.8, 1.0), Is.GreaterThan(Signal.Rms(buffer, Sr, 0.0, 0.2) * 0.3));
    }

    [TestCase(Drum.Tanggu)]
    [TestCase(Drum.TangguLow)]
    [TestCase(Drum.Bangu)]
    [TestCase(Drum.Daluo)]
    [TestCase(Drum.Xiaoluo)]
    [TestCase(Drum.Nao)]
    [TestCase(Drum.NaoMute)]
    [TestCase(Drum.Bangzi)]
    public void Percussion_SoundsAndDecays(Drum drum)
    {
        var buffer = new float[Sr * 3];
        Percussion.Hit(buffer, Sr, drum, 0.0, 1.0, new Random(1));
        Assert.That(buffer.All(float.IsFinite));
        double start = Signal.Rms(buffer, Sr, 0.0, 0.05);
        Assert.That(start, Is.GreaterThan(0.01));
        Assert.That(Signal.Rms(buffer, Sr, 2.5, 3.0), Is.LessThan(start * 0.05));
    }

    [Test]
    public void BigGong_FallsInPitch_SmallGongRises()
    {
        var big = new float[Sr * 3];
        Percussion.Hit(big, Sr, Drum.Daluo, 0.0, 1.0, new Random(1));
        var small = new float[Sr * 2];
        Percussion.Hit(small, Sr, Drum.Xiaoluo, 0.0, 1.0, new Random(1));
        Assert.That(Signal.PeakHz(big, Sr, 0.8, 1.2, 150, 260), Is.LessThan(Signal.PeakHz(big, Sr, 0.0, 0.15, 150, 260) - 5));
        Assert.That(Signal.PeakHz(small, Sr, 0.3, 0.45, 550, 760), Is.GreaterThan(Signal.PeakHz(small, Sr, 0.0, 0.04, 550, 760) + 20));
    }
}

public class MixTests
{
    private const int Sr = 44100;

    [Test]
    public void Reverb_HasADecayingTail()
    {
        var input = new float[Sr * 3];
        input[100] = 1f;
        var (l, r) = new Freeverb(Sr, room: 0.8, damp: 0.4).Process(input);
        Assert.That(l.All(float.IsFinite) && r.All(float.IsFinite));
        Assert.That(Signal.Rms(l, Sr, 0.1, 0.5), Is.GreaterThan(1e-4));
        Assert.That(Signal.Rms(l, Sr, 2.5, 3.0), Is.LessThan(Signal.Rms(l, Sr, 0.1, 0.5) * 0.1));
    }

    private static Song TinySong(bool loop) => new(
        "tiny", "tiny", 120, Pitch.Key("D4"),
        new[]
        {
            new Section("A", 1,
                new Dictionary<Voice, string> { [Voice.Suona] = "| 1 2 3 5 |", [Voice.Pipa] = "| 1* 0 1% - |" },
                new Dictionary<Drum, string> { [Drum.Tanggu] = "X...", [Drum.Daluo] = "X..............." }),
        },
        loop, TailSeconds: 1.0);

    [Test]
    public void Loop_IsExactlyTheSongLength()
    {
        var song = TinySong(loop: true);
        var audio = Renderer.Render(song, Sr);
        Assert.That(audio.Left.Length, Is.EqualTo((int)Math.Round(song.LengthSeconds * Sr)));
        Assert.That(audio.Right.Length, Is.EqualTo(audio.Left.Length));
    }

    [Test]
    public void OneShot_KeepsItsTail()
    {
        var song = TinySong(loop: false);
        var audio = Renderer.Render(song, Sr);
        Assert.That(audio.Left.Length, Is.EqualTo((int)Math.Round((song.LengthSeconds + song.TailSeconds) * Sr)));
    }

    [Test]
    public void Master_IsLoudButNeverClips()
    {
        var audio = Renderer.Render(TinySong(loop: true), Sr);
        Assert.That(audio.Left.All(float.IsFinite) && audio.Right.All(float.IsFinite));
        Assert.That(audio.Peak, Is.LessThanOrEqualTo(1.0));
        Assert.That(audio.RmsDb, Is.GreaterThan(-24.0));
    }

    [Test]
    public void Wav_HasAValidHeader()
    {
        string path = Path.Combine(Path.GetTempPath(), "musicsynth-test.wav");
        Wav.Write(path, new float[] { 0f, 0.5f }, new float[] { 0f, -0.5f }, Sr);
        var bytes = File.ReadAllBytes(path);
        File.Delete(path);
        Assert.That(System.Text.Encoding.ASCII.GetString(bytes, 0, 4), Is.EqualTo("RIFF"));
        Assert.That(bytes.Length, Is.EqualTo(44 + 2 * 2 * 2));
        Assert.That(BitConverter.ToInt16(bytes, 44 + 4), Is.EqualTo(16383).Within(1));
    }
}

/// <summary>Measurements for tests.</summary>
internal static class Signal
{
    public static double Rms(float[] x, int sr, double from, double to)
    {
        int a = (int)(from * sr), b = Math.Min(x.Length, (int)(to * sr));
        double sum = 0;
        for (int i = a; i < b; i++) sum += x[i] * (double)x[i];
        return Math.Sqrt(sum / Math.Max(1, b - a));
    }

    /// <summary>Strongest frequency between lowHz and highHz (1 Hz Goertzel scan).</summary>
    public static double PeakHz(float[] x, int sr, double from, double to, double lowHz, double highHz)
    {
        int a = (int)(from * sr), b = (int)(to * sr);
        double bestHz = lowHz, bestPower = -1;
        for (double hz = lowHz; hz <= highHz; hz += 1)
        {
            double w = 2 * Math.PI * hz / sr, c = 2 * Math.Cos(w), s1 = 0, s2 = 0;
            for (int i = a; i < b; i++)
            {
                double s0 = x[i] + c * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            double power = s1 * s1 + s2 * s2 - c * s1 * s2;
            if (power > bestPower)
            {
                bestPower = power;
                bestHz = hz;
            }
        }
        return bestHz;
    }

    /// <summary>Fundamental by autocorrelation (the shortest lag whose correlation is near the best).</summary>
    public static double EstimateHz(float[] x, int sr, double from, double to)
    {
        int a = (int)(from * sr), b = (int)(to * sr);
        int minLag = sr / 3000, maxLag = Math.Min(sr / 40, (b - a) / 2);
        var r = new double[maxLag + 2];
        for (int lag = minLag; lag <= maxLag + 1; lag++)
        {
            double s = 0;
            for (int i = a; i + lag < b; i++) s += x[i] * (double)x[i + lag];
            r[lag] = s / (b - a - lag);
        }
        double best = r.Skip(minLag + 1).Take(maxLag - minLag).Max();
        for (int lag = minLag + 1; lag <= maxLag; lag++)
        {
            if (r[lag] >= 0.9 * best && r[lag] >= r[lag - 1] && r[lag] >= r[lag + 1])
            {
                double den = r[lag - 1] - 2 * r[lag] + r[lag + 1];
                double shift = den == 0 ? 0 : 0.5 * (r[lag - 1] - r[lag + 1]) / den;
                return sr / (lag + shift);
            }
        }
        return 0;
    }
}
