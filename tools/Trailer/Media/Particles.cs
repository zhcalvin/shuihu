namespace Trailer.Media;

/// <summary>A soft round dot: centre, radius, opacity, colour; additive ones glow (embers).</summary>
public readonly record struct Particle(double X, double Y, double Radius, double Alpha, byte R, byte G, byte B, bool Additive);

/// <summary>
/// Weather drawn over the AI stills so they read as moving pictures: falling snow, drifting mist,
/// rising embers, blown leaves and dust. Positions are a pure function of (effect, seed, time).
/// </summary>
public static class Particles
{
    private sealed record Spec(int Count, double MinR, double MaxR, double MinVx, double MaxVx, double MinVy, double MaxVy,
        double Sway, double MinA, double MaxA, (byte R, byte G, byte B) Colour, bool Additive, double Margin);

    private static Spec For(string fx) => fx switch
    {
        "snow" => new(320, 1.2, 4.5, -40, 10, 70, 190, 30, 0.45, 0.95, (255, 255, 255), false, 20),
        "mist" => new(16, 260, 620, 6, 26, -3, 3, 12, 0.05, 0.12, (236, 236, 232), false, 180),
        "embers" => new(110, 1.2, 3.6, -20, 20, -120, -40, 22, 0.5, 1.0, (255, 170, 70), true, 20),
        "leaves" => new(70, 1.8, 5.5, 90, 240, 25, 90, 18, 0.55, 0.9, (58, 46, 34), false, 30),
        _ => throw new ArgumentException($"unknown particle effect '{fx}'", nameof(fx)),
    };

    public static IReadOnlyList<Particle> At(string fx, int seed, double t, int w, int h)
    {
        var spec = For(fx);
        var rng = new Random(seed * 7919 + fx.Length);
        var list = new List<Particle>(spec.Count);
        double spanX = w + 2 * spec.Margin, spanY = h + 2 * spec.Margin;
        for (int i = 0; i < spec.Count; i++)
        {
            double x0 = rng.NextDouble() * spanX, y0 = rng.NextDouble() * spanY;
            double depth = rng.NextDouble(); // nearer particles are bigger and faster
            double r = spec.MinR + (spec.MaxR - spec.MinR) * depth;
            double vx = spec.MinVx + (spec.MaxVx - spec.MinVx) * rng.NextDouble();
            double vy = (spec.MinVy + (spec.MaxVy - spec.MinVy) * rng.NextDouble()) * (0.5 + depth);
            double phase = rng.NextDouble() * Math.Tau, freq = 0.4 + rng.NextDouble();
            double alpha = spec.MinA + (spec.MaxA - spec.MinA) * rng.NextDouble();
            double x = Wrap(x0 + vx * t + spec.Sway * Math.Sin(freq * t + phase), spanX) - spec.Margin;
            double y = Wrap(y0 + vy * t, spanY) - spec.Margin;
            if (fx == "embers") alpha *= 0.6 + 0.4 * Math.Sin(7 * t + phase * 3); // flicker
            if (fx == "mist" && y < h * 0.35) y = h * 0.35 + (y + spec.Margin) * 0.5; // mist hangs low
            list.Add(new Particle(x, y, r, Math.Clamp(alpha, 0, 1), spec.Colour.R, spec.Colour.G, spec.Colour.B, spec.Additive));
        }
        return list;
    }

    private static double Wrap(double v, double span) => ((v % span) + span) % span;

    /// <summary>Draws the particles into an RGB24 frame.</summary>
    public static void Draw(byte[] rgb, int w, int h, IReadOnlyList<Particle> particles)
    {
        foreach (var p in particles)
        {
            int x0 = Math.Max(0, (int)(p.X - p.Radius - 1)), x1 = Math.Min(w - 1, (int)(p.X + p.Radius + 1));
            int y0 = Math.Max(0, (int)(p.Y - p.Radius - 1)), y1 = Math.Min(h - 1, (int)(p.Y + p.Radius + 1));
            double r2 = p.Radius * p.Radius;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x + 0.5 - p.X, dy = y + 0.5 - p.Y, d2 = dx * dx + dy * dy;
                    if (d2 >= r2) continue;
                    double fall = 1 - d2 / r2;
                    double a = p.Alpha * fall * fall;
                    int i = (y * w + x) * 3;
                    if (p.Additive)
                    {
                        rgb[i] = Sat(rgb[i] + p.R * a);
                        rgb[i + 1] = Sat(rgb[i + 1] + p.G * a);
                        rgb[i + 2] = Sat(rgb[i + 2] + p.B * a);
                    }
                    else
                    {
                        rgb[i] = Sat(rgb[i] * (1 - a) + p.R * a);
                        rgb[i + 1] = Sat(rgb[i + 1] * (1 - a) + p.G * a);
                        rgb[i + 2] = Sat(rgb[i + 2] * (1 - a) + p.B * a);
                    }
                }
            }
        }
    }

    private static byte Sat(double v) => (byte)Math.Clamp(v + 0.5, 0, 255);
}
