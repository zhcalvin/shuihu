namespace MusicSynth.Dsp;

/// <summary>RBJ-cookbook biquad (direct form I).</summary>
public sealed class Biquad
{
    private readonly double _b0, _b1, _b2, _a1, _a2;
    private double _x1, _x2, _y1, _y2;

    private Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
    {
        _b0 = b0 / a0;
        _b1 = b1 / a0;
        _b2 = b2 / a0;
        _a1 = a1 / a0;
        _a2 = a2 / a0;
    }

    public static Biquad LowPass(int sr, double hz, double q = 0.707)
    {
        var (cos, alpha) = Terms(sr, hz, q);
        return new Biquad((1 - cos) / 2, 1 - cos, (1 - cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
    }

    public static Biquad HighPass(int sr, double hz, double q = 0.707)
    {
        var (cos, alpha) = Terms(sr, hz, q);
        return new Biquad((1 + cos) / 2, -(1 + cos), (1 + cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
    }

    /// <summary>Band pass with 0 dB peak gain.</summary>
    public static Biquad BandPass(int sr, double hz, double q)
    {
        var (cos, alpha) = Terms(sr, hz, q);
        return new Biquad(alpha, 0, -alpha, 1 + alpha, -2 * cos, 1 - alpha);
    }

    public static Biquad Peak(int sr, double hz, double q, double gainDb)
    {
        var (cos, alpha) = Terms(sr, hz, q);
        double a = Math.Pow(10, gainDb / 40);
        return new Biquad(1 + alpha * a, -2 * cos, 1 - alpha * a, 1 + alpha / a, -2 * cos, 1 - alpha / a);
    }

    /// <summary>Shelves (slope 1): boost or cut everything below / above the corner.</summary>
    public static Biquad LowShelf(int sr, double hz, double gainDb) => Shelf(sr, hz, gainDb, low: true);

    public static Biquad HighShelf(int sr, double hz, double gainDb) => Shelf(sr, hz, gainDb, low: false);

    private static Biquad Shelf(int sr, double hz, double gainDb, bool low)
    {
        double a = Math.Pow(10, gainDb / 40);
        var (cos, alpha) = Terms(sr, hz, 0.707);
        double sq = 2 * Math.Sqrt(a) * alpha;
        return low
            ? new Biquad(a * ((a + 1) - (a - 1) * cos + sq), 2 * a * ((a - 1) - (a + 1) * cos), a * ((a + 1) - (a - 1) * cos - sq),
                (a + 1) + (a - 1) * cos + sq, -2 * ((a - 1) + (a + 1) * cos), (a + 1) + (a - 1) * cos - sq)
            : new Biquad(a * ((a + 1) + (a - 1) * cos + sq), -2 * a * ((a - 1) + (a + 1) * cos), a * ((a + 1) + (a - 1) * cos - sq),
                (a + 1) - (a - 1) * cos + sq, 2 * ((a - 1) - (a + 1) * cos), (a + 1) - (a - 1) * cos - sq);
    }

    private static (double Cos, double Alpha) Terms(int sr, double hz, double q)
    {
        double w = 2 * Math.PI * Math.Min(hz, sr * 0.45) / sr;
        return (Math.Cos(w), Math.Sin(w) / (2 * q));
    }

    public double Process(double x)
    {
        double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
        _x2 = _x1;
        _x1 = x;
        _y2 = _y1;
        _y1 = y;
        return y;
    }

    public void ProcessInPlace(float[] buffer)
    {
        for (int i = 0; i < buffer.Length; i++) buffer[i] = (float)Process(buffer[i]);
    }
}

/// <summary>One-pole low pass (smoothing, dark noise).</summary>
public sealed class OnePole
{
    private readonly double _a;
    private double _y;

    public OnePole(int sr, double hz) => _a = 1 - Math.Exp(-2 * Math.PI * hz / sr);

    public double Process(double x) => _y += _a * (x - _y);
}
