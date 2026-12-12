using MusicSynth.Dsp;
using MusicSynth.Score;

namespace MusicSynth.Instruments;

/// <summary>A note for an instrument, in seconds and Hz.</summary>
public sealed record VoiceNote(double Start, double Duration, double Hz, Mark Marks, double? GraceHz, double Velocity);

/// <summary>Timbre and playing style of a monophonic wind or bowed voice.</summary>
public sealed record WindSpec(
    string Name,
    double Rolloff,
    (double Hz, double GainDb, double WidthHz)[] Formants,
    double LowpassHz,
    double Drive,
    double NoiseLevel,
    double NoiseHz,
    double NoiseQ,
    bool NoiseTracksPitch,
    double AttackSeconds,
    double ReleaseSeconds,
    double GlideSeconds,
    double TongueDepth,
    double VibratoHz,
    double VibratoCents,
    double VibratoDelaySeconds,
    double ScoopSemitones,
    double FallSemitones,
    double Shimmer,
    int MaxHarmonics);

/// <summary>
/// 唢呐, 笛子 and 二胡 as additive voices: harmonics shaped by formants, legato phrases with
/// portamento, tonguing, delayed vibrato, scoops, falls and grace notes, plus breath / bow noise.
/// </summary>
public static class Winds
{
    /// <summary>Bright, nasal double reed: strong upper harmonics, a little reed buzz, wide vibrato.</summary>
    public static readonly WindSpec Suona = new(
        "suona", 0.55, new[] { (1150.0, 9.0, 500.0), (2800.0, 7.0, 900.0), (4300.0, 3.0, 1200.0) }, 6500,
        1.6, 0.15, 3000, 1.5, false, 0.012, 0.07, 0.022, 0.55, 5.6, 28, 0.22, 2.0, 4.0, 0.03, 40);

    /// <summary>Bamboo flute with a buzzing membrane (笛膜) and breath.</summary>
    public static readonly WindSpec Dizi = new(
        "dizi", 1.4, new[] { (2600.0, 9.0, 1500.0), (5200.0, 4.0, 1500.0) }, 9000,
        1.2, 0.35, 2.0, 4.0, true, 0.03, 0.09, 0.012, 0.45, 5.2, 18, 0.25, 1.5, 3.0, 0.04, 24);

    /// <summary>Two-string fiddle: warm body resonance, slow bow attack, expressive slides.</summary>
    public static readonly WindSpec Erhu = new(
        "erhu", 0.9, new[] { (750.0, 6.0, 400.0), (2300.0, 5.0, 900.0) }, 4500,
        1.1, 0.1, 2500, 1.0, false, 0.06, 0.12, 0.05, 0.25, 6.0, 32, 0.18, 2.0, 3.0, 0.06, 40);

    private const double ScoopSeconds = 0.09;
    private const double MaxGraceSeconds = 0.07;
    private const double MaxFallSeconds = 0.35;
    private const double TableStepHz = 5;

    public static void Render(float[] buffer, int sr, WindSpec spec, IReadOnlyList<VoiceNote> notes, int seed)
    {
        var rng = new Random(seed);
        var table = GainTable(sr, spec);
        var roll = Enumerable.Range(0, spec.MaxHarmonics + 1).Select(k => k == 0 ? 0 : Math.Pow(k, -spec.Rolloff)).ToArray();
        foreach (var phrase in Phrases(notes)) RenderPhrase(buffer, sr, spec, phrase, table, roll, rng);
    }

    /// <summary>Notes that follow each other without a rest are played legato in one breath / bow.</summary>
    internal static IEnumerable<List<VoiceNote>> Phrases(IReadOnlyList<VoiceNote> notes)
    {
        var current = new List<VoiceNote>();
        foreach (var n in notes.OrderBy(n => n.Start))
        {
            if (current.Count > 0 && n.Start - (current[^1].Start + current[^1].Duration) > 0.01)
            {
                yield return current;
                current = new List<VoiceNote>();
            }
            current.Add(n);
        }
        if (current.Count > 0) yield return current;
    }

    /// <summary>Linear amplitude of harmonic energy at a frequency (formants and a soft low pass).</summary>
    private static double[] GainTable(int sr, WindSpec spec)
    {
        var table = new double[(int)(sr / 2 / TableStepHz) + 2];
        for (int i = 0; i < table.Length; i++)
        {
            double f = i * TableStepHz, db = 0;
            foreach (var (hz, gain, width) in spec.Formants) db += gain * Math.Exp(-Math.Pow((f - hz) / width, 2));
            if (f > spec.LowpassHz) db -= 12 * Math.Log2(f / spec.LowpassHz);
            table[i] = Math.Pow(10, db / 20);
        }
        return table;
    }

