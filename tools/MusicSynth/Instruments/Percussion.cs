using MusicSynth.Dsp;
using MusicSynth.Score;

namespace MusicSynth.Instruments;

/// <summary>
/// 京剧武场 percussion. 堂鼓: pitched membrane with a falling "boom". 板鼓: dry high crack that leads
/// the band. 大锣: inharmonic partials whose pitch sinks after the strike ("哐"). 小锣: pitch rises
/// ("台"). 铙钹: bright metallic noise, open ("才") or damped ("七"). 梆子: hard wooden click.
/// </summary>
public static class Percussion
{
    public static void Hit(float[] buffer, int sr, Drum drum, double start, double velocity, Random rng)
    {
        switch (drum)
        {
            case Drum.Tanggu: Membrane(buffer, sr, start, velocity, rng, 72, 70, 0.03, 0.32, 0.45, 1400); break;
            case Drum.TangguLow: Membrane(buffer, sr, start, velocity, rng, 46, 55, 0.05, 0.5, 0.35, 900); break;
            case Drum.Bangu: Crack(buffer, sr, start, velocity, rng); break;
            case Drum.Daluo:
                Gong(buffer, sr, start, velocity, rng, 196, new[] { 1, 1.48, 1.95, 2.52, 3.05, 3.7, 4.42, 5.3 },
                    new[] { 1, 0.7, 0.55, 0.5, 0.38, 0.3, 0.22, 0.16 }, new[] { 2.4, 2.0, 1.7, 1.4, 1.1, 0.9, 0.7, 0.55 }, -0.07, 0.3, 0.5, 4000);
                break;
            case Drum.Xiaoluo:
                Gong(buffer, sr, start, velocity, rng, 620, new[] { 1, 1.53, 2.21, 2.9 },
                    new[] { 1, 0.45, 0.3, 0.15 }, new[] { 1.1, 0.8, 0.6, 0.4 }, 0.11, 0.07, 0.3, 6000);
                break;
            case Drum.Nao: Cymbal(buffer, sr, start, velocity, rng, 0.35); break;
            case Drum.NaoMute: Cymbal(buffer, sr, start, velocity, rng, 0.05); break;
            case Drum.Bangzi: Woodblock(buffer, sr, start, velocity, rng); break;
            default: throw new ArgumentOutOfRangeException(nameof(drum));
        }
    }

    private static void Add(float[] buffer, int i, double value)
    {
        if (i >= 0 && i < buffer.Length) buffer[i] += (float)value;
    }

    private static void Membrane(float[] buffer, int sr, double start, double velocity, Random rng,
        double baseHz, double sweepHz, double sweepTau, double decay, double noise, double noiseHz)
    {
        int i0 = (int)(start * sr), n = (int)(decay * 8 * sr);
        var lp = new OnePole(sr, noiseHz);
        double p1 = 0, p2 = 0;
        for (int s = 0; s < n; s++)
        {
            double t = (double)s / sr;
            double f = baseHz + sweepHz * Math.Exp(-t / sweepTau);
            p1 += 2 * Math.PI * f / sr;
            p2 += 2 * Math.PI * f * 1.59 / sr;
            double body = Math.Sin(p1) * Math.Exp(-t / decay) + 0.3 * Math.Sin(p2) * Math.Exp(-t / (decay * 0.4));
            double click = lp.Process(rng.NextDouble() * 2 - 1) * noise * 3 * Math.Exp(-t / 0.012);
            Add(buffer, i0 + s, Math.Tanh(1.5 * (body + click)) / Math.Tanh(1.5) * velocity);
        }
    }

    private static void Crack(float[] buffer, int sr, double start, double velocity, Random rng)
    {
        int i0 = (int)(start * sr), n = (int)(0.25 * sr);
        var bp = Biquad.BandPass(sr, 2900, 2.5);
        for (int s = 0; s < n; s++)
        {
            double t = (double)s / sr;
            double crack = bp.Process(rng.NextDouble() * 2 - 1) * 2.2 * Math.Exp(-t / 0.016);
            double tone = 0.6 * Math.Sin(2 * Math.PI * 1250 * t) * Math.Exp(-t / 0.028) + 0.3 * Math.Sin(2 * Math.PI * 2300 * t) * Math.Exp(-t / 0.015);
            Add(buffer, i0 + s, (crack + tone) * velocity);
        }
    }

    private static void Gong(float[] buffer, int sr, double start, double velocity, Random rng, double baseHz,
        double[] ratios, double[] amps, double[] t60s, double glide, double glideTau, double noise, double noiseHz)
    {
        int i0 = (int)(start * sr), n = (int)(t60s.Max() * 1.2 * sr);
        var phases = ratios.Select(_ => rng.NextDouble() * 2 * Math.PI).ToArray();
        var lp = new OnePole(sr, noiseHz);
        double norm = 1 / amps.Sum() * 2.2;
        for (int s = 0; s < n; s++)
        {
            double t = (double)s / sr;
            double bend = 1 + glide * (1 - Math.Exp(-t / glideTau));
            double y = 0;
            for (int k = 0; k < ratios.Length; k++)
            {
                phases[k] += 2 * Math.PI * baseHz * ratios[k] * bend / sr;
                y += amps[k] * Math.Sin(phases[k]) * Math.Exp(-6.9 * t / t60s[k]);
            }
            double strike = lp.Process(rng.NextDouble() * 2 - 1) * noise * 2 * Math.Exp(-t / 0.04);
            Add(buffer, i0 + s, (y * norm + strike) * velocity);
        }
    }

    private static void Cymbal(float[] buffer, int sr, double start, double velocity, Random rng, double decay)
    {
        int i0 = (int)(start * sr), n = (int)(Math.Max(decay * 9, 0.4) * sr);
        var hp1 = Biquad.HighPass(sr, 2500);
        var hp2 = Biquad.HighPass(sr, 2500);
        var lp = Biquad.LowPass(sr, 11000);
        var freqs = Enumerable.Range(0, 14).Select(_ => 2800 + rng.NextDouble() * 6200).ToArray();
        var phases = freqs.Select(_ => rng.NextDouble() * 2 * Math.PI).ToArray();
        for (int s = 0; s < n; s++)
        {
            double t = (double)s / sr;
            double env = 0.6 * Math.Exp(-t / 0.03) + 0.4 * Math.Exp(-t / decay);
            double hiss = lp.Process(hp2.Process(hp1.Process(rng.NextDouble() * 2 - 1)));
            double ring = 0;
            for (int k = 0; k < freqs.Length; k++) ring += Math.Sin(phases[k] += 2 * Math.PI * freqs[k] / sr);
            Add(buffer, i0 + s, (hiss * 1.6 + ring * 0.05) * env * velocity);
        }
    }

    private static void Woodblock(float[] buffer, int sr, double start, double velocity, Random rng)
    {
        int i0 = (int)(start * sr), n = (int)(0.25 * sr);
        var bp = Biquad.BandPass(sr, 5000, 2);
        for (int s = 0; s < n; s++)
        {
            double t = (double)s / sr;
            double y = Math.Sin(2 * Math.PI * 1650 * t) * Math.Exp(-t / 0.03)
                + 0.45 * Math.Sin(2 * Math.PI * 3900 * t) * Math.Exp(-t / 0.012)
                + 0.4 * bp.Process(rng.NextDouble() * 2 - 1) * Math.Exp(-t / 0.003);
            Add(buffer, i0 + s, y * velocity);
        }
    }
}
