using MusicSynth.Dsp;

namespace MusicSynth.Render;

/// <summary>How a stem sits in the mix: loudness while playing (dBFS RMS), pan, reverb send, EQ.</summary>
public sealed record StemSpec(double TargetDb, double Pan, double Send, (double Hz, double Q, double GainDb)[] Eq);

public sealed record Stem(string Name, float[] Samples, StemSpec Spec);

/// <summary>
/// Levels each stem by its loudness while it plays (so the balance is set in dB, not by guesswork),
/// pans it, sends it to a shared hall reverb, then masters: low cut, compressor, soft clip.
/// </summary>
public static class Mixer
{
    private const double WetToDry = 0.32;
    private const double PreMasterDb = -16;
    private const double MasterDb = -14;
    private const double Ceiling = 0.95;
    private const double Knee = 0.8;

    public static (float[] Left, float[] Right) Mix(IReadOnlyList<Stem> stems, int sr, int length)
    {
        var left = new float[length];
        var right = new float[length];
        var send = new float[length];
        foreach (var stem in stems)
        {
            var x = stem.Samples;
            foreach (var (hz, q, db) in stem.Spec.Eq) Biquad.Peak(sr, hz, q, db).ProcessInPlace(x);
            double active = ActiveRmsDb(x, sr);
            if (double.IsNegativeInfinity(active)) continue;
            float gain = (float)Math.Pow(10, (stem.Spec.TargetDb - active) / 20);
            double angle = (stem.Spec.Pan + 1) * Math.PI / 4;
            float gl = gain * (float)Math.Cos(angle), gr = gain * (float)Math.Sin(angle);
            float gs = gain * (float)stem.Spec.Send;
            for (int i = 0; i < length && i < x.Length; i++)
            {
                left[i] += x[i] * gl;
                right[i] += x[i] * gr;
                send[i] += x[i] * gs;
            }
        }
        AddReverb(left, right, send, sr);
        Master(left, right, sr);
        return (left, right);
    }

    private static void AddReverb(float[] left, float[] right, float[] send, int sr)
    {
        var (wl, wr) = new Freeverb(sr, room: 0.78, damp: 0.38).Process(send);
        double dry = Rms(left) + Rms(right), wet = Rms(wl) + Rms(wr);
        if (wet <= 0) return;
        float k = (float)(WetToDry * dry / wet);
        for (int i = 0; i < left.Length; i++)
        {
            left[i] += wl[i] * k;
            right[i] += wr[i] * k;
        }
    }

    /// <summary>Tilt toward a natural (pink-ish) balance: fuller lows, less 1 kHz honk and top-end fizz.</summary>
    private static Biquad[] MasterEq(int sr) => new[]
    {
        Biquad.HighPass(sr, 28),
        Biquad.LowShelf(sr, 160, 3),
        Biquad.Peak(sr, 1100, 0.8, -2.5),
        Biquad.HighShelf(sr, 6500, -6),
        Biquad.LowPass(sr, 14000),
    };

    private static void Master(float[] left, float[] right, int sr)
    {
        foreach (var f in MasterEq(sr)) f.ProcessInPlace(left);
        foreach (var f in MasterEq(sr)) f.ProcessInPlace(right);
        Scale(left, right, PreMasterDb);
        Compress(left, right, sr, thresholdDb: -14, ratio: 3);
        Scale(left, right, MasterDb);
        for (int i = 0; i < left.Length; i++)
        {
            left[i] = SoftClip(left[i]);
            right[i] = SoftClip(right[i]);
        }
    }

    private static void Scale(float[] left, float[] right, double targetDb)
    {
        double rms = Math.Sqrt((Sq(left) + Sq(right)) / Math.Max(1, left.Length * 2));
        if (rms <= 0) return;
        float k = (float)(Math.Pow(10, targetDb / 20) / rms);
        for (int i = 0; i < left.Length; i++)
        {
            left[i] *= k;
            right[i] *= k;
        }
    }

    /// <summary>Linked-stereo peak compressor (5 ms attack, 120 ms release).</summary>
    private static void Compress(float[] left, float[] right, int sr, double thresholdDb, double ratio)
    {
        double att = Math.Exp(-1 / (0.005 * sr)), rel = Math.Exp(-1 / (0.12 * sr));
        double env = 0, threshold = Math.Pow(10, thresholdDb / 20);
        for (int i = 0; i < left.Length; i++)
        {
            double peak = Math.Max(Math.Abs(left[i]), Math.Abs(right[i]));
            env = peak > env ? att * env + (1 - att) * peak : rel * env + (1 - rel) * peak;
            if (env <= threshold) continue;
            double overDb = 20 * Math.Log10(env / threshold);
            float g = (float)Math.Pow(10, -overDb * (1 - 1 / ratio) / 20);
            left[i] *= g;
            right[i] *= g;
        }
    }

    internal static float SoftClip(float x)
    {
        float a = Math.Abs(x);
        if (a <= Knee) return x;
        float y = (float)(Knee + (Ceiling - Knee) * Math.Tanh((a - Knee) / (Ceiling - Knee)));
        return Math.Sign(x) * y;
    }

    /// <summary>RMS over the 50 ms blocks within 30 dB of the loudest: the level while the stem plays.</summary>
    internal static double ActiveRmsDb(float[] x, int sr)
    {
        int block = sr / 20;
        var blocks = new List<double>();
        for (int i = 0; i + block <= x.Length; i += block)
        {
            double s = 0;
            for (int j = i; j < i + block; j++) s += x[j] * (double)x[j];
            blocks.Add(s / block);
        }
        if (blocks.Count == 0 || blocks.Max() <= 0) return double.NegativeInfinity;
        double floor = blocks.Max() / 1000;
        var active = blocks.Where(b => b >= floor).ToList();
        return 10 * Math.Log10(active.Average());
    }

    private static double Sq(float[] x)
    {
        double s = 0;
        foreach (var v in x) s += v * (double)v;
        return s;
    }

    private static double Rms(float[] x) => Math.Sqrt(Sq(x) / Math.Max(1, x.Length));
}