    private static void RenderPhrase(float[] buffer, int sr, WindSpec spec, List<VoiceNote> phrase, double[] table, double[] roll, Random rng)
    {
        double t0 = phrase[0].Start, tEnd = phrase[^1].Start + phrase[^1].Duration;
        int i0 = (int)(t0 * sr), i1 = Math.Min(buffer.Length, (int)((tEnd + spec.ReleaseSeconds * 8) * sr));
        double glide = 1 - Math.Exp(-1 / (spec.GlideSeconds * sr));
        double velGlide = 1 - Math.Exp(-1 / (0.01 * sr));
        double phase = rng.NextDouble() * 2 * Math.PI, vibPhase = rng.NextDouble() * 2 * Math.PI;
        var shimmer = new OnePole(sr, 7);
        int ni = -1;
        Biquad? noise = null;
        double logF = 0, norm = 1, vel = phrase[0].Velocity;
        for (int i = i0; i < i1; i++)
        {
            double t = (double)i / sr;
            while (ni + 1 < phrase.Count && t >= phrase[ni + 1].Start - 1e-9)
            {
                ni++;
                var started = phrase[ni];
                norm = Norm(spec, started.Hz, sr, table, roll);
                if (noise == null || spec.NoiseTracksPitch)
                    noise = Biquad.BandPass(sr, spec.NoiseTracksPitch ? started.Hz * spec.NoiseHz : spec.NoiseHz, spec.NoiseQ);
            }
            if (ni < 0) continue;
            var note = phrase[ni];
            double age = t - note.Start;
            double target = TargetLog2(spec, note, age, out double fallU);
            logF = i == i0 ? target : logF + (target - logF) * glide;
            double vibAge = age - spec.VibratoDelaySeconds;
            double vibDepth = vibAge <= 0 ? 0 : Math.Min(1, vibAge / 0.25) * spec.VibratoCents / 1200;
            double f = Math.Pow(2, logF + vibDepth * Math.Sin(2 * Math.PI * spec.VibratoHz * t + vibPhase));
            phase += 2 * Math.PI * f / sr;
            if (phase > 2 * Math.PI) phase -= 2 * Math.PI;

            double x = Harmonics(phase, f, sr, spec, table, roll) / norm;
            x = Math.Tanh(spec.Drive * x) / Math.Tanh(spec.Drive);
            double n = noise!.Process(rng.NextDouble() * 2 - 1) * spec.NoiseLevel;

            double env = 1 - Math.Exp(-(t - t0) / spec.AttackSeconds);
            if (t > tEnd) env *= Math.Exp(-(t - tEnd) / spec.ReleaseSeconds);
            if (ni > 0) env *= 1 - spec.TongueDepth * Math.Exp(-Math.Pow((age - 0.006) / 0.014, 2));
            env *= 1 - 0.7 * fallU;
            double v = note.Velocity;
            if ((note.Marks & Mark.Accent) != 0) v *= 1.2 * (1 + 0.3 * Math.Exp(-age / 0.08));
            vel += (v - vel) * velGlide;
            double s = 1 + spec.Shimmer * 4 * shimmer.Process(rng.NextDouble() * 2 - 1);
            buffer[i] += (float)((x + n) * env * vel * s);
        }
    }

    /// <summary>Pitch the voice heads for (log2 Hz), with grace note, scoop and fall applied.</summary>
    private static double TargetLog2(WindSpec spec, VoiceNote note, double age, out double fallU)
    {
        fallU = 0;
        double grace = Math.Min(MaxGraceSeconds, 0.3 * note.Duration);
        double target = note.GraceHz.HasValue && age < grace ? Math.Log2(note.GraceHz.Value) : Math.Log2(note.Hz);
        if ((note.Marks & Mark.Scoop) != 0 && age < ScoopSeconds) target -= spec.ScoopSemitones / 12 * (1 - age / ScoopSeconds);
        if ((note.Marks & Mark.Fall) != 0)
        {
            double len = Math.Min(MaxFallSeconds, 0.45 * note.Duration);
            double from = note.Duration - len;
            if (age > from)
            {
                fallU = Math.Min(1, (age - from) / len);
                target -= spec.FallSemitones / 12 * fallU * fallU;
            }
        }
        return target;
    }

    private static double Harmonics(double phase, double f, int sr, WindSpec spec, double[] table, double[] roll)
    {
        int max = Math.Min(spec.MaxHarmonics, (int)(0.45 * sr / f));
        double s1 = Math.Sin(phase), c2 = 2 * Math.Cos(phase), prev = 0, cur = s1;
        double sum = table[(int)(f / TableStepHz)] * s1;
        for (int k = 2; k <= max; k++)
        {
            double next = c2 * cur - prev;
            prev = cur;
            cur = next;
            sum += roll[k] * table[(int)(k * f / TableStepHz)] * next;
        }
        return sum;
    }

    /// <summary>Rough peak scale of the harmonic sum at a pitch, so every note drives the reed alike.</summary>
    private static double Norm(WindSpec spec, double f, int sr, double[] table, double[] roll)
    {
        double sq = 0;
        int max = Math.Min(spec.MaxHarmonics, (int)(0.45 * sr / f));
        for (int k = 1; k <= max; k++)
        {
            double a = roll[k] * table[Math.Min(table.Length - 1, (int)(k * f / TableStepHz))];
            sq += a * a;
        }
        return Math.Sqrt(sq) * 1.4;
    }
}
