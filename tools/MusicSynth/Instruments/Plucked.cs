using MusicSynth.Dsp;
using MusicSynth.Score;

namespace MusicSynth.Instruments;

/// <summary>Timbre of a plucked string (Karplus-Strong) and how it plays tremolo and strums.</summary>
public sealed record PluckSpec(
    string Name,
    double T60,
    double BrightnessHz,
    double PickPosition,
    double SubLevel,
    double DampSeconds,
    double TremoloHz,
    double StrumGapSeconds,
    (double Hz, double Q, double GainDb)[] Body);

/// <summary>琵琶 and a low plucked bass (大阮-like) by Karplus-Strong with fractional-delay tuning.</summary>
public static class Plucked
{
    public static readonly PluckSpec Pipa = new(
        "pipa", 1.3, 7000, 0.13, 0, 0.08, 20, 0.014, new[] { (320.0, 1.2, 3.0), (2600.0, 1.5, 4.0) });

    public static readonly PluckSpec Bass = new(
        "bass", 2.2, 1600, 0.2, 0.5, 0.12, 14, 0.02, new[] { (110.0, 0.8, 2.0) });

    /// <param name="keyHz">Frequency of "1": strums stay inside the key's pentatonic scale.</param>
    public static void Render(float[] buffer, int sr, PluckSpec spec, IReadOnlyList<VoiceNote> notes, int seed, double keyHz = 261.6255653)
    {
        var rng = new Random(seed);
        foreach (var n in notes)
        {
            if ((n.Marks & Mark.Tremolo) != 0) Tremolo(buffer, sr, spec, n, rng);
            else if ((n.Marks & Mark.Strum) != 0) Strum(buffer, sr, spec, n, keyHz, rng);
            else Pluck(buffer, sr, spec, n.Start, n.Hz, Accented(n), n.Duration, rng);
        }
    }

    private static double Accented(VoiceNote n) => (n.Marks & Mark.Accent) != 0 ? n.Velocity * 1.25 : n.Velocity;

    /// <summary>轮指: fast repeated plucks across the note, each a little different.</summary>
    private static void Tremolo(float[] buffer, int sr, PluckSpec spec, VoiceNote n, Random rng)
    {
        double step = 1 / spec.TremoloHz, end = n.Start + n.Duration;
        for (double t = n.Start; t < end - 0.02; t += step)
        {
            double ring = Math.Min(step + 0.03, end - t + 0.05);
            Pluck(buffer, sr, spec, t, n.Hz, Accented(n) * (0.6 + 0.15 * rng.NextDouble()), ring, rng);
        }
    }

    /// <summary>扫弦: the note, its fifth (or fourth) and octave, swept quickly from low to high.</summary>
    private static void Strum(float[] buffer, int sr, PluckSpec spec, VoiceNote n, double keyHz, Random rng)
    {
        int semitone = (int)Math.Round(12 * Math.Log2(n.Hz / keyHz));
        var intervals = Pitch.StrumIntervals(semitone);
        for (int j = 0; j < intervals.Length; j++)
        {
            double hz = n.Hz * Math.Pow(2, intervals[j] / 12.0);
            Pluck(buffer, sr, spec, n.Start + j * spec.StrumGapSeconds, hz, Accented(n) * (1 - 0.12 * j), n.Duration, rng);
        }
    }

    public static void Pluck(float[] buffer, int sr, PluckSpec spec, double start, double hz, double velocity, double ring, Random rng)
    {
        double delay = sr / hz - 0.5;
        int n = (int)Math.Floor(delay);
        double frac = delay - n;
        if (frac < 0.1)
        {
            n--;
            frac += 1;
        }
        double c = (1 - frac) / (1 + frac);
        var line = Excitation(n, sr, spec, velocity, rng);
        double t60 = spec.T60 * Math.Pow(220 / hz, 0.3);
        double g = Math.Pow(10, -3.0 / (t60 * hz));
        int i0 = (int)(start * sr);
        int total = (int)((ring + spec.DampSeconds * 7) * sr);
        double prev = 0, apIn = 0, apOut = 0, subPhase = 0;
        int idx = 0;
        for (int s = 0; s < total && i0 + s < buffer.Length; s++)
        {
            double y = line[idx];
            double avg = 0.5 * (y + prev);
            prev = y;
            double ap = c * (avg - apOut) + apIn;
            apIn = avg;
            apOut = ap;
            line[idx] = g * ap;
            if (++idx >= n) idx = 0;

            double t = (double)s / sr;
            double damp = t > ring ? Math.Exp(-(t - ring) / spec.DampSeconds) : 1;
            subPhase += 2 * Math.PI * hz / sr;
            double sub = spec.SubLevel * velocity * Math.Sin(subPhase) * Math.Exp(-t / 0.5);
            if (i0 + s >= 0) buffer[i0 + s] += (float)((y + sub) * damp);
        }
    }

    /// <summary>One period of filtered noise, shaped by where the string is plucked.</summary>
    private static double[] Excitation(int n, int sr, PluckSpec spec, double velocity, Random rng)
    {
        var lp = new OnePole(sr, spec.BrightnessHz * (0.5 + 0.5 * velocity));
        var noise = new double[n];
        for (int j = 0; j < n; j++) noise[j] = lp.Process(rng.NextDouble() * 2 - 1);
        int pick = Math.Max(1, (int)(spec.PickPosition * n));
        var line = new double[n];
        for (int j = 0; j < n; j++) line[j] = noise[j] - noise[(j + pick) % n];
        double mean = line.Average(), peak = 1e-9;
        for (int j = 0; j < n; j++)
        {
            line[j] -= mean;
            peak = Math.Max(peak, Math.Abs(line[j]));
        }
        for (int j = 0; j < n; j++) line[j] *= velocity / peak;
        return line;
    }
}
